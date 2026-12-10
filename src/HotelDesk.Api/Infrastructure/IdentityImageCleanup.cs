using HotelDesk.Application.Features.Customers;

namespace HotelDesk.Api.Infrastructure;

/// <summary>
/// Xóa ảnh CCCD hết hạn lưu (mặc định 30 ngày sau lần trả phòng cuối, cấu hình IdentityImages:RetentionDays).
/// Chạy lúc khởi động rồi mỗi 6 giờ một lần.
/// </summary>
public class IdentityImageCleanup(IServiceScopeFactory scopes, IConfiguration config, ILogger<IdentityImageCleanup> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(6);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var retention = TimeSpan.FromDays(config.GetValue("IdentityImages:RetentionDays", 30));
        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var deleted = await scope.ServiceProvider.GetRequiredService<IIdentityImageService>().PurgeExpiredAsync(retention, stoppingToken);
                if (deleted > 0) logger.LogInformation("Đã xóa {Count} ảnh CCCD hết hạn lưu ({Days} ngày).", deleted, retention.TotalDays);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Lỗi khi xóa ảnh CCCD hết hạn.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
