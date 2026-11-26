namespace HotelDesk.Application.Common;

/// <summary>Không tìm thấy bản ghi → HTTP 404.</summary>
public class NotFoundException(string entity, object key)
    : Exception($"Không tìm thấy {entity} với khóa '{key}'.");

/// <summary>Dữ liệu xung đột (trùng mã, phòng đã có người đặt...) → HTTP 409.</summary>
public class ConflictException(string message) : Exception(message);

/// <summary>Sai thông tin đăng nhập hoặc tài khoản bị khóa → HTTP 401.</summary>
public class UnauthorizedException(string message) : Exception(message);
