using HotelDesk.Domain.Common;
using HotelDesk.Domain.Entities;
using HotelDesk.Domain.Enums;

namespace HotelDesk.Tests;

public class DomainTests
{
    private static readonly DateOnly D = new(2026, 12, 10);

    [Theory]
    [InlineData(0, 3, 1, 4, true)]   // giao nhau một phần
    [InlineData(0, 5, 1, 2, true)]   // nằm trọn bên trong
    [InlineData(0, 2, 2, 4, false)]  // ngày trả = ngày nhận của đơn sau
    [InlineData(2, 4, 0, 2, false)]  // ngược lại
    [InlineData(0, 1, 5, 6, false)]  // tách rời
    public void Overlaps_TreatsStayAsHalfOpenRange(int s1, int e1, int s2, int e2, bool expected)
    {
        Assert.Equal(expected, Booking.Overlaps(D.AddDays(s1), D.AddDays(e1), D.AddDays(s2), D.AddDays(e2)));
    }

    [Fact]
    public void Room_FollowsLifecycle_AvailableOccupiedCleaningAvailable()
    {
        var room = new Room { Number = "101" };

        room.MarkOccupied();
        Assert.Equal(RoomStatus.Occupied, room.Status);
        room.MarkNeedsCleaning();
        Assert.Equal(RoomStatus.Cleaning, room.Status);
        room.MarkCleaned();
        Assert.Equal(RoomStatus.Available, room.Status);
    }

    [Fact]
    public void Room_WithGuest_CannotGoToMaintenance()
    {
        var room = new Room { Number = "101" };
        room.MarkOccupied();

        Assert.Throws<DomainException>(room.StartMaintenance);
    }

    [Fact]
    public void Room_InMaintenance_CannotTakeGuest()
    {
        var room = new Room { Number = "101" };
        room.StartMaintenance();

        Assert.Throws<DomainException>(room.MarkOccupied);
    }
}
