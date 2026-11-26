using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HotelDesk.Application.Features.Reports;

namespace HotelDesk.Api.Controllers;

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
