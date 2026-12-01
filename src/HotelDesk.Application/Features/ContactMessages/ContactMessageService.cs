using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using HotelDesk.Application.Abstractions;
using HotelDesk.Application.Common;
using HotelDesk.Domain.Entities;

namespace HotelDesk.Application.Features.ContactMessages;

public record CreateContactMessageRequest(
    [Required, StringLength(100)] string FullName,
    [Required, EmailAddress, StringLength(100)] string Email,
    [RegularExpression(@"^0\d{9,10}$", ErrorMessage = "Số điện thoại phải bắt đầu bằng 0 và có 10–11 chữ số.")] string? Phone,
    [Required, StringLength(2000)] string Message);

public record ContactMessageDto(int Id, string FullName, string Email, string? Phone, string Message, bool IsRead, DateTime CreatedAt);

public class ContactMessageQuery : PagedQuery
{
    public bool? IsRead { get; set; }
}

public interface IContactMessageService
{
    Task CreateAsync(CreateContactMessageRequest request, CancellationToken ct);
    Task<PagedResult<ContactMessageDto>> GetPagedAsync(ContactMessageQuery query, CancellationToken ct);
    Task<int> CountUnreadAsync(CancellationToken ct);
    Task<ContactMessageDto> SetReadAsync(int id, bool isRead, CancellationToken ct);
}

public class ContactMessageService(IApplicationDbContext db) : IContactMessageService
{
    public async Task CreateAsync(CreateContactMessageRequest request, CancellationToken ct)
    {
        db.ContactMessages.Add(new ContactMessage
        {
            FullName = request.FullName.Trim(),
            Email = request.Email.Trim(),
            Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
            Message = request.Message.Trim()
        });
        await db.SaveChangesAsync(ct);
    }

    public Task<PagedResult<ContactMessageDto>> GetPagedAsync(ContactMessageQuery query, CancellationToken ct)
    {
        var messages = db.ContactMessages.AsNoTracking();
        if (query.IsRead is not null) messages = messages.Where(m => m.IsRead == query.IsRead);
        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            var keyword = query.Keyword.Trim();
            messages = messages.Where(m =>
                m.FullName.Contains(keyword) || m.Email.Contains(keyword) ||
                (m.Phone != null && m.Phone.Contains(keyword)) || m.Message.Contains(keyword));
        }

        return messages
            .OrderByDescending(m => m.Id)
            .Select(m => new ContactMessageDto(m.Id, m.FullName, m.Email, m.Phone, m.Message, m.IsRead, m.CreatedAt))
            .ToPagedResultAsync(query, ct);
    }

    public Task<int> CountUnreadAsync(CancellationToken ct) => db.ContactMessages.CountAsync(m => !m.IsRead, ct);

    public async Task<ContactMessageDto> SetReadAsync(int id, bool isRead, CancellationToken ct)
    {
        var message = await db.ContactMessages.FindAsync([id], ct) ?? throw new NotFoundException("tin nhắn", id);
        message.IsRead = isRead;
        await db.SaveChangesAsync(ct);
        return new ContactMessageDto(message.Id, message.FullName, message.Email, message.Phone, message.Message, message.IsRead, message.CreatedAt);
    }
}
