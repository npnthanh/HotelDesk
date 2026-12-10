using HotelDesk.Domain.Common;

namespace HotelDesk.Domain.Entities;

public class RoomType : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public decimal PricePerNight { get; set; }
    public int Capacity { get; set; }
    public string? Description { get; set; }

    public ICollection<Room> Rooms { get; set; } = new List<Room>();

    /// <summary>Ảnh giới thiệu cho khách; ảnh có SortOrder nhỏ nhất là ảnh bìa.</summary>
    public ICollection<RoomTypeImage> Images { get; set; } = new List<RoomTypeImage>();
}
