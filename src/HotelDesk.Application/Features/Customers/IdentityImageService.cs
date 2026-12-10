using Microsoft.EntityFrameworkCore;
using HotelDesk.Application.Abstractions;
using HotelDesk.Application.Common;
using HotelDesk.Domain.Common;
using HotelDesk.Domain.Entities;
using HotelDesk.Domain.Enums;

namespace HotelDesk.Application.Features.Customers;

/// <summary>Thời điểm tải lên của từng mặt; null là chưa có ảnh.</summary>
public record IdentityImageStatus(DateTime? FrontUploadedAt, DateTime? BackUploadedAt);

public interface IIdentityImageService
{
    Task<IdentityImageStatus> GetStatusAsync(int customerId, CancellationToken ct);
    Task<ImageFile> GetAsync(int customerId, IdentityImageSide side, CancellationToken ct);
    Task<IdentityImageStatus> SaveAsync(int customerId, IdentityImageSide side, byte[] data, CancellationToken ct);
    Task<IdentityImageStatus> DeleteAsync(int customerId, IdentityImageSide side, CancellationToken ct);

    /// <summary>Xóa ảnh hết hạn lưu. Trả về số ảnh đã xóa.</summary>
    Task<int> PurgeExpiredAsync(TimeSpan retention, CancellationToken ct);
}

/// <summary>
/// Ảnh CCCD/hộ chiếu của khách. Dữ liệu cá nhân nhạy cảm nên:
/// - chỉ nhận JPEG, PNG, WebP, nhận diện bằng nội dung file chứ không tin đuôi tên hay Content-Type trình duyệt gửi;
/// - không lưu lâu: PurgeExpiredAsync xóa ảnh khi khách không còn đơn đang đặt / đang ở
///   và đã quá hạn kể từ mốc muộn hơn giữa lần trả phòng cuối và lúc tải ảnh.
/// </summary>
public class IdentityImageService(IApplicationDbContext db, TimeProvider clock) : IIdentityImageService
{
    public const int MaxBytes = ImageFiles.MaxBytes;

    public async Task<IdentityImageStatus> GetStatusAsync(int customerId, CancellationToken ct)
    {
        await EnsureCustomerAsync(customerId, ct);
        var images = await db.CustomerIdentityImages.AsNoTracking()
            .Where(i => i.CustomerId == customerId)
            .Select(i => new { i.Side, UploadedAt = i.UpdatedAt ?? i.CreatedAt })
            .ToListAsync(ct);
        return new IdentityImageStatus(
            images.FirstOrDefault(i => i.Side == IdentityImageSide.Front)?.UploadedAt,
            images.FirstOrDefault(i => i.Side == IdentityImageSide.Back)?.UploadedAt);
    }

    public async Task<ImageFile> GetAsync(int customerId, IdentityImageSide side, CancellationToken ct) =>
        await db.CustomerIdentityImages.AsNoTracking()
            .Where(i => i.CustomerId == customerId && i.Side == side)
            .Select(i => new ImageFile(i.Data, i.ContentType))
            .FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException("ảnh giấy tờ", $"{customerId}/{side}");

    public async Task<IdentityImageStatus> SaveAsync(int customerId, IdentityImageSide side, byte[] data, CancellationToken ct)
    {
        if (!Enum.IsDefined(side)) throw new DomainException("Mặt ảnh không hợp lệ.");
        var contentType = ImageFiles.Validate(data);

        await EnsureCustomerAsync(customerId, ct);
        var image = await db.CustomerIdentityImages.FirstOrDefaultAsync(i => i.CustomerId == customerId && i.Side == side, ct);
        if (image is null)
        {
            image = new CustomerIdentityImage { CustomerId = customerId, Side = side };
            db.CustomerIdentityImages.Add(image);
        }
        image.Data = data;
        image.ContentType = contentType;
        await db.SaveChangesAsync(ct);
        return await GetStatusAsync(customerId, ct);
    }

    public async Task<IdentityImageStatus> DeleteAsync(int customerId, IdentityImageSide side, CancellationToken ct)
    {
        var image = await db.CustomerIdentityImages.FirstOrDefaultAsync(i => i.CustomerId == customerId && i.Side == side, ct);
        if (image is not null)
        {
            db.CustomerIdentityImages.Remove(image);
            await db.SaveChangesAsync(ct);
        }
        return await GetStatusAsync(customerId, ct);
    }

    public async Task<int> PurgeExpiredAsync(TimeSpan retention, CancellationToken ct)
    {
        var cutoff = clock.GetLocalNow().DateTime - retention;
        var expiredIds = await db.CustomerIdentityImages
            .Where(i => !i.Customer.Bookings.Any(b => b.Status == BookingStatus.Reserved || b.Status == BookingStatus.CheckedIn))
            .Where(i => (i.UpdatedAt ?? i.CreatedAt) <= cutoff)
            .Where(i => !i.Customer.Bookings.Any(b => b.Status == BookingStatus.CheckedOut && b.ActualCheckOutAt > cutoff))
            .Select(i => i.Id)
            .ToListAsync(ct);
        if (expiredIds.Count == 0) return 0;
        return await db.CustomerIdentityImages.Where(i => expiredIds.Contains(i.Id)).ExecuteDeleteAsync(ct);
    }

    private async Task EnsureCustomerAsync(int customerId, CancellationToken ct)
    {
        if (!await db.Customers.AnyAsync(c => c.Id == customerId, ct))
            throw new NotFoundException("khách hàng", customerId);
    }
}
