using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using HotelDesk.Domain.Entities;
using HotelDesk.Domain.Enums;

namespace HotelDesk.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.Property(x => x.Username).HasMaxLength(50).IsRequired();
        b.Property(x => x.PasswordHash).HasMaxLength(100).IsRequired();
        b.Property(x => x.FullName).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.Username).IsUnique();
    }
}

public class RoomTypeConfiguration : IEntityTypeConfiguration<RoomType>
{
    public void Configure(EntityTypeBuilder<RoomType> b)
    {
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.PricePerNight).HasPrecision(18, 2);
        b.Property(x => x.Description).HasMaxLength(500);
        b.HasIndex(x => x.Name).IsUnique();
    }
}

public class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> b)
    {
        b.Property(x => x.Number).HasMaxLength(10).IsRequired();
        b.Property(x => x.Note).HasMaxLength(500);
        b.HasIndex(x => x.Number).IsUnique();
        b.HasOne(x => x.RoomType).WithMany(t => t.Rooms).HasForeignKey(x => x.RoomTypeId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> b)
    {
        b.Property(x => x.FullName).HasMaxLength(100).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(15).IsRequired();
        b.Property(x => x.Email).HasMaxLength(100);
        b.Property(x => x.IdentityNumber).HasMaxLength(20);
        b.Property(x => x.PasswordHash).HasMaxLength(100);
        b.Ignore(x => x.HasAccount);
        b.HasIndex(x => x.Phone).IsUnique();
        b.HasIndex(x => x.Email);
        b.HasIndex(x => x.FullName);
    }
}

public class ServiceItemConfiguration : IEntityTypeConfiguration<ServiceItem>
{
    public void Configure(EntityTypeBuilder<ServiceItem> b)
    {
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.Price).HasPrecision(18, 2);
        b.HasIndex(x => x.Name).IsUnique();
    }
}

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> b)
    {
        b.Property(x => x.Code).HasMaxLength(20).IsRequired();
        b.Property(x => x.Deposit).HasPrecision(18, 2);
        b.Property(x => x.PricePerNight).HasPrecision(18, 2);
        b.Property(x => x.Note).HasMaxLength(500);
        b.Property(x => x.Source).HasDefaultValue(BookingSource.FrontDesk).HasSentinel(0);
        b.HasIndex(x => x.Code).IsUnique();
        b.HasIndex(x => x.CustomerId);

        // Phục vụ truy vấn kiểm tra trùng lịch: WHERE RoomId = ? AND Status IN (...) AND khoảng ngày giao nhau.
        b.HasIndex(x => new { x.RoomId, x.Status, x.CheckInDate, x.CheckOutDate });

        b.HasOne(x => x.Customer).WithMany(c => c.Bookings).HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Room).WithMany(r => r.Bookings).HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Invoice).WithOne(i => i.Booking).HasForeignKey<Invoice>(i => i.BookingId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.ServiceUsages).WithOne(s => s.Booking).HasForeignKey(s => s.BookingId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class BookingServiceUsageConfiguration : IEntityTypeConfiguration<BookingServiceUsage>
{
    public void Configure(EntityTypeBuilder<BookingServiceUsage> b)
    {
        b.Property(x => x.UnitPrice).HasPrecision(18, 2);
        b.Ignore(x => x.Amount);
        b.HasOne(x => x.ServiceItem).WithMany().HasForeignKey(x => x.ServiceItemId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> b)
    {
        b.Property(x => x.Code).HasMaxLength(20).IsRequired();
        b.HasIndex(x => x.Code).IsUnique();
        b.HasIndex(x => x.IssuedAt);
        foreach (var money in new[] { nameof(Invoice.PricePerNight), nameof(Invoice.RoomCharge), nameof(Invoice.ServiceCharge),
                                      nameof(Invoice.Discount), nameof(Invoice.Deposit), nameof(Invoice.Total), nameof(Invoice.AmountDue) })
            b.Property<decimal>(money).HasPrecision(18, 2);
    }
}

public class ContactMessageConfiguration : IEntityTypeConfiguration<ContactMessage>
{
    public void Configure(EntityTypeBuilder<ContactMessage> b)
    {
        b.Property(x => x.FullName).HasMaxLength(100).IsRequired();
        b.Property(x => x.Email).HasMaxLength(100).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(15);
        b.Property(x => x.Message).HasMaxLength(2000).IsRequired();
        b.HasIndex(x => x.IsRead);
    }
}

public class CustomerIdentityImageConfiguration : IEntityTypeConfiguration<CustomerIdentityImage>
{
    public void Configure(EntityTypeBuilder<CustomerIdentityImage> b)
    {
        b.Property(x => x.ContentType).HasMaxLength(30).IsRequired();
        b.Property(x => x.Data).IsRequired();
        // Mỗi khách tối đa một ảnh cho mỗi mặt: tải lại là thay ảnh cũ.
        b.HasIndex(x => new { x.CustomerId, x.Side }).IsUnique();
        b.HasOne(x => x.Customer).WithMany(c => c.IdentityImages).HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class RoomTypeImageConfiguration : IEntityTypeConfiguration<RoomTypeImage>
{
    public void Configure(EntityTypeBuilder<RoomTypeImage> b)
    {
        b.Property(x => x.ContentType).HasMaxLength(30).IsRequired();
        b.Property(x => x.Data).IsRequired();
        b.HasIndex(x => new { x.RoomTypeId, x.SortOrder });
        b.HasOne(x => x.RoomType).WithMany(t => t.Images).HasForeignKey(x => x.RoomTypeId).OnDelete(DeleteBehavior.Cascade);
    }
}
