using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using HotelDesk.Application.Abstractions;
using HotelDesk.Application.Common;
using HotelDesk.Domain.Entities;
using HotelDesk.Domain.Enums;

namespace HotelDesk.Application.Features.Users;

public record UserDto(int Id, string Username, string FullName, UserRole Role, bool IsActive);

public record CreateUserRequest(
    [Required, RegularExpression(@"^[a-zA-Z0-9._-]{3,50}$", ErrorMessage = "Tên đăng nhập 3–50 ký tự: chữ, số, dấu chấm, gạch dưới, gạch ngang.")] string Username,
    [Required, StringLength(100)] string FullName,
    [Required, StringLength(100, MinimumLength = 8)] string Password,
    UserRole Role);

public record SetUserActiveRequest(bool IsActive);

public record ResetPasswordRequest(
    [Required, StringLength(100, MinimumLength = 8, ErrorMessage = "Mật khẩu phải có ít nhất 8 ký tự.")] string Password);

public interface IUserService
{
    Task<IReadOnlyList<UserDto>> GetAllAsync(CancellationToken ct);
    Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken ct);
    Task<UserDto> SetActiveAsync(int id, bool isActive, int currentUserId, CancellationToken ct);
    Task ResetPasswordAsync(int id, string password, CancellationToken ct);
}

public class UserService(IApplicationDbContext db, IPasswordHasher hasher) : IUserService
{
    public async Task<IReadOnlyList<UserDto>> GetAllAsync(CancellationToken ct) =>
        await db.Users.AsNoTracking()
            .OrderBy(u => u.Role).ThenBy(u => u.Username)
            .Select(u => new UserDto(u.Id, u.Username, u.FullName, u.Role, u.IsActive))
            .ToListAsync(ct);

    public async Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken ct)
    {
        var username = request.Username.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Username == username, ct))
            throw new ConflictException($"Tên đăng nhập {username} đã tồn tại.");

        var user = new User
        {
            Username = username,
            FullName = request.FullName.Trim(),
            PasswordHash = hasher.Hash(request.Password),
            Role = request.Role
        };
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        return new UserDto(user.Id, user.Username, user.FullName, user.Role, user.IsActive);
    }

    public async Task<UserDto> SetActiveAsync(int id, bool isActive, int currentUserId, CancellationToken ct)
    {
        if (id == currentUserId && !isActive)
            throw new ConflictException("Không thể tự khóa tài khoản đang đăng nhập.");

        var user = await db.Users.FindAsync([id], ct) ?? throw new NotFoundException("tài khoản", id);
        user.IsActive = isActive;
        await db.SaveChangesAsync(ct);
        return new UserDto(user.Id, user.Username, user.FullName, user.Role, user.IsActive);
    }

    /// <summary>Quản trị viên đặt mật khẩu mới cho nhân viên quên mật khẩu (kể cả cho chính mình).</summary>
    public async Task ResetPasswordAsync(int id, string password, CancellationToken ct)
    {
        var user = await db.Users.FindAsync([id], ct) ?? throw new NotFoundException("tài khoản", id);
        user.PasswordHash = hasher.Hash(password);
        await db.SaveChangesAsync(ct);
    }
}
