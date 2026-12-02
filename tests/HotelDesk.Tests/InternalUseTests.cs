using Microsoft.EntityFrameworkCore;
using HotelDesk.Application.Features.Bookings;
using HotelDesk.Application.Features.Users;
using HotelDesk.Domain.Entities;
using HotelDesk.Domain.Enums;
using HotelDesk.Infrastructure.Security;
using HotelDesk.Infrastructure.Time;

namespace HotelDesk.Tests;

/// <summary>Chốt giá lúc đặt, giờ Việt Nam và đặt lại mật khẩu nhân viên.</summary>
public class InternalUseTests : IDisposable
{
    private readonly TestDatabase _t = new();
    private readonly BookingService _bookings;
    private readonly CancellationToken _ct = CancellationToken.None;

    public InternalUseTests() => _bookings = new BookingService(_t.Db, _t.Clock);

    public void Dispose() => _t.Dispose();

    // Đổi giá trên chính context mà service đang dùng: context đó đang theo dõi entity loại phòng,
    // nên đổi qua context khác thì service vẫn thấy giá cũ và test sẽ đạt mà không kiểm tra được gì.
    private async Task RaiseStandardPriceAsync(decimal price)
    {
        _t.Standard.PricePerNight = price;
        await _t.Db.SaveChangesAsync(_ct);
    }

    // ---------- Chốt giá lúc đặt ----------

    [Fact]
    public async Task CheckOut_UsesPriceLockedAtBooking_NotPriceChangedAfterwards()
    {
        var booking = await _bookings.CreateAsync(
            new CreateBookingRequest(_t.Customer.Id, _t.Room101.Id, _t.Today, _t.Today.AddDays(2), 2, 0, null), _ct);
        await _bookings.CheckInAsync(booking.Booking.Id, _ct);

        await RaiseStandardPriceAsync(900_000); // admin tăng giá khi khách đang ở

        _t.Clock.Now = _t.Clock.Now.AddDays(2);
        var result = await _bookings.CheckOutAsync(booking.Booking.Id, new CheckOutRequest(0), _ct);

        Assert.Equal(500_000m, result.Invoice!.PricePerNight);
        Assert.Equal(1_000_000m, result.Invoice.RoomCharge);
    }

    [Fact]
    public async Task OnlineBooking_KeepsQuotedPrice_WhenRoomTypePriceChanges()
    {
        var booking = await _bookings.CreateOnlineAsync(_t.Customer.Id,
            new OnlineBookingRequest(_t.Standard.Id, _t.Today.AddDays(1), _t.Today.AddDays(3), 2, null), _ct);

        await RaiseStandardPriceAsync(900_000);

        var mine = Assert.Single(await _bookings.GetByCustomerAsync(_t.Customer.Id, _ct));
        Assert.Equal(booking.Id, mine.Id);
        Assert.Equal(500_000m, mine.PricePerNight);
        Assert.Equal(1_000_000m, mine.EstimatedRoomCharge);

        var detail = await _bookings.GetByIdAsync(booking.Id, _ct);
        Assert.Equal(500_000m, detail.PricePerNight);
    }

    [Fact]
    public async Task NewBooking_AfterPriceChange_UsesNewPrice()
    {
        await RaiseStandardPriceAsync(900_000);

        var booking = await _bookings.CreateAsync(
            new CreateBookingRequest(_t.Customer.Id, _t.Room101.Id, _t.Today, _t.Today.AddDays(1), 2, 0, null), _ct);

        Assert.Equal(900_000m, booking.PricePerNight);
    }

    // ---------- Giờ Việt Nam ----------

    [Fact]
    public void HotelClock_DefaultsToVietnamTime_RegardlessOfServerZone()
    {
        var clock = HotelTimeProvider.Create(null);

        Assert.Equal(TimeSpan.FromHours(7), clock.LocalTimeZone.GetUtcOffset(DateTime.UtcNow));
        Assert.Equal(TimeSpan.FromHours(7), clock.GetLocalNow().Offset);
    }

    [Fact]
    public void HotelClock_AtUtcEvening_IsAlreadyNextDayInVietnam()
    {
        // 20:00 UTC ngày 01/12 là 03:00 sáng 02/12 ở Việt Nam: "hôm nay" của khách sạn phải là 02/12.
        var utc = new DateTimeOffset(2026, 12, 1, 20, 0, 0, TimeSpan.Zero);
        var local = TimeZoneInfo.ConvertTime(utc, HotelTimeProvider.Create("Asia/Ho_Chi_Minh").LocalTimeZone);

        Assert.Equal(new DateOnly(2026, 12, 2), DateOnly.FromDateTime(local.DateTime));
    }

    [Fact]
    public void HotelClock_UnknownZone_FailsAtStartup()
    {
        Assert.Throws<InvalidOperationException>(() => HotelTimeProvider.Create("Not/AZone"));
    }

    // ---------- Tài khoản nhân viên ----------

    [Fact]
    public async Task ResetPassword_ReplacesHash_SoNewPasswordWorks()
    {
        var hasher = new BcryptPasswordHasher();
        var users = new UserService(_t.Db, hasher);
        var created = await users.CreateAsync(new CreateUserRequest("letan2", "Lễ tân ca chiều", "MatKhauCu1", UserRole.Receptionist), _ct);

        await users.ResetPasswordAsync(created.Id, "MatKhauMoi2", _ct);

        var saved = await _t.NewContext().Users.SingleAsync(u => u.Id == created.Id, _ct);
        Assert.True(hasher.Verify("MatKhauMoi2", saved.PasswordHash));
        Assert.False(hasher.Verify("MatKhauCu1", saved.PasswordHash));
    }
}
