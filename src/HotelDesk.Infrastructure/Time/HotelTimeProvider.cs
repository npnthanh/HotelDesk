namespace HotelDesk.Infrastructure.Time;

/// <summary>
/// Đồng hồ hệ thống nhưng "giờ địa phương" luôn là múi giờ của khách sạn (mặc định Asia/Ho_Chi_Minh),
/// không phụ thuộc múi giờ của máy chủ. Máy chủ cloud/Docker thường chạy UTC; nếu dùng giờ máy thì
/// từ 0h đến 7h sáng "hôm nay" bị lùi một ngày: chặn nhận phòng, tính sai số đêm, báo cáo lệch ngày.
/// </summary>
public sealed class HotelTimeProvider(TimeZoneInfo zone) : TimeProvider
{
    public const string DefaultZoneId = "Asia/Ho_Chi_Minh";

    public override TimeZoneInfo LocalTimeZone => zone;

    public static HotelTimeProvider Create(string? zoneId) => new(FindZone(string.IsNullOrWhiteSpace(zoneId) ? DefaultZoneId : zoneId));

    /// <summary>
    /// Tìm múi giờ theo Id IANA hoặc Windows. Ảnh Docker tối giản có thể thiếu dữ liệu tzdata,
    /// khi đó dùng UTC+7 cố định cho giờ Việt Nam (Việt Nam không đổi giờ theo mùa).
    /// </summary>
    private static TimeZoneInfo FindZone(string zoneId)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(zoneId);
        }
        catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            if (zoneId is DefaultZoneId or "SE Asia Standard Time")
                return TimeZoneInfo.CreateCustomTimeZone(DefaultZoneId, TimeSpan.FromHours(7), "Giờ Việt Nam (UTC+07:00)", "ICT");
            throw new InvalidOperationException($"Không tìm thấy múi giờ \"{zoneId}\" (cấu hình Hotel:TimeZone).", e);
        }
    }
}
