using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace HotelDesk.Api.Infrastructure;

public static class RateLimits
{
    /// <summary>Đăng ký, đăng nhập và gửi liên hệ của khách: các endpoint công khai có ghi dữ liệu hoặc dò mật khẩu.</summary>
    public const string PublicWrite = "public-write";

    public static IServiceCollection AddHotelRateLimits(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(PublicWrite, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
        });
}
