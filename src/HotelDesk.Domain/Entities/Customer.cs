using HotelDesk.Domain.Common;

namespace HotelDesk.Domain.Entities;

public class Customer : BaseEntity
{
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? IdentityNumber { get; set; }

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
