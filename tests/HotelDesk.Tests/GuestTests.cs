using Microsoft.EntityFrameworkCore;
using HotelDesk.Application.Abstractions;
using HotelDesk.Application.Common;
using HotelDesk.Application.Features.Bookings;
using HotelDesk.Application.Features.Guests;
using HotelDesk.Domain.Common;
using HotelDesk.Domain.Entities;
using HotelDesk.Domain.Enums;
using HotelDesk.Infrastructure.Security;

namespace HotelDesk.Tests;

/// <summary>Đặt phòng trực tuyến: khách chọn loại phòng, hệ thống tự gán phòng.</summary>
public class OnlineBookingTests : IDisposable
{
    private readonly TestDatabase _t = new();
    private readonly BookingService _service;
    private readonly CancellationToken _ct = CancellationToken.None;

    public OnlineBookingTests() => _service = new BookingService(_t.Db, _t.Clock);

    public void Dispose() => _t.Dispose();

    private OnlineBookingRequest Request(int fromToday, int nights, int guests = 2) =>
        new(_t.Standard.Id, _t.Today.AddDays(fromToday), _t.Today.AddDays(fromToday + nights), guests, null);

    private Task<GuestBookingDto> Book(int fromToday, int nights, int? customerId = null) =>
        _service.CreateOnlineAsync(customerId ?? _t.Customer.Id, Request(fromToday, nights), _ct);

    [Fact]
    public async Task CreateOnline_AssignsAFreeRoomOfTheChosenType_AndMarksSourceOnline()
    {
        var booking = await Book(1, 2);

        Assert.Equal("101", booking.RoomNumber);
        Assert.Equal(BookingStatus.Reserved, booking.Status);
        Assert.Equal(2, booking.Nights);
        Assert.Equal(1_000_000, booking.EstimatedRoomCharge);

        var saved = await _t.NewContext().Bookings.SingleAsync();
        Assert.Equal(BookingSource.Online, saved.Source);
    }

    [Fact]
    public async Task CreateOnline_SkipsRoomsAlreadyBookedForOverlappingDates()
    {
        await Book(1, 3);

        var second = await Book(2, 1);

        Assert.Equal("102", second.RoomNumber);
    }

    [Fact]
    public async Task CreateOnline_WhenEveryRoomOfTheTypeIsTaken_ThrowsConflict()
    {
        await Book(1, 2);
        await Book(1, 2);

        var ex = await Assert.ThrowsAsync<ConflictException>(() => Book(1, 2));

        Assert.Contains("đã hết", ex.Message);
    }

    [Fact]
    public async Task CreateOnline_SkipsRoomsUnderMaintenance()
    {
        _t.Room101.StartMaintenance();
        await _t.Db.SaveChangesAsync();

        var booking = await Book(1, 1);

        Assert.Equal("102", booking.RoomNumber);
    }

    [Fact]
    public async Task CreateOnline_TooManyGuestsForTheType_ThrowsConflict()
    {
        await Assert.ThrowsAsync<ConflictException>(() =>
            _service.CreateOnlineAsync(_t.Customer.Id, Request(1, 1, guests: 3), _ct));
    }

    [Fact]
    public async Task CreateOnline_CheckInInThePast_ThrowsDomainException()
    {
        await Assert.ThrowsAsync<DomainException>(() => Book(-1, 2));
    }

    [Fact]
    public async Task GetAvailability_CountsFreeRoomsPerTypeAndPricesTheStay()
    {
        await Book(1, 2);

        var result = await _service.GetAvailabilityAsync(
            new AvailabilityQuery { CheckIn = _t.Today.AddDays(1), CheckOut = _t.Today.AddDays(4), Guests = 2 }, _ct);

        var standard = Assert.Single(result);
        Assert.Equal(1, standard.AvailableRooms);
        Assert.Equal(3, standard.Nights);
        Assert.Equal(1_500_000, standard.TotalPrice);
    }

