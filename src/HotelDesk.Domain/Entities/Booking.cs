using HotelDesk.Domain.Common;
using HotelDesk.Domain.Enums;

namespace HotelDesk.Domain.Entities;

/// <summary>
/// Đơn đặt phòng. Toàn bộ chuyển trạng thái và tính tiền nằm trong entity
/// để quy tắc nghiệp vụ chỉ có một nơi và kiểm thử được mà không cần database.
/// </summary>
public class Booking : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public int RoomId { get; set; }
    public Room Room { get; set; } = null!;
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckOutDate { get; set; }
    public int Guests { get; set; } = 1;
    public decimal Deposit { get; set; }

    /// <summary>
    /// Giá mỗi đêm chốt tại thời điểm đặt. Hóa đơn tính theo giá này, nên đổi giá loại phòng
    /// sau khi khách đã đặt không làm thay đổi số tiền khách phải trả.
    /// </summary>
    public decimal PricePerNight { get; set; }
    public string? Note { get; set; }
    public BookingSource Source { get; set; } = BookingSource.FrontDesk;
    public BookingStatus Status { get; private set; } = BookingStatus.Reserved;
    public DateTime? ActualCheckInAt { get; private set; }
    public DateTime? ActualCheckOutAt { get; private set; }

    public ICollection<BookingServiceUsage> ServiceUsages { get; set; } = new List<BookingServiceUsage>();
    public Invoice? Invoice { get; private set; }

    /// <summary>
    /// Hai khoảng [start, end) giao nhau khi start1 &lt; end2 và start2 &lt; end1.
    /// Ngày trả phòng của đơn này trùng ngày nhận phòng của đơn sau là hợp lệ.
    /// </summary>
    public static bool Overlaps(DateOnly start1, DateOnly end1, DateOnly start2, DateOnly end2)
        => start1 < end2 && start2 < end1;

    public static void ValidateStay(DateOnly checkIn, DateOnly checkOut, DateOnly today)
    {
        if (checkIn < today)
            throw new DomainException("Ngày nhận phòng không được ở quá khứ.");
        if (checkOut <= checkIn)
            throw new DomainException("Ngày trả phòng phải sau ngày nhận phòng ít nhất 1 đêm.");
    }

    public void CheckIn(DateTime now)
    {
        if (Status != BookingStatus.Reserved)
            throw new DomainException($"Chỉ nhận phòng được với đơn đang ở trạng thái đặt trước (hiện tại: {Status}).");
        if (DateOnly.FromDateTime(now) < CheckInDate)
            throw new DomainException($"Chưa đến ngày nhận phòng {CheckInDate:dd/MM/yyyy}.");

        Room.MarkOccupied();
        Status = BookingStatus.CheckedIn;
        ActualCheckInAt = now;
    }

    public BookingServiceUsage AddService(ServiceItem item, int quantity, DateTime now)
    {
        if (Status != BookingStatus.CheckedIn)
            throw new DomainException("Chỉ ghi nhận dịch vụ khi khách đang lưu trú.");
        if (!item.IsActive)
            throw new DomainException($"Dịch vụ \"{item.Name}\" đã ngừng cung cấp.");
        if (quantity <= 0)
            throw new DomainException("Số lượng dịch vụ phải lớn hơn 0.");

        var usage = new BookingServiceUsage
        {
            ServiceItem = item,
            ServiceItemId = item.Id,
            Quantity = quantity,
            UnitPrice = item.Price,
            UsedAt = now
        };
        ServiceUsages.Add(usage);
        return usage;
    }

    /// <summary>
    /// Số đêm tính tiền: từ ngày nhận phòng đến ngày trả thực tế, tối thiểu 1 đêm.
    /// </summary>
    public int CalculateNights(DateTime checkOutAt)
        => Math.Max(1, DateOnly.FromDateTime(checkOutAt).DayNumber - CheckInDate.DayNumber);

    public Invoice CheckOut(DateTime now, decimal discount, PaymentMethod paymentMethod, string invoiceCode)
    {
        if (Status != BookingStatus.CheckedIn)
            throw new DomainException("Chỉ trả phòng được với đơn đang lưu trú.");
        if (discount < 0)
            throw new DomainException("Giảm giá không được âm.");

        var nights = CalculateNights(now);
        var pricePerNight = PricePerNight;
        var roomCharge = nights * pricePerNight;
        var serviceCharge = ServiceUsages.Sum(s => s.Amount);
        var subtotal = roomCharge + serviceCharge;

        if (discount > subtotal)
            throw new DomainException("Giảm giá không được vượt quá tổng tiền.");

        var total = subtotal - discount;

        Room.MarkNeedsCleaning();
        Status = BookingStatus.CheckedOut;
        ActualCheckOutAt = now;

        Invoice = new Invoice
        {
            Code = invoiceCode,
            Booking = this,
            Nights = nights,
            PricePerNight = pricePerNight,
            RoomCharge = roomCharge,
            ServiceCharge = serviceCharge,
            Discount = discount,
            Deposit = Deposit,
            Total = total,
            AmountDue = total - Deposit,
            PaymentMethod = paymentMethod,
            IssuedAt = now
        };
        return Invoice;
    }

    public void Cancel()
    {
        if (Status != BookingStatus.Reserved)
            throw new DomainException("Chỉ hủy được đơn chưa nhận phòng.");
        Status = BookingStatus.Cancelled;
    }
}
