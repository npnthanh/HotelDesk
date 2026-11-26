using HotelDesk.Domain.Common;

namespace HotelDesk.Domain.Entities;

/// <summary>
/// Một lần sử dụng dịch vụ. Lưu lại đơn giá tại thời điểm dùng
/// để hóa đơn không đổi khi bảng giá dịch vụ thay đổi sau này.
/// </summary>
public class BookingServiceUsage : BaseEntity
{
    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;
    public int ServiceItemId { get; set; }
    public ServiceItem ServiceItem { get; set; } = null!;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public DateTime UsedAt { get; set; }

    public decimal Amount => Quantity * UnitPrice;
}
