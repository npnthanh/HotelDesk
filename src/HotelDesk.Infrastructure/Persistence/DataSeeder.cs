using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using HotelDesk.Application.Abstractions;
using HotelDesk.Domain.Entities;
using HotelDesk.Domain.Enums;

namespace HotelDesk.Infrastructure.Persistence;

public class SeedOptions
{
    public const string Section = "Seed";

    /// <summary>Chỉ bật ở môi trường Development (appsettings.Development.json).</summary>
    public bool Enabled { get; set; }
    public string AdminPassword { get; set; } = string.Empty;
    public string ReceptionistPassword { get; set; } = string.Empty;

    /// <summary>Mật khẩu tài khoản khách demo (khách hàng có SĐT 0912345678) để thử trang web đặt phòng.</summary>
    public string GuestPassword { get; set; } = string.Empty;

    /// <summary>
    /// Bản chạy thật: tạo tài khoản quản trị đầu tiên khi bảng Users còn trống (đặt qua biến môi trường
    /// Seed__InitialAdminPassword). Sau khi đăng nhập, admin tạo tài khoản lễ tân và có thể bỏ biến này.
    /// </summary>
    public string InitialAdminUsername { get; set; } = "admin";
    public string InitialAdminPassword { get; set; } = string.Empty;
}

/// <summary>Áp dụng migration; tạo tài khoản admin đầu tiên (bản chạy thật) hoặc dữ liệu mẫu (phát triển) nếu database còn trống.</summary>
public class DataSeeder(AppDbContext db, IPasswordHasher hasher, IOptions<SeedOptions> options, TimeProvider clock, ILogger<DataSeeder> logger)
{
    public async Task RunAsync(CancellationToken ct = default)
    {
        await db.Database.MigrateAsync(ct);

        var seed = options.Value;
        if (!seed.Enabled)
        {
            await EnsureInitialAdminAsync(seed, ct);
            return;
        }
        if (!await db.Users.AnyAsync(ct)) await SeedSampleDataAsync(seed, ct);
        await SeedGuestAccountAsync(seed, ct);
    }

    private async Task EnsureInitialAdminAsync(SeedOptions seed, CancellationToken ct)
    {
        if (await db.Users.AnyAsync(ct)) return;
        if (seed.InitialAdminPassword.Length < 8)
        {
            logger.LogWarning("Chưa có tài khoản nhân viên nào. Đặt Seed__InitialAdminPassword (tối thiểu 8 ký tự) rồi khởi động lại để tạo tài khoản quản trị đầu tiên.");
            return;
        }

        var username = seed.InitialAdminUsername.Trim().ToLowerInvariant();
        db.Users.Add(new User { Username = username, FullName = "Quản trị viên", Role = UserRole.Admin, PasswordHash = hasher.Hash(seed.InitialAdminPassword) });
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Đã tạo tài khoản quản trị đầu tiên: {Username}.", username);
    }

