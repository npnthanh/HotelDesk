using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace HotelDesk.Api.Infrastructure;

public static class RateLimits
{
    /// <summary>Đăng ký, đăng nhập và gửi liên hệ của khách: các endpoint công khai có ghi dữ liệu hoặc dò mật khẩu.</summary>
    public const string PublicWrite = "public-write";

    /// <summary>Đăng nhập nhân viên: chặn dò mật khẩu tài khoản quản trị.</summary>
    public const string StaffLogin = "staff-login";

    public static IServiceCollection AddHotelRateLimits(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(PublicWrite, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));

            // 5 lần mỗi phút cho mỗi IP: đủ cho người gõ nhầm vài lần, quá chậm để dò mật khẩu.
            options.AddPolicy(StaffLogin, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) }));
        });
}
