namespace HotelDesk.Domain.Common;

/// <summary>
/// Lớp cơ sở cho mọi entity: khóa chính và thời điểm tạo/cập nhật (do DbContext tự gán).
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
