using HotelDesk.Domain.Common;

namespace HotelDesk.Domain.Entities;

/// <summary>Ảnh giới thiệu một hạng phòng cho khách. Ảnh công khai; nội dung không đổi sau khi tải lên (đổi ảnh = ảnh mới).</summary>
public class RoomTypeImage : BaseEntity
{
    public int RoomTypeId { get; set; }
    public RoomType RoomType { get; set; } = null!;
    public int SortOrder { get; set; }
    public string ContentType { get; set; } = string.Empty;
    public byte[] Data { get; set; } = [];
}
