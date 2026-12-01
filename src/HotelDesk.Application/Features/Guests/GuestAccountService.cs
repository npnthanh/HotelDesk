using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using HotelDesk.Application.Abstractions;
using HotelDesk.Application.Common;
using HotelDesk.Domain.Entities;

namespace HotelDesk.Application.Features.Guests;

public record GuestRegisterRequest(
    [Required, StringLength(100)] string FullName,
    [Required, RegularExpression(@"^0\d{9,10}$", ErrorMessage = "Số điện thoại phải bắt đầu bằng 0 và có 10–11 chữ số.")] string Phone,
    [Required, EmailAddress, StringLength(100)] string Email,
    [Required, StringLength(100, MinimumLength = 8, ErrorMessage = "Mật khẩu phải có ít nhất 8 ký tự.")] string Password);

/// <summary>Đăng nhập bằng email hoặc số điện thoại.</summary>
public record GuestLoginRequest(
    [Required, StringLength(100)] string Login,
    [Required, StringLength(100)] string Password);

public record GuestProfileDto(int Id, string FullName, string Phone, string? Email);

public record GuestAuthResponse(string AccessToken, DateTime ExpiresAt, GuestProfileDto Profile);

public interface IGuestAccountService
{
    Task<GuestAuthResponse> RegisterAsync(GuestRegisterRequest request, CancellationToken ct);
    Task<GuestAuthResponse> LoginAsync(GuestLoginRequest request, CancellationToken ct);
    Task<GuestProfileDto> GetProfileAsync(int customerId, CancellationToken ct);
}

/// <summary>
/// Tài khoản của khách đặt phòng trên trang web. Tài khoản gắn trực tiếp vào hồ sơ <see cref="Customer"/>,
/// nên đơn khách tự đặt và đơn lễ tân tạo cho cùng khách nằm chung một lịch sử.
/// </summary>
public class GuestAccountService(IApplicationDbContext db, IPasswordHasher hasher, ITokenService tokens) : IGuestAccountService
{
    public async Task<GuestAuthResponse> RegisterAsync(GuestRegisterRequest request, CancellationToken ct)
    {
        var phone = request.Phone.Trim();
        var email = request.Email.Trim().ToLowerInvariant();

        // Hồ sơ do lễ tân tạo tại quầy chưa có mật khẩu. Không cho tự nhận hồ sơ đó qua web,
        // vì chỉ cần biết số điện thoại là xem được lịch sử lưu trú của người khác.
        var existing = await db.Customers.FirstOrDefaultAsync(c => c.Phone == phone, ct);
        if (existing is not null)
            throw new ConflictException(existing.HasAccount
                ? "Số điện thoại đã được đăng ký. Vui lòng đăng nhập."
                : "Số điện thoại này đã có trong hồ sơ khách sạn. Vui lòng liên hệ lễ tân để kích hoạt tài khoản.");

        if (await db.Customers.AnyAsync(c => c.PasswordHash != null && c.Email == email, ct))
            throw new ConflictException("Email đã được đăng ký. Vui lòng đăng nhập.");

        var customer = new Customer
        {
            FullName = request.FullName.Trim(),
            Phone = phone,
            Email = email,
            PasswordHash = hasher.Hash(request.Password)
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync(ct);

        return Issue(customer);
    }

    public async Task<GuestAuthResponse> LoginAsync(GuestLoginRequest request, CancellationToken ct)
    {
        var login = request.Login.Trim().ToLowerInvariant();
        var customer = await db.Customers
            .FirstOrDefaultAsync(c => c.PasswordHash != null && (c.Phone == login || c.Email == login), ct);

        if (customer is null || !hasher.Verify(request.Password, customer.PasswordHash!))
            throw new UnauthorizedException("Email/số điện thoại hoặc mật khẩu không đúng.");

        return Issue(customer);
    }

    public async Task<GuestProfileDto> GetProfileAsync(int customerId, CancellationToken ct) =>
        await db.Customers.AsNoTracking()
            .Where(c => c.Id == customerId)
            .Select(c => new GuestProfileDto(c.Id, c.FullName, c.Phone, c.Email))
            .FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException("khách hàng", customerId);

    private GuestAuthResponse Issue(Customer customer)
    {
        var token = tokens.CreateToken(customer);
        return new GuestAuthResponse(token.Token, token.ExpiresAt,
            new GuestProfileDto(customer.Id, customer.FullName, customer.Phone, customer.Email));
    }
}
