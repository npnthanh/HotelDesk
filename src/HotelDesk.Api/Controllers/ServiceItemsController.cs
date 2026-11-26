using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HotelDesk.Application.Features.ServiceItems;

namespace HotelDesk.Api.Controllers;

[ApiController]
[Route("api/service-items")]
[Authorize(Roles = Roles.Staff)]
public class ServiceItemsController(IServiceItemService service) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<ServiceItemDto>> GetAll([FromQuery] bool includeInactive, CancellationToken ct) => service.GetAllAsync(includeInactive, ct);

    [HttpPost, Authorize(Roles = Roles.Admin)]
    public Task<ServiceItemDto> Create(SaveServiceItemRequest request, CancellationToken ct) => service.CreateAsync(request, ct);

    [HttpPut("{id:int}"), Authorize(Roles = Roles.Admin)]
    public Task<ServiceItemDto> Update(int id, SaveServiceItemRequest request, CancellationToken ct) => service.UpdateAsync(id, request, ct);
}
