using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using HotelDesk.Api.Infrastructure;
using HotelDesk.Application.Features.Bookings;
using HotelDesk.Application.Features.ContactMessages;
using HotelDesk.Application.Features.RoomTypes;
using HotelDesk.Application.Features.ServiceItems;

namespace HotelDesk.Api.Controllers;

/// <summary>Dữ liệu cho trang web của khách, không cần đăng nhập.</summary>
[ApiController]
[Route("api/public")]
[AllowAnonymous]
public class PublicController(
    IRoomTypeService roomTypes,
    IServiceItemService serviceItems,
    IBookingService bookings,
    IContactMessageService contactMessages,
    IRoomTypeImageService roomTypeImages) : ControllerBase
{
    [HttpGet("room-types")]
    public Task<IReadOnlyList<RoomTypeDto>> GetRoomTypes(CancellationToken ct) => roomTypes.GetAllAsync(ct);

    /// <summary>Ảnh hạng phòng cho trang khách (Id lấy từ ImageIds của room-types / availability).</summary>
    [HttpGet("room-type-images/{imageId:int}")]
    public async Task<IActionResult> GetRoomTypeImage(int imageId, CancellationToken ct) =>
        this.ToPublicResult(await roomTypeImages.GetAsync(imageId, ct));

    [HttpGet("services")]
    public Task<IReadOnlyList<ServiceItemDto>> GetServices(CancellationToken ct) => serviceItems.GetAllAsync(includeInactive: false, ct);

    /// <summary>Số phòng còn trống theo từng loại phòng trong khoảng ngày khách chọn.</summary>
    [HttpGet("availability")]
    public Task<IReadOnlyList<RoomTypeAvailabilityDto>> GetAvailability([FromQuery] AvailabilityQuery query, CancellationToken ct) =>
        bookings.GetAvailabilityAsync(query, ct);

    /// <summary>Gửi tin nhắn từ form liên hệ; lễ tân xem ở trang quản trị.</summary>
    [HttpPost("contact")]
    [EnableRateLimiting(RateLimits.PublicWrite)]
    public async Task<IActionResult> Contact(CreateContactMessageRequest request, CancellationToken ct)
    {
        await contactMessages.CreateAsync(request, ct);
        return NoContent();
    }
}
