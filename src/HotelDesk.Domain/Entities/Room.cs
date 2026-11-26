using HotelDesk.Domain.Common;
using HotelDesk.Domain.Enums;

namespace HotelDesk.Domain.Entities;

/// <summary>
/// Phòng khách sạn. Trạng thái chỉ được đổi qua các phương thức bên dưới
/// để luôn tuân theo vòng đời: Trống → Có khách → Dọn dẹp → Trống.
/// </summary>
public class Room : BaseEntity
{
    public string Number { get; set; } = string.Empty;
    public int Floor { get; set; }
    public int RoomTypeId { get; set; }
    public RoomType RoomType { get; set; } = null!;
    public RoomStatus Status { get; private set; } = RoomStatus.Available;
    public string? Note { get; set; }

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    public void MarkOccupied()
    {
        if (Status != RoomStatus.Available)
            throw new DomainException($"Phòng {Number} đang ở trạng thái {Status}, không thể nhận khách.");
        Status = RoomStatus.Occupied;
    }

    public void MarkNeedsCleaning()
    {
        if (Status != RoomStatus.Occupied)
            throw new DomainException($"Phòng {Number} không có khách nên không cần chuyển sang dọn dẹp.");
        Status = RoomStatus.Cleaning;
    }

    public void MarkCleaned()
    {
        if (Status != RoomStatus.Cleaning)
            throw new DomainException($"Phòng {Number} không ở trạng thái dọn dẹp.");
        Status = RoomStatus.Available;
    }

    public void StartMaintenance()
    {
        if (Status == RoomStatus.Occupied)
            throw new DomainException($"Phòng {Number} đang có khách, không thể chuyển sang bảo trì.");
        Status = RoomStatus.Maintenance;
    }

    public void FinishMaintenance()
    {
        if (Status != RoomStatus.Maintenance)
            throw new DomainException($"Phòng {Number} không ở trạng thái bảo trì.");
        Status = RoomStatus.Available;
    }
}
