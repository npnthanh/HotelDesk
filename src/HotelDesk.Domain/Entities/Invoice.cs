using HotelDesk.Domain.Common;
using HotelDesk.Domain.Enums;

namespace HotelDesk.Domain.Entities;

public class Invoice : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;
    public int Nights { get; set; }
    public decimal PricePerNight { get; set; }
    public decimal RoomCharge { get; set; }
    public decimal ServiceCharge { get; set; }
    public decimal Discount { get; set; }
    public decimal Deposit { get; set; }

    /// <summary>Tổng tiền sau giảm giá.</summary>
    public decimal Total { get; set; }

    /// <summary>Số tiền khách cần thanh toán thêm (đã trừ tiền đặt cọc).</summary>
    public decimal AmountDue { get; set; }

    public PaymentMethod PaymentMethod { get; set; }
    public DateTime IssuedAt { get; set; }
}
