using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HotelDesk.Application.Common;
using HotelDesk.Api.Infrastructure;
using HotelDesk.Application.Features.Customers;
using HotelDesk.Domain.Enums;

namespace HotelDesk.Api.Controllers;

[ApiController]
[Route("api/customers")]
[Authorize(Roles = Roles.Staff)]
public class CustomersController(ICustomerService service, IIdentityImageService identityImages) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<CustomerDto>> GetPaged([FromQuery] PagedQuery query, CancellationToken ct) => service.GetPagedAsync(query, ct);

    [HttpGet("{id:int}")]
    public Task<CustomerDto> Get(int id, CancellationToken ct) => service.GetByIdAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<CustomerDto>> Create(SaveCustomerRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public Task<CustomerDto> Update(int id, SaveCustomerRequest request, CancellationToken ct) => service.UpdateAsync(id, request, ct);

    // ---------- Ảnh CCCD/hộ chiếu (side: Front | Back) ----------

    [HttpGet("{id:int}/identity-images")]
    public Task<IdentityImageStatus> GetIdentityImages(int id, CancellationToken ct) => identityImages.GetStatusAsync(id, ct);

    [HttpGet("{id:int}/identity-images/{side}")]
    public async Task<IActionResult> GetIdentityImage(int id, IdentityImageSide side, CancellationToken ct) =>
        this.ToPrivateResult(await identityImages.GetAsync(id, side, ct));

    [HttpPut("{id:int}/identity-images/{side}"), RequestSizeLimit(ImageUpload.RequestLimit)]
    public async Task<IdentityImageStatus> UploadIdentityImage(int id, IdentityImageSide side, IFormFile? file, CancellationToken ct) =>
        await identityImages.SaveAsync(id, side, await ImageUpload.ReadAsync(file, ct), ct);

    [HttpDelete("{id:int}/identity-images/{side}")]
    public Task<IdentityImageStatus> DeleteIdentityImage(int id, IdentityImageSide side, CancellationToken ct) => identityImages.DeleteAsync(id, side, ct);
}
