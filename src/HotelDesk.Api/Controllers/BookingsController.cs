using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HotelDesk.Application.Common;
using HotelDesk.Application.Features.Bookings;

namespace HotelDesk.Api.Controllers;

[ApiController]
[Route("api/bookings")]
[Authorize(Roles = Roles.Staff)]
public class BookingsController(IBookingService service) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<BookingListItemDto>> GetPaged([FromQuery] BookingQuery query, CancellationToken ct) => service.GetPagedAsync(query, ct);

    [HttpGet("{id:int}")]
    public Task<BookingDetailDto> Get(int id, CancellationToken ct) => service.GetByIdAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<BookingDetailDto>> Create(CreateBookingRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Booking.Id }, created);
    }

    [HttpPost("{id:int}/check-in")]
    public Task<BookingDetailDto> CheckIn(int id, CancellationToken ct) => service.CheckInAsync(id, ct);

    [HttpPost("{id:int}/services")]
    public Task<BookingDetailDto> AddService(int id, AddServiceRequest request, CancellationToken ct) => service.AddServiceAsync(id, request, ct);

    [HttpPost("{id:int}/check-out")]
    public Task<BookingDetailDto> CheckOut(int id, CheckOutRequest request, CancellationToken ct) => service.CheckOutAsync(id, request, ct);

    [HttpPost("{id:int}/cancel")]
    public Task<BookingDetailDto> Cancel(int id, CancellationToken ct) => service.CancelAsync(id, ct);
}
