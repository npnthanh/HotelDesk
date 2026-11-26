using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HotelDesk.Application.Features.RoomTypes;

namespace HotelDesk.Api.Controllers;

[ApiController]
[Route("api/room-types")]
[Authorize(Roles = Roles.Staff)]
public class RoomTypesController(IRoomTypeService service) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<RoomTypeDto>> GetAll(CancellationToken ct) => service.GetAllAsync(ct);

    [HttpGet("{id:int}")]
    public Task<RoomTypeDto> Get(int id, CancellationToken ct) => service.GetByIdAsync(id, ct);

    [HttpPost, Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<RoomTypeDto>> Create(SaveRoomTypeRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}"), Authorize(Roles = Roles.Admin)]
    public Task<RoomTypeDto> Update(int id, SaveRoomTypeRequest request, CancellationToken ct) => service.UpdateAsync(id, request, ct);

    [HttpDelete("{id:int}"), Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return NoContent();
    }
}
