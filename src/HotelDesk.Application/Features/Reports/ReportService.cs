using Microsoft.EntityFrameworkCore;
using HotelDesk.Application.Abstractions;
using HotelDesk.Application.Common;
using HotelDesk.Domain.Enums;

namespace HotelDesk.Application.Features.Reports;

public record DashboardDto(
    int TotalRooms, int AvailableRooms, int OccupiedRooms, int CleaningRooms, int MaintenanceRooms,
    double OccupancyRate, int ArrivalsToday, int DeparturesToday, int InHouseBookings,
    decimal RevenueToday, decimal RevenueThisMonth);

public record DailyRevenueDto(DateOnly Date, int InvoiceCount, decimal RoomRevenue, decimal ServiceRevenue, decimal Total);

public interface IReportService
{
    Task<DashboardDto> GetDashboardAsync(CancellationToken ct);
    Task<IReadOnlyList<DailyRevenueDto>> GetDailyRevenueAsync(DateOnly from, DateOnly to, CancellationToken ct);
}

public class ReportService(IApplicationDbContext db, TimeProvider clock) : IReportService
{
    public async Task<DashboardDto> GetDashboardAsync(CancellationToken ct)
    {
        var now = clock.GetLocalNow().DateTime;
        var today = DateOnly.FromDateTime(now);
        var monthStart = new DateTime(now.Year, now.Month, 1);

        var statusCounts = await db.Rooms
            .GroupBy(r => r.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, ct);
        int Count(RoomStatus s) => statusCounts.GetValueOrDefault(s);

        var total = statusCounts.Values.Sum();
        var sellable = total - Count(RoomStatus.Maintenance);

        var arrivals = await db.Bookings.CountAsync(b => b.Status == BookingStatus.Reserved && b.CheckInDate == today, ct);
        var departures = await db.Bookings.CountAsync(b => b.Status == BookingStatus.CheckedIn && b.CheckOutDate <= today, ct);
        var inHouse = await db.Bookings.CountAsync(b => b.Status == BookingStatus.CheckedIn, ct);

        var monthInvoices = await db.Invoices
            .Where(i => i.IssuedAt >= monthStart)
            .Select(i => new { i.IssuedAt, i.Total })
            .ToListAsync(ct);

        return new DashboardDto(
            total, Count(RoomStatus.Available), Count(RoomStatus.Occupied), Count(RoomStatus.Cleaning), Count(RoomStatus.Maintenance),
            sellable == 0 ? 0 : Math.Round(100.0 * Count(RoomStatus.Occupied) / sellable, 1),
            arrivals, departures, inHouse,
            monthInvoices.Where(i => DateOnly.FromDateTime(i.IssuedAt) == today).Sum(i => i.Total),
            monthInvoices.Sum(i => i.Total));
    }

    public async Task<IReadOnlyList<DailyRevenueDto>> GetDailyRevenueAsync(DateOnly from, DateOnly to, CancellationToken ct)
    {
        if (to < from) throw new ConflictException("Ngày kết thúc phải sau ngày bắt đầu.");
        if (to.DayNumber - from.DayNumber > 366) throw new ConflictException("Chỉ xem tối đa 1 năm mỗi lần.");

        var start = from.ToDateTime(TimeOnly.MinValue);
        var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue);

        // Lấy dữ liệu đã lọc rồi gom nhóm trong bộ nhớ: đủ nhanh cho báo cáo theo ngày
        // và không phụ thuộc khả năng dịch GROUP BY DATE() của từng provider.
        var invoices = await db.Invoices.AsNoTracking()
            .Where(i => i.IssuedAt >= start && i.IssuedAt < end)
            .Select(i => new { i.IssuedAt, i.RoomCharge, i.ServiceCharge, i.Total })
            .ToListAsync(ct);

        var byDay = invoices.GroupBy(i => DateOnly.FromDateTime(i.IssuedAt)).ToDictionary(g => g.Key);

        // Trả đủ mọi ngày trong khoảng (ngày không có doanh thu = 0) để frontend vẽ biểu đồ liền mạch.
        return Enumerable.Range(0, to.DayNumber - from.DayNumber + 1)
            .Select(offset => from.AddDays(offset))
            .Select(day => byDay.TryGetValue(day, out var g)
                ? new DailyRevenueDto(day, g.Count(), g.Sum(i => i.RoomCharge), g.Sum(i => i.ServiceCharge), g.Sum(i => i.Total))
                : new DailyRevenueDto(day, 0, 0, 0, 0))
            .ToList();
    }
}
