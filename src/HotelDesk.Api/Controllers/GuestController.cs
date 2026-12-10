using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.JsonWebTokens;
using HotelDesk.Api.Infrastructure;
using HotelDesk.Application.Features.Bookings;
using HotelDesk.Application.Features.Customers;
using HotelDesk.Application.Features.Guests;
using HotelDesk.Domain.Enums;

namespace HotelDesk.Api.Controllers;

/// <summary>Tài khoản và đơn đặt phòng của khách trên trang web.</summary>
[ApiController]
[Route("api/guest")]
[Authorize(Roles = Roles.Customer)]
public class GuestController(IGuestAccountService accounts, IBookingService bookings, IIdentityImageService identityImages) : ControllerBase
{
    /// <summary>Id khách hàng lấy từ token, không nhận từ request để khách không xem được đơn của người khác.</summary>
    private int CustomerId => int.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);

    [HttpPost("register"), AllowAnonymous, EnableRateLimiting(RateLimits.PublicWrite)]
    public Task<GuestAuthResponse> Register(GuestRegisterRequest request, CancellationToken ct) => accounts.RegisterAsync(request, ct);

    [HttpPost("login"), AllowAnonymous, EnableRateLimiting(RateLimits.PublicWrite)]
    public Task<GuestAuthResponse> Login(GuestLoginRequest request, CancellationToken ct) => accounts.LoginAsync(request, ct);

    [HttpGet("me")]
    public Task<GuestProfileDto> Me(CancellationToken ct) => accounts.GetProfileAsync(CustomerId, ct);

    [HttpGet("bookings")]
    public Task<IReadOnlyList<GuestBookingDto>> GetBookings(CancellationToken ct) => bookings.GetByCustomerAsync(CustomerId, ct);

    [HttpPost("bookings")]
    public async Task<ActionResult<GuestBookingDto>> CreateBooking(OnlineBookingRequest request, CancellationToken ct)
    {
        var created = await bookings.CreateOnlineAsync(CustomerId, request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPost("bookings/{id:int}/cancel")]
    public Task<GuestBookingDto> CancelBooking(int id, CancellationToken ct) => bookings.CancelByCustomerAsync(CustomerId, id, ct);

    // ---------- Ảnh CCCD của chính khách (không bắt buộc) ----------

    [HttpGet("identity-images")]
    public Task<IdentityImageStatus> GetIdentityImages(CancellationToken ct) => identityImages.GetStatusAsync(CustomerId, ct);

    [HttpGet("identity-images/{side}")]
    public async Task<IActionResult> GetIdentityImage(IdentityImageSide side, CancellationToken ct) =>
        this.ToPrivateResult(await identityImages.GetAsync(CustomerId, side, ct));

    [HttpPut("identity-images/{side}"), RequestSizeLimit(ImageUpload.RequestLimit)]
    public async Task<IdentityImageStatus> UploadIdentityImage(IdentityImageSide side, IFormFile? file, CancellationToken ct) =>
        await identityImages.SaveAsync(CustomerId, side, await ImageUpload.ReadAsync(file, ct), ct);

    [HttpDelete("identity-images/{side}")]
    public Task<IdentityImageStatus> DeleteIdentityImage(IdentityImageSide side, CancellationToken ct) => identityImages.DeleteAsync(CustomerId, side, ct);
}
