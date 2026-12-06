# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

HotelDesk is a hotel management system: an ASP.NET Core Web API (.NET 10, EF Core + MySQL/MariaDB) plus a Vue 3 SPA that contains two separate apps: the guest website (`/`) and the staff admin (`/admin`). Code comments, UI text and exception messages are written in Vietnamese; keep that convention.

## Commands

Prerequisites: .NET 10 SDK, Node.js 20.19+, MySQL 8 or MariaDB 10.4+.

```bash
# Backend (from repo root)
dotnet build HotelDesk.slnx
dotnet test                                                    # all xUnit tests
dotnet test --filter "FullyQualifiedName~BookingServiceTests"  # one class
dotnet test --filter "FullyQualifiedName~Create_WhenStayOverlapsExistingBooking_ThrowsConflict"  # one test

# Run the API (http://localhost:5175, Swagger at /swagger, Development only). On startup it always
# applies migrations (DataSeeder); Development also seeds demo data. Needs an existing empty database.
cd src/HotelDesk.Api && dotnet run --launch-profile http

# Frontend (http://localhost:5173; Vite proxies /api to :5175)
cd client && npm ci && npm run dev
npm run build

# EF Core migrations (dotnet-ef is pinned in dotnet-tools.json)
dotnet tool restore
dotnet ef migrations add <Name> --project src/HotelDesk.Infrastructure --startup-project src/HotelDesk.Api --output-dir Persistence/Migrations
dotnet ef database update --project src/HotelDesk.Infrastructure --startup-project src/HotelDesk.Api
```

Production deployment (Docker Compose: Caddy for HTTPS and the SPA, API, MariaDB, nightly backup container) lives in `deploy/`; see `deploy/README.md`. Outside Development, an empty database gets a single `admin` user from `Seed__InitialAdminPassword`.

No linter or formatter is configured. CI (`.github/workflows/ci.yml`) runs `dotnet build`/`dotnet test` in Release and `npm run build`.

Configuration: `ConnectionStrings:Default` and `Database:ServerVersion` (e.g. `10.4.32-mariadb`, `8.0.36-mysql`) in `src/HotelDesk.Api/appsettings.json`; both can be overridden by env vars (`ConnectionStrings__Default`). `Jwt:SigningKey` must be at least 32 characters or the app refuses to start; only `appsettings.Development.json` has one, along with the demo account passwords (`admin`/`Admin@123`, `letan`/`Letan@123`, guest `an.nguyen@example.com`/`Khach@123`).

EF Core is pinned to 9.x (Pomelo MySQL provider has no 10.x) while ASP.NET Core is 10.x. Do not bump EF packages to 10.

## Backend architecture

Layered, dependencies point inward: `Api → Application → Domain`, and `Infrastructure → Application`.

- **Domain** (`HotelDesk.Domain`): entities own the business rules and state transitions. `Booking` handles `ValidateStay`, `CheckIn`, `AddService`, `CheckOut` (builds the `Invoice` and computes the charges) and `Cancel`. `Room` enforces the status lifecycle Available → Occupied → Cleaning → Available, plus Maintenance. Status setters are private; change state through these methods, never by assigning fields from services. Rule violations throw `DomainException`.
- **Application** (`HotelDesk.Application/Features/<Feature>/`): one service per feature, with its DTOs (validated by DataAnnotations) in the same folder. Services depend only on `IApplicationDbContext` (Abstractions/Interfaces.cs), not on `AppDbContext`. They throw `NotFoundException`, `ConflictException` and `UnauthorizedException` (Common/Exceptions.cs). Register new services in `Application/DependencyInjection.cs`.
- **Api**: controllers are thin pass-throughs with no try/catch. `GlobalExceptionHandler` maps exceptions to ProblemDetails: NotFound→404, Conflict→409, Domain→400, Unauthorized→401, anything else→500 with a generic message. The frontend relies on this shape.
- **Infrastructure**: `AppDbContext` (Fluent configs in `Persistence/Configurations/EntityConfigurations.cs`, which sets `CreatedAt`/`UpdatedAt` in `SaveChangesAsync`), the JWT token service, the BCrypt hasher and `DataSeeder`.

Cross-cutting rules that span several files:

