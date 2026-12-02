# HotelDesk – Hệ thống quản lý khách sạn (ASP.NET Core + Vue 3)

Ứng dụng quản lý khách sạn gồm hai phần:
- **Trang web cho khách** (`/`): giao diện "Espresso & Champagne" nâng cấp từ website Laravel cũ VNT-Hotel; tra phòng trống, đặt phòng, xem và hủy đơn, gửi liên hệ.
- **Trang quản trị cho nhân viên** (`/admin`): sơ đồ phòng, khách hàng, đặt phòng, nhận/trả phòng, dịch vụ phát sinh, hóa đơn, báo cáo doanh thu và hộp thư liên hệ.

Backend là **ASP.NET Core Web API (.NET 10)** theo kiến trúc phân lớp, dùng **Entity Framework Core** với **MySQL/MariaDB**. Frontend là **Vue 3 + Pinia + Vue Router**.

| Tổng quan | Sơ đồ phòng | Chi tiết đơn & trả phòng |
| --- | --- | --- |
| ![Tổng quan](docs/screenshots/dashboard.jpg) | ![Sơ đồ phòng](docs/screenshots/rooms.jpg) | ![Chi tiết đơn](docs/screenshots/booking-detail.jpg) |

## Tính năng

**Trang web cho khách**
- **Các trang**: trang chủ `/`, tra phòng và đặt phòng `/book`, đăng nhập `/login`, đăng ký `/register`, lịch sử đặt phòng `/my-bookings`. Địa chỉ của website cũ (`/home`, `/login-customer`, `/home/{id}/booking`...) tự chuyển hướng sang địa chỉ mới.
- **Mã nguồn**: `client/src/site` (layout, style `site.css`, các trang trong `views/`), ảnh ở `client/public/images`. Thông tin liên hệ, mạng xã hội, đánh giá của khách và ảnh theo hạng phòng khai báo trong `client/src/site/hotel.js`; mục nào để trống thì tự ẩn.
- Trang khách và trang quản trị dùng hai bộ CSS riêng, không bao giờ nạp chung: chuyển giữa hai khu vực luôn tải lại trang (`client/src/router.js`).
- **Tài khoản khách**: đăng ký, đăng nhập bằng email hoặc số điện thoại. Tài khoản gắn vào hồ sơ khách hàng, nên đơn khách tự đặt và đơn lễ tân tạo nằm chung một lịch sử.
- **Tìm phòng trống theo hạng phòng** (`/api/public/availability`): số phòng còn trống và tổng tiền cho khoảng ngày đã chọn. Chưa đăng nhập vẫn xem được; chỉ cần đăng nhập ở bước xác nhận, lựa chọn được giữ lại.
- **Đặt phòng trực tuyến**: khách chọn loại phòng, hệ thống tự xếp một phòng trống thuộc loại đó, dùng cùng cơ chế khóa chống đặt trùng với lễ tân. Đơn được đánh dấu **Online** ở trang quản trị.
- **Lịch sử đặt phòng**: lọc theo sắp tới / đã hoàn tất / đã hủy, tự hủy đơn chưa nhận phòng (xác nhận ngay trên thẻ đơn).
- **Form liên hệ**: tin nhắn vào hộp thư "Liên hệ" của trang quản trị, có đếm tin chưa đọc.

**Trang quản trị**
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
| `tests/HotelDesk.Tests` | 41 test xUnit trên SQLite in-memory dùng schema thật, với đồng hồ cố định (`TimeProvider`). |
| `client` | Vue 3 SPA. |

## Các quy tắc nghiệp vụ chính

**Trùng lịch.** Mỗi lần lưu trú là khoảng nửa mở `[nhận phòng, trả phòng)`. Hai đơn trùng khi `start1 < end2 && start2 < end1`, nên ngày trả phòng của đơn trước có thể là ngày nhận phòng của đơn sau. Đơn đã hủy hoặc đã trả phòng không chặn phòng.

