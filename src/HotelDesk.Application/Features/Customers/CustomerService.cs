using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using HotelDesk.Application.Abstractions;
using HotelDesk.Application.Common;
using HotelDesk.Domain.Entities;
using HotelDesk.Domain.Enums;

namespace HotelDesk.Application.Features.Customers;

public record CustomerDto(int Id, string FullName, string Phone, string? Email, string? IdentityNumber, int BookingCount, bool HasIdFront, bool HasIdBack);

public record SaveCustomerRequest(
    [Required, StringLength(100)] string FullName,
    [Required, RegularExpression(@"^0\d{9,10}$", ErrorMessage = "Số điện thoại phải bắt đầu bằng 0 và có 10–11 chữ số.")] string Phone,
    [EmailAddress, StringLength(100)] string? Email,
    [StringLength(20)] string? IdentityNumber);

public interface ICustomerService
{
    Task<PagedResult<CustomerDto>> GetPagedAsync(PagedQuery query, CancellationToken ct);
    Task<CustomerDto> GetByIdAsync(int id, CancellationToken ct);
    Task<CustomerDto> CreateAsync(SaveCustomerRequest request, CancellationToken ct);
    Task<CustomerDto> UpdateAsync(int id, SaveCustomerRequest request, CancellationToken ct);
}

public class CustomerService(IApplicationDbContext db) : ICustomerService
{
    public Task<PagedResult<CustomerDto>> GetPagedAsync(PagedQuery query, CancellationToken ct)
    {
        var customers = db.Customers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            var keyword = query.Keyword.Trim();
            customers = customers.Where(c =>
                c.FullName.Contains(keyword) || c.Phone.Contains(keyword) ||
                (c.IdentityNumber != null && c.IdentityNumber.Contains(keyword)));
        }

        return customers
            .OrderByDescending(c => c.Id)
            .Select(c => new CustomerDto(c.Id, c.FullName, c.Phone, c.Email, c.IdentityNumber, c.Bookings.Count,
                c.IdentityImages.Any(i => i.Side == IdentityImageSide.Front), c.IdentityImages.Any(i => i.Side == IdentityImageSide.Back)))
            .ToPagedResultAsync(query, ct);
    }

    public async Task<CustomerDto> GetByIdAsync(int id, CancellationToken ct) =>
        await db.Customers.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CustomerDto(c.Id, c.FullName, c.Phone, c.Email, c.IdentityNumber, c.Bookings.Count,
                c.IdentityImages.Any(i => i.Side == IdentityImageSide.Front), c.IdentityImages.Any(i => i.Side == IdentityImageSide.Back)))
            .FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException("khách hàng", id);

    public async Task<CustomerDto> CreateAsync(SaveCustomerRequest request, CancellationToken ct)
    {
        await EnsurePhoneIsUniqueAsync(request.Phone, null, ct);
        var customer = new Customer();
        Apply(customer, request);
        db.Customers.Add(customer);
        await db.SaveChangesAsync(ct);
        return await GetByIdAsync(customer.Id, ct);
    }

    public async Task<CustomerDto> UpdateAsync(int id, SaveCustomerRequest request, CancellationToken ct)
    {
        var customer = await db.Customers.FindAsync([id], ct) ?? throw new NotFoundException("khách hàng", id);
        await EnsurePhoneIsUniqueAsync(request.Phone, id, ct);
        Apply(customer, request);
        await db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    private async Task EnsurePhoneIsUniqueAsync(string phone, int? exceptId, CancellationToken ct)
    {
        var trimmed = phone.Trim();
        if (await db.Customers.AnyAsync(c => c.Phone == trimmed && c.Id != exceptId, ct))
            throw new ConflictException($"Số điện thoại {trimmed} đã thuộc về khách hàng khác.");
    }

    private static void Apply(Customer customer, SaveCustomerRequest request)
    {
        customer.FullName = request.FullName.Trim();
        customer.Phone = request.Phone.Trim();
        customer.Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();
        customer.IdentityNumber = string.IsNullOrWhiteSpace(request.IdentityNumber) ? null : request.IdentityNumber.Trim();
    }
}
