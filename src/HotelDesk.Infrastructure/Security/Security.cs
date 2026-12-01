using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using HotelDesk.Application.Abstractions;
using HotelDesk.Domain.Entities;

namespace HotelDesk.Infrastructure.Security;

public class JwtOptions
{
    public const string Section = "Jwt";

    public string Issuer { get; set; } = "HotelDesk";
    public string Audience { get; set; } = "HotelDesk.Client";

    /// <summary>Khóa ký HMAC-SHA256, tối thiểu 32 ký tự. Production đặt qua biến môi trường Jwt__SigningKey.</summary>
    public string SigningKey { get; set; } = string.Empty;

    public int ExpiryMinutes { get; set; } = 480;
}

public class JwtTokenService(IOptions<JwtOptions> options, TimeProvider clock) : ITokenService
{
    private readonly JwtOptions _options = options.Value;

    /// <summary>Vai trò trong token của khách đặt phòng trên trang web.</summary>
    public const string CustomerRole = "Customer";

    public AccessToken CreateToken(User user) => Create(
    [
        new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
        new Claim(JwtRegisteredClaimNames.UniqueName, user.Username),
        new Claim(ClaimTypes.Name, user.FullName),
        new Claim(ClaimTypes.Role, user.Role.ToString())
    ]);

    // Sub của khách là Id trong bảng Customers, khác bảng Users của nhân viên.
    // Vai trò Customer không nằm trong Roles.Staff nên token khách không gọi được API nhân viên.
    public AccessToken CreateToken(Customer customer) => Create(
    [
        new Claim(JwtRegisteredClaimNames.Sub, customer.Id.ToString()),
        new Claim(ClaimTypes.Name, customer.FullName),
        new Claim(ClaimTypes.Role, CustomerRole)
    ]);

    private AccessToken Create(IEnumerable<Claim> claims)
    {
        var expiresAt = clock.GetUtcNow().UtcDateTime.AddMinutes(_options.ExpiryMinutes);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
            Subject = new ClaimsIdentity(claims)
        };

        return new AccessToken(new JsonWebTokenHandler().CreateToken(descriptor), expiresAt);
    }
}

public class BcryptPasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 11;

    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);

    public bool Verify(string password, string hash) => BCrypt.Net.BCrypt.Verify(password, hash);
}