**Đặt phòng đồng thời.** Kiểm tra trùng lịch và ghi đơn nằm trong cùng một transaction, và dòng của phòng bị khóa bằng `SELECT … FOR UPDATE` (`AppDbContext.LockRoomAsync`). Đã kiểm thử bằng 10 request đặt cùng phòng, cùng ngày gửi song song: **1 request thành công, 9 request nhận 409 Conflict**.

**Tính tiền khi trả phòng.**
- Số đêm = ngày trả thực tế − ngày nhận phòng, tối thiểu 1 đêm.
- Hóa đơn = số đêm × giá phòng + tổng dịch vụ − giảm giá. Giảm giá không được vượt tổng.
- Giá phòng được chốt lúc đặt (cột `Bookings.PricePerNight`): đổi giá hạng phòng sau đó chỉ áp dụng cho đơn mới.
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
npm run dev                               # Trang khách: http://localhost:5173 · Quản trị: http://localhost:5173/admin
```

Cấu hình nằm ở `src/HotelDesk.Api/appsettings.json`:
- `ConnectionStrings:Default`: chuỗi kết nối database.
- `Database:ServerVersion`: phiên bản server, ví dụ `8.0.36-mysql` hoặc `10.4.32-mariadb`.

**Tài khoản demo** chỉ được tạo ở môi trường Development (`appsettings.Development.json`):

| Vai trò | Tài khoản | Mật khẩu |
| --- | --- | --- |
| Quản trị viên | `admin` | `Admin@123` |
| Lễ tân | `letan` | `Letan@123` |
| Khách (trang web) | `an.nguyen@example.com` hoặc `0912345678` | `Khach@123` |

**Triển khai thật** (Docker Compose, HTTPS tự động, sao lưu database mỗi đêm): xem [deploy/README.md](deploy/README.md).
- Khi khởi động, ứng dụng tự áp migration ở mọi môi trường.
- Database còn trống thì tạo tài khoản `admin` từ biến `Seed__InitialAdminPassword`.
- Khóa ký JWT đặt qua biến `Jwt__SigningKey` (tối thiểu 32 ký tự). Ứng dụng từ chối khởi động nếu thiếu khóa.
- "Hôm nay" và giờ ghi nhận tính theo `Hotel:TimeZone` (mặc định `Asia/Ho_Chi_Minh`), không theo múi giờ máy chủ.
- Swagger chỉ bật ở Development (hoặc khi đặt `Swagger:Enabled=true`).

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
- vòng đời trạng thái phòng;
- đặt phòng trực tuyến: tự xếp phòng trống, bỏ qua phòng đã đặt hoặc bảo trì, báo hết phòng, vượt sức chứa;
- đếm phòng trống theo loại phòng;
- khách chỉ xem và hủy được đơn của mình;
- đăng ký/đăng nhập khách, không cho đăng ký bằng số điện thoại của khách lễ tân đã tạo (tránh xem trộm lịch sử lưu trú).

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
| GET | `/api/contact-messages`, `/api/contact-messages/unread-count` | Nhân viên |
| PUT | `/api/contact-messages/{id}/read` | Nhân viên |
| GET | `/api/public/room-types`, `/api/public/services`, `/api/public/availability?checkIn&checkOut&guests` | Công khai |
| POST | `/api/public/contact` | Công khai, giới hạn 10 lần/phút/IP |
| POST | `/api/guest/register`, `/api/guest/login` | Công khai, giới hạn 10 lần/phút/IP |
| GET | `/api/guest/me`, `/api/guest/bookings` | Khách |
| POST | `/api/guest/bookings`, `/api/guest/bookings/{id}/cancel` | Khách |

Token của khách mang vai trò `Customer`, không gọi được API nhân viên (403).

Danh sách đầy đủ có tại Swagger UI: `http://localhost:5175/swagger`.

## Công nghệ

- **Backend:** C# 14, .NET 10, ASP.NET Core Web API, Entity Framework Core 9, Pomelo MySQL provider, JWT Bearer, BCrypt, OpenAPI và Swagger UI.
- **Kiểm thử:** xUnit, SQLite in-memory.
- **Frontend:** Vue 3 (Composition API, `<script setup>`), Pinia, Vue Router, Axios, Vite.
- **CI:** GitHub Actions build, chạy test backend và build frontend.
