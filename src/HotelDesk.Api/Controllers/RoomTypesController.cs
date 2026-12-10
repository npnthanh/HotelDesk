using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HotelDesk.Api.Infrastructure;
using HotelDesk.Application.Features.RoomTypes;

namespace HotelDesk.Api.Controllers;

[ApiController]
[Route("api/room-types")]
[Authorize(Roles = Roles.Staff)]
public class RoomTypesController(IRoomTypeService service, IRoomTypeImageService images) : ControllerBase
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

    // ---------- Ảnh giới thiệu hạng phòng (khách xem qua /api/public/room-type-images/{id}) ----------

    [HttpPost("{id:int}/images"), Authorize(Roles = Roles.Admin), RequestSizeLimit(ImageUpload.RequestLimit)]
    public async Task<IReadOnlyList<int>> AddImage(int id, IFormFile? file, CancellationToken ct) =>
        await images.AddAsync(id, await ImageUpload.ReadAsync(file, ct), ct);

    [HttpDelete("{id:int}/images/{imageId:int}"), Authorize(Roles = Roles.Admin)]
    public Task<IReadOnlyList<int>> DeleteImage(int id, int imageId, CancellationToken ct) => images.DeleteAsync(id, imageId, ct);

    /// <summary>Đặt lại thứ tự ảnh; ảnh đầu danh sách là ảnh bìa.</summary>
    [HttpPut("{id:int}/images/order"), Authorize(Roles = Roles.Admin)]
    public Task<IReadOnlyList<int>> ReorderImages(int id, ReorderRoomTypeImagesRequest request, CancellationToken ct) =>
        images.ReorderAsync(id, request.ImageIds, ct);
}
