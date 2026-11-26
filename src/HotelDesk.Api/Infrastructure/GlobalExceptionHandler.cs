using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using HotelDesk.Application.Common;
using HotelDesk.Domain.Common;

namespace HotelDesk.Api.Infrastructure;

/// <summary>
/// Chuyển exception thành ProblemDetails (RFC 9457) với mã HTTP phù hợp,
/// để controller không cần try/catch và frontend luôn nhận cùng một định dạng lỗi.
/// </summary>
public class GlobalExceptionHandler(IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Không tìm thấy dữ liệu"),
            ConflictException => (StatusCodes.Status409Conflict, "Dữ liệu xung đột"),
            DomainException => (StatusCodes.Status400BadRequest, "Vi phạm quy tắc nghiệp vụ"),
            UnauthorizedException => (StatusCodes.Status401Unauthorized, "Không được phép"),
            _ => (StatusCodes.Status500InternalServerError, "Lỗi hệ thống")
        };

        if (status == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Lỗi không mong đợi khi xử lý {Method} {Path}", context.Request.Method, context.Request.Path);

        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                // Không trả chi tiết lỗi 500 ra ngoài để tránh lộ thông tin nội bộ.
                Detail = status == StatusCodes.Status500InternalServerError ? "Đã có lỗi xảy ra, vui lòng thử lại." : exception.Message
            }
        });
    }
}
