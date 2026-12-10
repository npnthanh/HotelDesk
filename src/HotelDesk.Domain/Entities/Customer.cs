using HotelDesk.Domain.Common;

namespace HotelDesk.Domain.Entities;

public class Customer : BaseEntity
{
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? IdentityNumber { get; set; }

    /// <summary>
    /// Mật khẩu (BCrypt) khi khách tự đăng ký tài khoản trên trang web.
    /// Null với khách do lễ tân tạo tại quầy: họ chưa có tài khoản đăng nhập.
    /// </summary>
    public string? PasswordHash { get; set; }

    public bool HasAccount => PasswordHash is not null;

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    /// <summary>Ảnh CCCD/hộ chiếu (mặt trước, mặt sau). Tự xóa sau một thời gian kể từ lần trả phòng cuối.</summary>
    public ICollection<CustomerIdentityImage> IdentityImages { get; set; } = new List<CustomerIdentityImage>();
}
