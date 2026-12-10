using Microsoft.EntityFrameworkCore;
using HotelDesk.Application.Common;
using HotelDesk.Application.Features.Bookings;
using HotelDesk.Application.Features.RoomTypes;
using HotelDesk.Domain.Common;
using HotelDesk.Domain.Entities;

namespace HotelDesk.Tests;

public class RoomTypeImageTests : IDisposable
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];

    private readonly TestDatabase _t = new();
    private readonly RoomTypeImageService _images;
    private readonly CancellationToken _ct = CancellationToken.None;

    public RoomTypeImageTests() => _images = new RoomTypeImageService(_t.Db);

    public void Dispose() => _t.Dispose();

    private async Task<IReadOnlyList<int>> AddAsync(int count)
    {
        IReadOnlyList<int> ids = [];
        for (var i = 0; i < count; i++) ids = await _images.AddAsync(_t.Standard.Id, Jpeg, _ct);
        return ids;
    }

    [Fact]
    public async Task Add_AppendsInOrder_AndRejectsMoreThanTheLimit()
    {
        var ids = await AddAsync(RoomTypeImageService.MaxImages);

        Assert.Equal(RoomTypeImageService.MaxImages, ids.Count);
        Assert.Equal(ids.OrderBy(x => x), ids);
        await Assert.ThrowsAsync<DomainException>(() => _images.AddAsync(_t.Standard.Id, Jpeg, _ct));
    }

    [Fact]
    public async Task Add_NotAnImage_IsRejected()
    {
        await Assert.ThrowsAsync<DomainException>(() => _images.AddAsync(_t.Standard.Id, "GIF89a"u8.ToArray(), _ct));
    }

    [Fact]
    public async Task Reorder_FirstImageBecomesTheCover()
    {
        var ids = await AddAsync(3);

        var reordered = await _images.ReorderAsync(_t.Standard.Id, [ids[2], ids[0], ids[1]], _ct);

        Assert.Equal([ids[2], ids[0], ids[1]], reordered);
        var dto = await new RoomTypeService(_t.NewContext()).GetByIdAsync(_t.Standard.Id, _ct);
        Assert.Equal(ids[2], dto.ImageIds[0]);
    }

    [Fact]
    public async Task Reorder_WithAMissingOrForeignImage_ThrowsConflict()
    {
        var ids = await AddAsync(2);

        await Assert.ThrowsAsync<ConflictException>(() => _images.ReorderAsync(_t.Standard.Id, [ids[0]], _ct));
        await Assert.ThrowsAsync<ConflictException>(() => _images.ReorderAsync(_t.Standard.Id, [ids[0], 9999], _ct));
    }

    [Fact]
    public async Task Delete_ImageOfAnotherRoomType_ThrowsNotFound()
    {
        var other = new RoomType { Name = "Suite", PricePerNight = 2_000_000, Capacity = 2 };
        _t.Db.RoomTypes.Add(other);
        await _t.Db.SaveChangesAsync();
        var ids = await AddAsync(1);

        await Assert.ThrowsAsync<NotFoundException>(() => _images.DeleteAsync(other.Id, ids[0], _ct));

        Assert.Empty(await _images.DeleteAsync(_t.Standard.Id, ids[0], _ct));
    }

    [Fact]
    public async Task GuestPages_GetTheImagesInDisplayOrder()
    {
        var ids = await AddAsync(2);
        await _images.ReorderAsync(_t.Standard.Id, [ids[1], ids[0]], _ct);
        var bookings = new BookingService(_t.Db, _t.Clock);

        var availability = await bookings.GetAvailabilityAsync(
            new AvailabilityQuery { CheckIn = _t.Today.AddDays(1), CheckOut = _t.Today.AddDays(2), Guests = 1 }, _ct);
        var booked = await bookings.CreateOnlineAsync(_t.Customer.Id,
            new OnlineBookingRequest(_t.Standard.Id, _t.Today.AddDays(1), _t.Today.AddDays(2), 1, null), _ct);

        Assert.Equal([ids[1], ids[0]], Assert.Single(availability).ImageIds);
        Assert.Equal(ids[1], booked.CoverImageId);
    }

    [Fact]
    public async Task DeletingARoomType_RemovesItsImages()
    {
        var type = new RoomType { Name = "Penthouse", PricePerNight = 5_000_000, Capacity = 2 };
        _t.Db.RoomTypes.Add(type);
        await _t.Db.SaveChangesAsync();
        await _images.AddAsync(type.Id, Jpeg, _ct);

        await new RoomTypeService(_t.Db).DeleteAsync(type.Id, _ct);

        Assert.Equal(0, await _t.NewContext().RoomTypeImages.CountAsync());
    }
}
