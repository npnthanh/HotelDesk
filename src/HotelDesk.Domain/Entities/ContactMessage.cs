using HotelDesk.Domain.Common;

namespace HotelDesk.Domain.Entities;

/// <summary>Tin nhắn khách gửi từ form liên hệ trên trang web, lễ tân xem và đánh dấu đã đọc.</summary>
public class ContactMessage : BaseEntity
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
}
