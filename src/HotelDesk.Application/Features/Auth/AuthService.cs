using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using HotelDesk.Application.Abstractions;
using HotelDesk.Application.Common;
using HotelDesk.Domain.Enums;

namespace HotelDesk.Application.Features.Auth;

public record LoginRequest(
    [Required, StringLength(50)] string Username,
    [Required, StringLength(100)] string Password);

public record LoginResponse(string AccessToken, DateTime ExpiresAt, int UserId, string FullName, UserRole Role);

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct);
}

public class AuthService(IApplicationDbContext db, IPasswordHasher hasher, ITokenService tokens) : IAuthService
{
    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var username = request.Username.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Username == username, ct);

        // Cùng một thông báo cho "sai tài khoản" và "sai mật khẩu" để không lộ tài khoản nào tồn tại.
        if (user is null || !hasher.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedException("Tên đăng nhập hoặc mật khẩu không đúng.");
        if (!user.IsActive)
            throw new UnauthorizedException("Tài khoản đã bị khóa.");

        var token = tokens.CreateToken(user);
        return new LoginResponse(token.Token, token.ExpiresAt, user.Id, user.FullName, user.Role);
    }
}
