namespace HotelDesk.Domain.Common;

/// <summary>
/// Vi phạm quy tắc nghiệp vụ (ví dụ: trả phòng khi chưa nhận phòng).
/// API chuyển thành HTTP 400 kèm thông báo cho người dùng.
/// </summary>
public class DomainException(string message) : Exception(message);
