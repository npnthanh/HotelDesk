using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HotelDesk.Application.Common;
using HotelDesk.Application.Features.ContactMessages;

namespace HotelDesk.Api.Controllers;

public record SetReadRequest(bool IsRead);

[ApiController]
[Route("api/contact-messages")]
[Authorize(Roles = Roles.Staff)]
public class ContactMessagesController(IContactMessageService service) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<ContactMessageDto>> GetPaged([FromQuery] ContactMessageQuery query, CancellationToken ct) => service.GetPagedAsync(query, ct);

    [HttpGet("unread-count")]
    public Task<int> CountUnread(CancellationToken ct) => service.CountUnreadAsync(ct);

    [HttpPut("{id:int}/read")]
    public Task<ContactMessageDto> SetRead(int id, SetReadRequest request, CancellationToken ct) => service.SetReadAsync(id, request.IsRead, ct);
}
