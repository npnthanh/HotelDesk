using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using HotelDesk.Domain.Entities;

namespace HotelDesk.Application.Abstractions;

/// <summary>
/// Cổng truy cập dữ liệu mà tầng Application dùng. Infrastructure hiện thực bằng EF Core + MySQL;
/// test hiện thực bằng SQLite in-memory.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<RoomType> RoomTypes { get; }
    DbSet<Room> Rooms { get; }
    DbSet<Customer> Customers { get; }
    DbSet<ServiceItem> ServiceItems { get; }
    DbSet<Booking> Bookings { get; }
    DbSet<BookingServiceUsage> BookingServiceUsages { get; }
    DbSet<Invoice> Invoices { get; }
    DbSet<ContactMessage> ContactMessages { get; }
    DbSet<CustomerIdentityImage> CustomerIdentityImages { get; }
    DbSet<RoomTypeImage> RoomTypeImages { get; }

    Task<int> SaveChangesAsync(CancellationToken ct = default);

    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct = default);

    /// <summary>
    /// Khóa dòng của phòng trong transaction hiện tại (SELECT ... FOR UPDATE trên MySQL)
    /// để hai lễ tân không thể cùng lúc đặt một phòng cho khoảng ngày giao nhau.
    /// </summary>
    Task LockRoomAsync(int roomId, CancellationToken ct = default);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public record AccessToken(string Token, DateTime ExpiresAt);

public interface ITokenService
{
    /// <summary>Token cho nhân viên: vai trò Admin hoặc Receptionist.</summary>
    AccessToken CreateToken(User user);

    /// <summary>Token cho khách đặt phòng trên trang web: vai trò Customer, sub là Id khách hàng.</summary>
    AccessToken CreateToken(Customer customer);
}