- **Double-booking prevention.** Stays are half-open `[CheckIn, CheckOut)`. Only `Reserved`/`CheckedIn` bookings block a room. Any code that checks availability and then writes a booking must do so inside `db.BeginTransactionAsync()` with `db.LockRoomAsync(roomId)` as the first statement (`SELECT … FOR UPDATE` on MySQL). `BookingService.CreateOnlineAsync` reads the candidate rooms *outside* the transaction on purpose: under REPEATABLE READ, the first read would fix the snapshot before the lock is taken. Keep that ordering.
- **Time.** Services take an injected `TimeProvider` and use `clock.GetLocalNow()`. The registered provider is `Infrastructure/Time/HotelTimeProvider`, whose local zone is `Hotel:TimeZone` (default `Asia/Ho_Chi_Minh`), so "today" is hotel time even on a UTC server. Never call `DateTime.Now` directly; tests rely on `FixedClock`. Dates of a stay are `DateOnly`; stored timestamps are hotel-local `DateTime`.
- **Prices are frozen when they are recorded.** `Booking.PricePerNight` is copied from the room type when the booking is created (front desk and online) and is what `Booking.CheckOut` bills. `BookingServiceUsage.UnitPrice` freezes service prices the same way. Never bill from `RoomType.PricePerNight` for an existing booking.
- **Two kinds of principals.** Staff (`Users` table, roles `Admin`/`Receptionist`) log in via `/api/auth/login`. Guests (`Customers` table, a row with a non-null `PasswordHash`) log in via `/api/guest/login` and get role `Customer`. In both tokens `sub` is the row Id, but from different tables. Use the role constants in `Api/Controllers/Roles.cs` (`Roles.Staff` = "Admin,Receptionist"). `GuestController` takes the customer Id from the token, never from the request. A customer created at the front desk has no password and cannot self-register with the same phone number.
- **Public endpoints and rate limits.** Unauthenticated endpoints live under `/api/public`. Public writes (guest register/login, contact form) use `RateLimits.PublicWrite` (10 per minute per IP), and staff login uses `RateLimits.StaffLogin` (5 per minute per IP). Limits key on the client IP from `UseForwardedHeaders`: by default only loopback proxies are trusted, and `ReverseProxy:TrustAllProxies=true` (set in the Docker deployment, where the API port is not exposed) trusts any proxy.

## Frontend architecture (`client/src`)

- **Two apps in one SPA.** `site/` (guest website, styles in `site/site.css`, `.vt-*` classes, espresso/champagne theme) and `views/` + `layouts/AdminLayout.vue` (admin, `styles.css`). Both stylesheets style `body` and bare elements, so `router.js` forces a full page reload when navigating between `/admin*` and the rest. Keep each area's CSS imported only from its own layout. Admin-only pages use route `meta.requiresAdmin` (the router guard redirects receptionists) in addition to the API's role check; `AdminLayout` shows their menu only to admins. Printable output uses the `.print-only` / `.no-print` classes from `styles.css`.
- **`api.js`** is the only HTTP client. It picks the guest token for `/guest/*` URLs and the staff token otherwise (none for `/public/*`). It unwraps `response.data` and turns ProblemDetails into an `Error` with a Vietnamese message. On a 401 it logs out and redirects to the matching login page. Tokens are stored in localStorage by the Pinia stores `stores/auth.js` (staff) and `stores/guest.js`.
- **Shared form controls** live in `components/`. `UiSelect` and `UiDatePicker` replace native `<select>` and `<input type="date">` everywhere. Their popups are teleported (into the `.vt` root on the guest site, `body` in admin), positioned `fixed` by `usePopover.js`, and themed through `--ui-*` CSS variables defined in `site.css` (`.vt`) and `styles.css` (`:root`). Use these components rather than native controls.
- **Guest-site motion** lives in `site/motion.js`: `v-reveal` (fade/slide/mask-in on scroll, with an optional `delay`), `v-parallax` (on an `<img>` inside an `overflow: hidden` box), and `introReady`, which `IntroCurtain.vue` sets once the first-visit curtain lifts. Hover zoom uses the CSS `scale` property and parallax uses `translate`/`transform`, so the two don't overwrite each other. `LuxCursor.vue` shows a label for elements with `data-cursor="…"`. Revealed elements are marked with the `data-rv-in` attribute rather than a class, because Vue rewrites `className` whenever an element's `:class` changes. Everything is skipped under `prefers-reduced-motion`. Page components need a single root element for the page transition in `SiteLayout`.
- **Guest notifications.** For floating messages, call `notify(message, { title, type })` from `site/notice.js` (type `success` | `error` | `info`; `SiteToast.vue` renders it, and hovering pauses the timer). For messages inside a page, use `.vt-alert vt-alert--error|success`.
- **Hotel content** (contact info, testimonials, room-type images keyed by room-type name) is plain config in `site/hotel.js`. A `null` value hides the corresponding UI.
- Date helpers in `format.js` work on local-calendar `YYYY-MM-DD` strings. Avoid `toISOString()` for dates (UTC shift).

## Tests (`tests/HotelDesk.Tests`)

xUnit tests run against SQLite in-memory using the real `AppDbContext` schema (`TestDatabase.cs`), with a `FixedClock` (local timezone = UTC, now = 2026-12-01 09:00). Services are constructed directly, e.g. `new BookingService(_t.Db, _t.Clock)`. Use `_t.NewContext()` to verify that data was actually persisted.

Two consequences of SQLite:
- `LockRoomAsync` is a no-op there, so row-locking concurrency is not covered by tests.
- SQLite cannot `ORDER BY` decimal columns, so queries that sort by price must sort in memory after loading (see `GetAvailabilityAsync`).
