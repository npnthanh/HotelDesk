using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VntHotel.Application.Features.Reports;

namespace VntHotel.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize(Roles = Roles.Staff)]
public class ReportsController(IReportService service) : ControllerBase
{
    [HttpGet("dashboard")]
    public Task<DashboardDto> Dashboard(CancellationToken ct) => service.GetDashboardAsync(ct);

    [HttpGet("revenue"), Authorize(Roles = Roles.Admin)]
    public Task<IReadOnlyList<DailyRevenueDto>> Revenue([FromQuery] DateOnly from, [FromQuery] DateOnly to, CancellationToken ct)
        => service.GetDailyRevenueAsync(from, to, ct);
}
