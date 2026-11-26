# HotelDesk – Hệ thống quản lý khách sạn (ASP.NET Core + Vue 3)

Ứng dụng quản lý khách sạn cho lễ tân và quản trị viên: sơ đồ phòng, khách hàng, đặt phòng, nhận/trả phòng, dịch vụ phát sinh, hóa đơn và báo cáo doanh thu.

Backend là **ASP.NET Core Web API (.NET 10)** theo kiến trúc phân lớp, dùng **Entity Framework Core** với **MySQL/MariaDB**. Frontend là **Vue 3 + Pinia + Vue Router**.

| Tổng quan | Sơ đồ phòng | Chi tiết đơn & trả phòng |
| --- | --- | --- |
| ![Tổng quan](docs/screenshots/dashboard.jpg) | ![Sơ đồ phòng](docs/screenshots/rooms.jpg) | ![Chi tiết đơn](docs/screenshots/booking-detail.jpg) |

## Tính năng

- **Xác thực JWT, phân quyền 2 vai trò**: Admin (quản lý danh mục, tài khoản, báo cáo doanh thu) và Lễ tân (đặt phòng, nhận/trả phòng, khách hàng).
- **Sơ đồ phòng theo tầng**, vòng đời trạng thái: Trống → Có khách → Đang dọn → Trống, cùng trạng thái Bảo trì.
- **Tìm phòng trống** theo khoảng ngày, số khách, loại phòng.
- **Đặt phòng** có kiểm tra trùng lịch, sức chứa và phòng bảo trì. **Chống đặt trùng khi nhiều lễ tân thao tác cùng lúc.**
- **Nhận phòng, ghi dịch vụ phát sinh, trả phòng** và tự tạo hóa đơn: tiền phòng + dịch vụ − giảm giá − tiền cọc.
- **Báo cáo**: công suất phòng, khách đến/đi trong ngày, doanh thu theo ngày.
- Tìm kiếm và phân trang, lỗi trả về chuẩn **ProblemDetails (RFC 9457)**, tài liệu API qua **OpenAPI + Swagger UI**.

## Kiến trúc

```mermaid
flowchart LR
    UI[Vue 3 SPA<br/>Pinia · Vue Router · Axios] -->|HTTP + JWT| API
    subgraph Backend [ASP.NET Core .NET 10]
        API[HotelDesk.Api<br/>Controllers · Auth · ExceptionHandler] --> APP[HotelDesk.Application<br/>Services · DTOs · Validation]
        APP --> DOM[HotelDesk.Domain<br/>Entities · Business rules]
        INF[HotelDesk.Infrastructure<br/>EF Core · JWT · BCrypt · Seeder] --> APP
    end
    INF --> DB[(MySQL / MariaDB)]
```

| Project | Vai trò |
| --- | --- |
| `HotelDesk.Domain` | Entity và **quy tắc nghiệp vụ nằm ngay trong entity** (ví dụ `Booking.CheckIn()`, `Booking.CheckOut()`, `Room.MarkCleaned()`). Không phụ thuộc framework. |
| `HotelDesk.Application` | Service theo từng tính năng, DTO kèm DataAnnotations, phân trang, các exception nghiệp vụ. Chỉ biết interface `IApplicationDbContext`. |
| `HotelDesk.Infrastructure` | `AppDbContext` (EF Core + Pomelo MySQL), cấu hình bảng và index, migration, tạo JWT, băm mật khẩu BCrypt, dữ liệu mẫu. |
| `HotelDesk.Api` | Controller mỏng, xác thực JWT, phân quyền theo vai trò, `GlobalExceptionHandler` chuyển exception thành HTTP status. |
| `tests/HotelDesk.Tests` | 25 test xUnit trên SQLite in-memory dùng schema thật, với đồng hồ cố định (`TimeProvider`). |
| `client` | Vue 3 SPA. |

## Các quy tắc nghiệp vụ chính

**Trùng lịch.** Mỗi lần lưu trú là khoảng nửa mở `[nhận phòng, trả phòng)`. Hai đơn trùng khi `start1 < end2 && start2 < end1`, nên ngày trả phòng của đơn trước có thể là ngày nhận phòng của đơn sau. Đơn đã hủy hoặc đã trả phòng không chặn phòng.

**Đặt phòng đồng thời.** Kiểm tra trùng lịch và ghi đơn nằm trong cùng một transaction, và dòng của phòng bị khóa bằng `SELECT … FOR UPDATE` (`AppDbContext.LockRoomAsync`). Đã kiểm thử bằng 10 request đặt cùng phòng, cùng ngày gửi song song: **1 request thành công, 9 request nhận 409 Conflict**.

