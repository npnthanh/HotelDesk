using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using HotelDesk.Application.Abstractions;
using HotelDesk.Domain.Common;
using HotelDesk.Domain.Entities;

namespace HotelDesk.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options, TimeProvider clock)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<RoomType> RoomTypes => Set<RoomType>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<ServiceItem> ServiceItems => Set<ServiceItem>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingServiceUsage> BookingServiceUsages => Set<BookingServiceUsage>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();
    public DbSet<CustomerIdentityImage> CustomerIdentityImages => Set<CustomerIdentityImage>();
    public DbSet<RoomTypeImage> RoomTypeImages => Set<RoomTypeImage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        var now = clock.GetLocalNow().DateTime;
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added) entry.Entity.CreatedAt = now;
            else if (entry.State == EntityState.Modified) entry.Entity.UpdatedAt = now;
        }
        return base.SaveChangesAsync(ct);
    }

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct = default)
        => Database.BeginTransactionAsync(ct);

    public async Task LockRoomAsync(int roomId, CancellationToken ct = default)
    {
        if (Database.CurrentTransaction is null)
            throw new InvalidOperationException("LockRoomAsync phải được gọi bên trong một transaction.");

        // SQLite (dùng cho test) không có FOR UPDATE và vốn chỉ cho một writer tại một thời điểm.
        if (Database.ProviderName?.Contains("MySql", StringComparison.OrdinalIgnoreCase) == true)
            await Database.ExecuteSqlAsync($"SELECT Id FROM Rooms WHERE Id = {roomId} FOR UPDATE", ct);
    }
}
