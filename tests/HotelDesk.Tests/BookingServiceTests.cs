using Microsoft.EntityFrameworkCore;
using HotelDesk.Application.Common;
using HotelDesk.Application.Features.Bookings;
using HotelDesk.Domain.Common;
using HotelDesk.Domain.Enums;

namespace HotelDesk.Tests;

public class BookingServiceTests : IDisposable
{
    private readonly TestDatabase _t = new();
    private readonly BookingService _service;
    private readonly CancellationToken _ct = CancellationToken.None;

    public BookingServiceTests() => _service = new BookingService(_t.Db, _t.Clock);

    public void Dispose() => _t.Dispose();

    private CreateBookingRequest Request(int fromToday, int nights, int? roomId = null, int guests = 2, decimal deposit = 0) =>
        new(_t.Customer.Id, roomId ?? _t.Room101.Id, _t.Today.AddDays(fromToday), _t.Today.AddDays(fromToday + nights), guests, deposit, null);

    // ---------- Đặt phòng ----------

    [Fact]
    public async Task Create_WhenStayOverlapsExistingBooking_ThrowsConflict()
    {
        await _service.CreateAsync(Request(fromToday: 2, nights: 3), _ct);   // ngày 3 → 6

        var ex = await Assert.ThrowsAsync<ConflictException>(() => _service.CreateAsync(Request(fromToday: 4, nights: 3), _ct)); // ngày 5 → 8

        Assert.Contains("101", ex.Message);
    }

    [Fact]
    public async Task Create_WhenNewStayStartsOnPreviousCheckOutDay_Succeeds()
    {
        await _service.CreateAsync(Request(fromToday: 0, nights: 2), _ct);

        var second = await _service.CreateAsync(Request(fromToday: 2, nights: 1), _ct);

        Assert.Equal(BookingStatus.Reserved, second.Booking.Status);
    }

    [Fact]
    public async Task Create_SameDatesOnDifferentRoom_Succeeds()
    {
        await _service.CreateAsync(Request(0, 2), _ct);

        var other = await _service.CreateAsync(Request(0, 2, roomId: _t.Room102.Id), _ct);

        Assert.Equal("102", other.Booking.RoomNumber);
    }

    [Fact]
    public async Task Create_CancelledBookingDoesNotBlockTheRoom()
    {
        var first = await _service.CreateAsync(Request(1, 2), _ct);
        await _service.CancelAsync(first.Booking.Id, _ct);

        var second = await _service.CreateAsync(Request(1, 2), _ct);

        Assert.NotEqual(first.Booking.Id, second.Booking.Id);
    }

    [Theory]
    [InlineData(0, 0)]   // trả phòng cùng ngày nhận
    [InlineData(-1, 2)]  // nhận phòng trong quá khứ
    public async Task Create_WithInvalidDates_ThrowsDomainException(int fromToday, int nights)
    {
        await Assert.ThrowsAsync<DomainException>(() => _service.CreateAsync(Request(fromToday, nights), _ct));
    }

    [Fact]
    public async Task Create_WhenGuestsExceedCapacity_ThrowsConflict()
    {
        await Assert.ThrowsAsync<ConflictException>(() => _service.CreateAsync(Request(0, 1, guests: 3), _ct));
    }

    [Fact]
    public async Task Create_WhenRoomUnderMaintenance_ThrowsConflict()
    {
        _t.Room101.StartMaintenance();
        await _t.Db.SaveChangesAsync(_ct);

        await Assert.ThrowsAsync<ConflictException>(() => _service.CreateAsync(Request(0, 1), _ct));
    }

    // ---------- Nhận phòng ----------

    [Fact]
    public async Task CheckIn_OnArrivalDay_MarksRoomOccupied()
    {
        var booking = await _service.CreateAsync(Request(0, 2), _ct);

        var result = await _service.CheckInAsync(booking.Booking.Id, _ct);

        Assert.Equal(BookingStatus.CheckedIn, result.Booking.Status);
        Assert.Equal(_t.Clock.Now, result.ActualCheckInAt);
        await using var verify = _t.NewContext();
        Assert.Equal(RoomStatus.Occupied, (await verify.Rooms.SingleAsync(r => r.Id == _t.Room101.Id, _ct)).Status);
    }

    [Fact]
    public async Task CheckIn_BeforeArrivalDay_ThrowsDomainException()
    {
        var booking = await _service.CreateAsync(Request(fromToday: 3, nights: 1), _ct);

        await Assert.ThrowsAsync<DomainException>(() => _service.CheckInAsync(booking.Booking.Id, _ct));
    }

