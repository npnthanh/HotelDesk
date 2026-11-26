using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using HotelDesk.Domain.Entities;
using HotelDesk.Infrastructure.Persistence;

namespace HotelDesk.Tests;

/// <summary>Đồng hồ cố định để test không phụ thuộc ngày giờ thật.</summary>
public sealed class FixedClock(DateTime now) : TimeProvider
{
    public DateTime Now { get; set; } = now;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(Now, DateTimeKind.Unspecified), TimeSpan.Zero);
}

/// <summary>
/// Database SQLite in-memory dùng chung schema thật của AppDbContext (khóa ngoại, unique index...),
/// sát thực tế hơn EF InMemory provider.
/// </summary>
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;

    public FixedClock Clock { get; } = new(new DateTime(2026, 12, 1, 9, 0, 0));
    public AppDbContext Db { get; }

    public RoomType Standard { get; } = new() { Name = "Standard", PricePerNight = 500_000, Capacity = 2 };
    public Room Room101 { get; }
    public Room Room102 { get; }
    public Customer Customer { get; } = new() { FullName = "Nguyễn Văn An", Phone = "0912345678" };
    public ServiceItem Breakfast { get; } = new() { Name = "Ăn sáng", Price = 100_000 };
    public ServiceItem Water { get; } = new() { Name = "Nước suối", Price = 15_000 };

    public DateOnly Today => DateOnly.FromDateTime(Clock.Now);

    public TestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        Db = NewContext();
        Db.Database.EnsureCreated();

        Room101 = new Room { Number = "101", Floor = 1, RoomType = Standard };
        Room102 = new Room { Number = "102", Floor = 1, RoomType = Standard };
        Db.AddRange(Standard, Room101, Room102, Customer, Breakfast, Water);
        Db.SaveChanges();
    }

    /// <summary>Context mới trên cùng database, dùng để kiểm tra dữ liệu đã thực sự được lưu.</summary>
    public AppDbContext NewContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options, Clock);

    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
    }
}
