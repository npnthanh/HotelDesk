using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HotelDesk.Application.Common;
using HotelDesk.Application.Features.Customers;

namespace HotelDesk.Api.Controllers;

[ApiController]
[Route("api/customers")]
[Authorize(Roles = Roles.Staff)]
public class CustomersController(ICustomerService service) : ControllerBase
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
}