    // ---------- Dịch vụ & trả phòng ----------

    [Fact]
    public async Task CheckOut_BuildsInvoiceFromNightsServicesDiscountAndDeposit()
    {
        var booking = await _service.CreateAsync(Request(0, 2, deposit: 300_000), _ct);
        var id = booking.Booking.Id;
        await _service.CheckInAsync(id, _ct);
        await _service.AddServiceAsync(id, new AddServiceRequest(_t.Breakfast.Id, 2), _ct); // 200.000
        await _service.AddServiceAsync(id, new AddServiceRequest(_t.Water.Id, 4), _ct);     //  60.000

        _t.Clock.Now = _t.Clock.Now.AddDays(2).AddHours(2); // trả phòng sau 2 đêm
        var result = await _service.CheckOutAsync(id, new CheckOutRequest(Discount: 60_000, PaymentMethod.BankTransfer), _ct);

        var invoice = Assert.IsType<InvoiceDto>(result.Invoice);
        Assert.Equal(2, invoice.Nights);
        Assert.Equal(1_000_000m, invoice.RoomCharge);
        Assert.Equal(260_000m, invoice.ServiceCharge);
        Assert.Equal(1_200_000m, invoice.Total);      // 1.260.000 - 60.000
        Assert.Equal(900_000m, invoice.AmountDue);    // trừ 300.000 tiền cọc
        Assert.Equal(BookingStatus.CheckedOut, result.Booking.Status);

        await using var verify = _t.NewContext();
        Assert.Equal(RoomStatus.Cleaning, (await verify.Rooms.SingleAsync(r => r.Id == _t.Room101.Id, _ct)).Status);
    }

    [Fact]
    public async Task CheckOut_OnArrivalDay_ChargesOneNight()
    {
        var booking = await _service.CreateAsync(Request(0, 1), _ct);
        await _service.CheckInAsync(booking.Booking.Id, _ct);

        _t.Clock.Now = _t.Clock.Now.AddHours(5);
        var result = await _service.CheckOutAsync(booking.Booking.Id, new CheckOutRequest(0), _ct);

        Assert.Equal(1, result.Invoice!.Nights);
        Assert.Equal(500_000m, result.Invoice.Total);
    }

    [Fact]
    public async Task CheckOut_WhenDiscountExceedsTotal_ThrowsDomainException()
    {
        var booking = await _service.CreateAsync(Request(0, 1), _ct);
        await _service.CheckInAsync(booking.Booking.Id, _ct);

        await Assert.ThrowsAsync<DomainException>(() =>
            _service.CheckOutAsync(booking.Booking.Id, new CheckOutRequest(Discount: 600_000), _ct));
    }

    [Fact]
    public async Task AddService_KeepsUnitPriceAtTimeOfUse()
    {
        var booking = await _service.CreateAsync(Request(0, 1), _ct);
        await _service.CheckInAsync(booking.Booking.Id, _ct);
        await _service.AddServiceAsync(booking.Booking.Id, new AddServiceRequest(_t.Breakfast.Id, 1), _ct);

        _t.Breakfast.Price = 150_000; // tăng giá sau khi khách đã dùng
        await _t.Db.SaveChangesAsync(_ct);
        var result = await _service.CheckOutAsync(booking.Booking.Id, new CheckOutRequest(0), _ct);

        Assert.Equal(100_000m, result.Invoice!.ServiceCharge);
    }

    [Fact]
    public async Task AddService_BeforeCheckIn_ThrowsDomainException()
    {
        var booking = await _service.CreateAsync(Request(0, 1), _ct);

        await Assert.ThrowsAsync<DomainException>(() =>
            _service.AddServiceAsync(booking.Booking.Id, new AddServiceRequest(_t.Water.Id, 1), _ct));
    }

    // ---------- Hủy ----------

    [Fact]
    public async Task Cancel_AfterCheckIn_ThrowsDomainException()
    {
        var booking = await _service.CreateAsync(Request(0, 1), _ct);
        await _service.CheckInAsync(booking.Booking.Id, _ct);

        await Assert.ThrowsAsync<DomainException>(() => _service.CancelAsync(booking.Booking.Id, _ct));
    }

    [Fact]
    public async Task GetById_WhenMissing_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetByIdAsync(999, _ct));
    }
}