    private async Task SeedSampleDataAsync(SeedOptions seed, CancellationToken ct)
    {
        if (seed.AdminPassword.Length < 8 || seed.ReceptionistPassword.Length < 8)
            throw new InvalidOperationException("Seed:AdminPassword và Seed:ReceptionistPassword phải có ít nhất 8 ký tự.");

        logger.LogInformation("Database trống, đang tạo dữ liệu mẫu...");

        db.Users.AddRange(
            new User { Username = "admin", FullName = "Quản trị viên", Role = UserRole.Admin, PasswordHash = hasher.Hash(seed.AdminPassword) },
            new User { Username = "letan", FullName = "Lễ tân ca sáng", Role = UserRole.Receptionist, PasswordHash = hasher.Hash(seed.ReceptionistPassword) });

        var standard = new RoomType { Name = "Standard", PricePerNight = 500_000, Capacity = 2, Description = "Phòng tiêu chuẩn, 1 giường đôi" };
        var deluxe = new RoomType { Name = "Deluxe", PricePerNight = 800_000, Capacity = 2, Description = "Ban công, view thành phố" };
        var family = new RoomType { Name = "Family", PricePerNight = 1_200_000, Capacity = 4, Description = "2 giường đôi cho gia đình" };
        var suite = new RoomType { Name = "Suite", PricePerNight = 2_000_000, Capacity = 2, Description = "Phòng khách riêng, bồn tắm" };
        db.RoomTypes.AddRange(standard, deluxe, family, suite);

        var rooms = new List<Room>();
        for (var floor = 1; floor <= 3; floor++)
        {
            for (var i = 1; i <= 5; i++)
            {
                var type = (floor, i) switch
                {
                    (3, 5) => suite,
                    (3, _) or (_, 5) => family,
                    (_, 4) => deluxe,
                    _ => standard
                };
                rooms.Add(new Room { Number = $"{floor}0{i}", Floor = floor, RoomType = type });
            }
        }
        rooms[^2].StartMaintenance();
        db.Rooms.AddRange(rooms);

        var water = new ServiceItem { Name = "Nước suối", Price = 15_000 };
        var beer = new ServiceItem { Name = "Bia lon", Price = 30_000 };
        var breakfast = new ServiceItem { Name = "Ăn sáng", Price = 100_000 };
        db.ServiceItems.AddRange(water, beer, breakfast,
            new ServiceItem { Name = "Giặt là (kg)", Price = 50_000 },
            new ServiceItem { Name = "Đưa đón sân bay", Price = 300_000 });

        var an = new Customer { FullName = "Nguyễn Văn An", Phone = "0912345678", Email = "an.nguyen@example.com" };
        var binh = new Customer { FullName = "Trần Thị Bình", Phone = "0987654321" };
        var cuong = new Customer { FullName = "Lê Minh Cường", Phone = "0905111222", IdentityNumber = "001099000123" };
        db.Customers.AddRange(an, binh, cuong);

        await db.SaveChangesAsync(ct);

        // Một khách đang lưu trú (nhận phòng hôm qua, đã dùng dịch vụ) và một đơn sẽ đến hôm nay.
        var now = clock.GetLocalNow().DateTime;
        var today = DateOnly.FromDateTime(now);

        var inHouse = new Booking
        {
            Code = "BK-DEMO-001",
            Customer = an,
            Room = rooms[0],
            CheckInDate = today.AddDays(-1),
            CheckOutDate = today.AddDays(1),
            Guests = 2,
            Deposit = 200_000,
            PricePerNight = rooms[0].RoomType.PricePerNight
        };
        db.Bookings.Add(inHouse);
        inHouse.CheckIn(now.AddDays(-1));
        inHouse.AddService(breakfast, 2, now.AddHours(-3));
        inHouse.AddService(water, 4, now.AddHours(-2));

        db.Bookings.Add(new Booking
        {
            Code = "BK-DEMO-002",
            Customer = binh,
            Room = rooms[3],
            CheckInDate = today,
            CheckOutDate = today.AddDays(2),
            Guests = 2,
            Deposit = 500_000,
            PricePerNight = rooms[3].RoomType.PricePerNight,
            Note = "Khách xin nhận phòng sớm"
        });

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Đã tạo dữ liệu mẫu: {Rooms} phòng, 2 tài khoản, 3 khách hàng.", rooms.Count);
    }

    /// <summary>
    /// Gắn mật khẩu cho khách mẫu nếu chưa có tài khoản khách nào. Chạy riêng với phần dữ liệu mẫu
    /// để database đã tạo trước khi có trang web của khách cũng nhận được tài khoản demo.
    /// </summary>
    private async Task SeedGuestAccountAsync(SeedOptions seed, CancellationToken ct)
    {
        if (seed.GuestPassword.Length < 8 || await db.Customers.AnyAsync(c => c.PasswordHash != null, ct)) return;

        var guest = await db.Customers.FirstOrDefaultAsync(c => c.Phone == "0912345678", ct);
        if (guest is null) return;

        guest.PasswordHash = hasher.Hash(seed.GuestPassword);
        guest.Email = guest.Email?.ToLowerInvariant();
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Đã tạo tài khoản khách demo: {Email} / SĐT {Phone}.", guest.Email, guest.Phone);
    }
}
