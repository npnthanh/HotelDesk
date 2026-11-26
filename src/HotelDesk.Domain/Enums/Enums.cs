namespace HotelDesk.Domain.Enums;

public enum UserRole
{
    Admin = 1,
    Receptionist = 2
}

public enum RoomStatus
{
    Available = 1,
    Occupied = 2,
    Cleaning = 3,
    Maintenance = 4
}

public enum BookingStatus
{
    Reserved = 1,
    CheckedIn = 2,
    CheckedOut = 3,
    Cancelled = 4
}

public enum PaymentMethod
{
    Cash = 1,
    BankTransfer = 2,
    Card = 3
}
