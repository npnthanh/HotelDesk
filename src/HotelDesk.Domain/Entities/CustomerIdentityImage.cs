using HotelDesk.Domain.Common;
using HotelDesk.Domain.Enums;

namespace HotelDesk.Domain.Entities;

/// <summary>
/// Ảnh giấy tờ tùy thân của khách (một mặt). Để bảng riêng để danh sách khách hàng không phải tải dữ liệu ảnh.
/// Dữ liệu nhạy cảm: chỉ nhân viên và chính khách đó xem được, và tự xóa khi hết hạn lưu (IdentityImageService.PurgeExpiredAsync).
/// </summary>
public class CustomerIdentityImage : BaseEntity
{
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public IdentityImageSide Side { get; set; }
    public string ContentType { get; set; } = string.Empty;
    public byte[] Data { get; set; } = [];
}
