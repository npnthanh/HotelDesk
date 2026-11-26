using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HotelDesk.Application.Common;
using HotelDesk.Application.Features.Rooms;

namespace HotelDesk.Api.Controllers;

[ApiController]
[Route("api/rooms")]
[Authorize(Roles = Roles.Staff)]
public class RoomsController(IRoomService service) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<RoomDto>> GetPaged([FromQuery] RoomQuery query, CancellationToken ct) => service.GetPagedAsync(query, ct);

    /// <summary>Phòng còn trống cho khoảng [checkIn, checkOut), không tính phòng bảo trì.</summary>
    [HttpGet("available")]
    public Task<IReadOnlyList<RoomDto>> GetAvailable([FromQuery] AvailableRoomQuery query, CancellationToken ct) => service.GetAvailableAsync(query, ct);

    [HttpGet("{id:int}")]
    public Task<RoomDto> Get(int id, CancellationToken ct) => service.GetByIdAsync(id, ct);

    [HttpPost, Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<RoomDto>> Create(SaveRoomRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}"), Authorize(Roles = Roles.Admin)]
    public Task<RoomDto> Update(int id, SaveRoomRequest request, CancellationToken ct) => service.UpdateAsync(id, request, ct);

    /// <summary>Đổi trạng thái thủ công: dọn xong, bắt đầu/kết thúc bảo trì.</summary>
    [HttpPost("{id:int}/status")]
    public Task<RoomDto> ChangeStatus(int id, ChangeRoomStatusRequest request, CancellationToken ct) => service.ChangeStatusAsync(id, request.Action, ct);

    [HttpDelete("{id:int}"), Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return NoContent();
    }
}
