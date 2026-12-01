using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.JsonWebTokens;
using HotelDesk.Api.Infrastructure;
using HotelDesk.Application.Features.Bookings;
using HotelDesk.Application.Features.Guests;

namespace HotelDesk.Api.Controllers;

/// <summary>Tài khoản và đơn đặt phòng của khách trên trang web.</summary>
[ApiController]
[Route("api/guest")]
[Authorize(Roles = Roles.Customer)]
public class GuestController(IGuestAccountService accounts, IBookingService bookings) : ControllerBase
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
}
