using Microsoft.EntityFrameworkCore;
using HotelDesk.Application.Common;
using HotelDesk.Application.Features.Bookings;
using HotelDesk.Application.Features.Customers;
using HotelDesk.Domain.Common;
using HotelDesk.Domain.Enums;

namespace HotelDesk.Tests;

public class IdentityImageTests : IDisposable
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 9];
    private static readonly TimeSpan Retention = TimeSpan.FromDays(30);

    private readonly TestDatabase _t = new();
    private readonly IdentityImageService _images;
    private readonly BookingService _bookings;
    private readonly CancellationToken _ct = CancellationToken.None;

    public IdentityImageTests()
    {
        _images = new IdentityImageService(_t.Db, _t.Clock);
        _bookings = new BookingService(_t.Db, _t.Clock);
    }

    public void Dispose() => _t.Dispose();

    private Task<int> CountAsync() => _t.NewContext().CustomerIdentityImages.CountAsync();

    /// <summary>Đơn ở 2 đêm bắt đầu hôm nay, đã nhận và trả phòng; đồng hồ dừng ở lúc trả phòng.</summary>
    private async Task StayAndCheckOutAsync()
    {
        var booking = await _bookings.CreateAsync(new CreateBookingRequest(_t.Customer.Id, _t.Room101.Id, _t.Today, _t.Today.AddDays(2), 1, 0, null), _ct);
        await _bookings.CheckInAsync(booking.Booking.Id, _ct);
        _t.Clock.Now = _t.Clock.Now.AddDays(2);
        await _bookings.CheckOutAsync(booking.Booking.Id, new CheckOutRequest(0), _ct);
    }

    // ---------- Tải ảnh ----------

    [Fact]
    public async Task Save_DetectsTypeFromContent_AndReplacesTheSameSide()
    {
        await _images.SaveAsync(_t.Customer.Id, IdentityImageSide.Front, Jpeg, _ct);
        var status = await _images.SaveAsync(_t.Customer.Id, IdentityImageSide.Front, Png, _ct);

        Assert.NotNull(status.FrontUploadedAt);
        Assert.Null(status.BackUploadedAt);
        Assert.Equal(1, await CountAsync());
        Assert.Equal("image/png", (await _images.GetAsync(_t.Customer.Id, IdentityImageSide.Front, _ct)).ContentType);
    }

    [Fact]
    public async Task Save_NotAnImage_IsRejected()
    {
        var pdf = "%PDF-1.7"u8.ToArray();

        await Assert.ThrowsAsync<DomainException>(() => _images.SaveAsync(_t.Customer.Id, IdentityImageSide.Front, pdf, _ct));
        Assert.Equal(0, await CountAsync());
    }

    [Fact]
    public async Task Save_TooLarge_IsRejected()
    {
        var big = new byte[IdentityImageService.MaxBytes + 1];
        Jpeg.CopyTo(big, 0);

        await Assert.ThrowsAsync<DomainException>(() => _images.SaveAsync(_t.Customer.Id, IdentityImageSide.Back, big, _ct));
    }

    [Fact]
    public async Task Save_UnknownCustomer_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _images.SaveAsync(9999, IdentityImageSide.Front, Jpeg, _ct));
    }

    [Fact]
    public async Task Customer_ListShowsWhichSidesExist()
    {
        await _images.SaveAsync(_t.Customer.Id, IdentityImageSide.Back, Jpeg, _ct);

        var dto = await new CustomerService(_t.Db).GetByIdAsync(_t.Customer.Id, _ct);

        Assert.False(dto.HasIdFront);
        Assert.True(dto.HasIdBack);
    }

    // ---------- Tự xóa ----------

    [Fact]
    public async Task Purge_KeepsImagesUntil30DaysAfterCheckOut()
    {
        await _images.SaveAsync(_t.Customer.Id, IdentityImageSide.Front, Jpeg, _ct);
        await StayAndCheckOutAsync();

        _t.Clock.Now = _t.Clock.Now.AddDays(29);
        Assert.Equal(0, await _images.PurgeExpiredAsync(Retention, _ct));

        _t.Clock.Now = _t.Clock.Now.AddDays(2);
        Assert.Equal(1, await _images.PurgeExpiredAsync(Retention, _ct));
        Assert.Equal(0, await CountAsync());
    }

    [Fact]
    public async Task Purge_NeverDeletesWhileTheGuestHasAnActiveBooking()
    {
        await _images.SaveAsync(_t.Customer.Id, IdentityImageSide.Front, Jpeg, _ct);
        await _bookings.CreateAsync(new CreateBookingRequest(_t.Customer.Id, _t.Room101.Id, _t.Today.AddDays(60), _t.Today.AddDays(62), 1, 0, null), _ct);

        _t.Clock.Now = _t.Clock.Now.AddDays(45);

        Assert.Equal(0, await _images.PurgeExpiredAsync(Retention, _ct));
    }

    [Fact]
    public async Task Purge_ImageNeverUsedForAStay_IsDeleted30DaysAfterUpload()
    {
        await _images.SaveAsync(_t.Customer.Id, IdentityImageSide.Front, Jpeg, _ct);

        _t.Clock.Now = _t.Clock.Now.AddDays(31);

        Assert.Equal(1, await _images.PurgeExpiredAsync(Retention, _ct));
    }

    [Fact]
    public async Task Purge_ImageUploadedAgainAfterAnOldStay_IsKept30DaysFromTheNewUpload()
    {
        await StayAndCheckOutAsync();
        _t.Clock.Now = _t.Clock.Now.AddDays(60);
        await _images.SaveAsync(_t.Customer.Id, IdentityImageSide.Front, Jpeg, _ct);

        _t.Clock.Now = _t.Clock.Now.AddDays(10);

        Assert.Equal(0, await _images.PurgeExpiredAsync(Retention, _ct));
    }
}