**Tính tiền khi trả phòng.**
- Số đêm = ngày trả thực tế − ngày nhận phòng, tối thiểu 1 đêm.
- Hóa đơn = số đêm × giá phòng + tổng dịch vụ − giảm giá. Giảm giá không được vượt tổng.
- Khách cần trả = hóa đơn − tiền cọc.
- Đơn giá dịch vụ được lưu tại thời điểm sử dụng, nên đổi bảng giá sau đó không làm sai hóa đơn cũ.

**Mã lỗi.**
| Mã | Khi nào |
| --- | --- |
| 400 | Dữ liệu sai hoặc vi phạm quy tắc nghiệp vụ, ví dụ trả phòng khi chưa nhận |
| 401 | Chưa đăng nhập hoặc sai mật khẩu |
| 403 | Sai vai trò |
| 404 | Không tìm thấy |
| 409 | Trùng dữ liệu hoặc phòng đã được đặt |

## Chạy trên máy

Yêu cầu: **.NET 10 SDK**, **Node.js 20.19+**, **MySQL 8 hoặc MariaDB 10.4+**. Có thể dùng MariaDB đi kèm XAMPP.

```bash
# 1. Tạo database rỗng (một lần)
mysql -u root -e "CREATE DATABASE hoteldesk CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;"

# 2. Backend: ở môi trường Development, migration và dữ liệu mẫu tự chạy khi khởi động
cd src/HotelDesk.Api
dotnet run --launch-profile http          # http://localhost:5175, Swagger: /swagger

# 3. Frontend (terminal khác)
cd client
npm ci
npm run dev                               # http://localhost:5173
```

Cấu hình nằm ở `src/HotelDesk.Api/appsettings.json`:
- `ConnectionStrings:Default`: chuỗi kết nối database.
- `Database:ServerVersion`: phiên bản server, ví dụ `8.0.36-mysql` hoặc `10.4.32-mariadb`.

**Tài khoản demo** chỉ được tạo ở môi trường Development (`appsettings.Development.json`):

| Vai trò | Tài khoản | Mật khẩu |
| --- | --- | --- |
| Quản trị viên | `admin` | `Admin@123` |
| Lễ tân | `letan` | `Letan@123` |

**Production:**
- Đặt khóa ký JWT qua biến môi trường `Jwt__SigningKey`, tối thiểu 32 ký tự. Ứng dụng từ chối khởi động nếu thiếu khóa.
- Đặt chuỗi kết nối qua `ConnectionStrings__Default`.
- Chạy migration bằng `dotnet ef database update`.

## Kiểm thử

```bash
dotnet test
```

Các test bao phủ:
- đặt trùng lịch, ngày liền kề, đơn đã hủy;
- ngày không hợp lệ, vượt sức chứa, phòng bảo trì;
- nhận phòng trước ngày đến;
- tính hóa đơn (số đêm, dịch vụ, giảm giá, tiền cọc), trả phòng trong ngày, giảm giá vượt tổng;
- giữ đơn giá dịch vụ tại thời điểm dùng;
- hủy sau khi nhận phòng;
- vòng đời trạng thái phòng.

## API chính

| Method | Endpoint | Quyền |
| --- | --- | --- |
| POST | `/api/auth/login` | Công khai |
| GET | `/api/rooms`, `/api/rooms/available?checkIn&checkOut&guests` | Nhân viên |
| POST | `/api/rooms/{id}/status` | Nhân viên |
| CRUD | `/api/room-types`, `/api/service-items` | Admin ghi, nhân viên đọc |
| GET/POST/PUT | `/api/customers` | Nhân viên |
| GET/POST | `/api/bookings` | Nhân viên |
| POST | `/api/bookings/{id}/check-in`, `/services`, `/check-out`, `/cancel` | Nhân viên |
| GET | `/api/reports/dashboard` | Nhân viên |
| GET | `/api/reports/revenue?from&to` | Admin |
| GET/POST/PUT | `/api/users` | Admin |

Danh sách đầy đủ có tại Swagger UI: `http://localhost:5175/swagger`.

## Công nghệ

- **Backend:** C# 14, .NET 10, ASP.NET Core Web API, Entity Framework Core 9, Pomelo MySQL provider, JWT Bearer, BCrypt, OpenAPI và Swagger UI.
- **Kiểm thử:** xUnit, SQLite in-memory.
- **Frontend:** Vue 3 (Composition API, `<script setup>`), Pinia, Vue Router, Axios, Vite.
- **CI:** GitHub Actions build, chạy test backend và build frontend.