    [Fact]
    public async Task GetAvailability_HidesTypesThatCannotFitTheGuests()
    {
        var result = await _service.GetAvailabilityAsync(
            new AvailabilityQuery { CheckIn = _t.Today, CheckOut = _t.Today.AddDays(1), Guests = 3 }, _ct);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetByCustomer_ReturnsOnlyThatCustomersBookings()
    {
        var other = new Customer { FullName = "Trần Thị Bình", Phone = "0987654321" };
        _t.Db.Customers.Add(other);
        await _t.Db.SaveChangesAsync();
        await Book(1, 1);
        await Book(1, 1, customerId: other.Id);

        var mine = await _service.GetByCustomerAsync(_t.Customer.Id, _ct);

        Assert.Single(mine);
    }

    [Fact]
    public async Task CancelByCustomer_OwnReservedBooking_Cancels()
    {
        var booking = await Book(1, 1);

        var cancelled = await _service.CancelByCustomerAsync(_t.Customer.Id, booking.Id, _ct);

        Assert.Equal(BookingStatus.Cancelled, cancelled.Status);
    }

    [Fact]
    public async Task CancelByCustomer_SomeoneElsesBooking_ThrowsNotFound()
    {
        var other = new Customer { FullName = "Trần Thị Bình", Phone = "0987654321" };
        _t.Db.Customers.Add(other);
        await _t.Db.SaveChangesAsync();
        var booking = await Book(1, 1);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.CancelByCustomerAsync(other.Id, booking.Id, _ct));

        var saved = await _t.NewContext().Bookings.SingleAsync();
        Assert.Equal(BookingStatus.Reserved, saved.Status);
    }
}

public class GuestAccountTests : IDisposable
{
    private sealed class FakeTokens : ITokenService
    {
        public AccessToken CreateToken(User user) => new("staff-token", DateTime.MaxValue);
        public AccessToken CreateToken(Customer customer) => new($"guest-{customer.Id}", DateTime.MaxValue);
    }

    private readonly TestDatabase _t = new();
    private readonly GuestAccountService _service;
    private readonly CancellationToken _ct = CancellationToken.None;

    public GuestAccountTests() => _service = new GuestAccountService(_t.Db, new BcryptPasswordHasher(), new FakeTokens());

    public void Dispose() => _t.Dispose();

    private static GuestRegisterRequest Register(string phone = "0901234567", string email = "Khach@Example.com") =>
        new("Phạm Thu Hà", phone, email, "matkhau123");

    [Fact]
    public async Task Register_ThenLoginWithEmailOrPhone_Succeeds()
    {
        var registered = await _service.RegisterAsync(Register(), _ct);

        var byEmail = await _service.LoginAsync(new GuestLoginRequest("khach@example.com", "matkhau123"), _ct);
        var byPhone = await _service.LoginAsync(new GuestLoginRequest("0901234567", "matkhau123"), _ct);

        Assert.Equal($"guest-{registered.Profile.Id}", byEmail.AccessToken);
        Assert.Equal(registered.Profile.Id, byPhone.Profile.Id);
        Assert.Equal("khach@example.com", registered.Profile.Email);
    }

    [Fact]
    public async Task Login_WrongPassword_ThrowsUnauthorized()
    {
        await _service.RegisterAsync(Register(), _ct);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _service.LoginAsync(new GuestLoginRequest("0901234567", "sai-mat-khau"), _ct));
    }

    [Fact]
    public async Task Login_FrontDeskCustomerWithoutAccount_ThrowsUnauthorized()
    {
        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _service.LoginAsync(new GuestLoginRequest(_t.Customer.Phone, "bat-ky"), _ct));
    }

    [Fact]
    public async Task Register_PhoneOfFrontDeskCustomer_IsRejectedSoTheirHistoryCannotBeClaimed()
    {
        var ex = await Assert.ThrowsAsync<ConflictException>(() => _service.RegisterAsync(Register(phone: _t.Customer.Phone), _ct));

        Assert.Contains("lễ tân", ex.Message);
        Assert.Null((await _t.NewContext().Customers.SingleAsync(c => c.Id == _t.Customer.Id)).PasswordHash);
    }

    [Fact]
    public async Task Register_EmailAlreadyRegistered_ThrowsConflict()
    {
        await _service.RegisterAsync(Register(), _ct);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _service.RegisterAsync(Register(phone: "0909999999", email: "KHACH@example.com"), _ct));
    }
}
