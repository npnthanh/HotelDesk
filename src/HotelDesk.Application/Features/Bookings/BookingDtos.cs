using System.ComponentModel.DataAnnotations;
using HotelDesk.Application.Common;
using HotelDesk.Domain.Enums;

namespace HotelDesk.Application.Features.Bookings;

public record BookingListItemDto(
    int Id, string Code, int CustomerId, string CustomerName, string CustomerPhone,
    int RoomId, string RoomNumber, string RoomTypeName,
    DateOnly CheckInDate, DateOnly CheckOutDate, int Guests, decimal Deposit, BookingStatus Status);

public record ServiceUsageDto(int Id, string ServiceName, int Quantity, decimal UnitPrice, decimal Amount, DateTime UsedAt);

public record InvoiceDto(
    int Id, string Code, int Nights, decimal PricePerNight, decimal RoomCharge, decimal ServiceCharge,
    decimal Discount, decimal Deposit, decimal Total, decimal AmountDue, PaymentMethod PaymentMethod, DateTime IssuedAt);

public record BookingDetailDto(
    BookingListItemDto Booking,
    string? Note,
    decimal PricePerNight,
    DateTime? ActualCheckInAt,
    DateTime? ActualCheckOutAt,
    IReadOnlyList<ServiceUsageDto> Services,
    InvoiceDto? Invoice);

public record CreateBookingRequest(
    [Range(1, int.MaxValue)] int CustomerId,
    [Range(1, int.MaxValue)] int RoomId,
    DateOnly CheckInDate,
    DateOnly CheckOutDate,
    [Range(1, 20)] int Guests,
    [Range(0, 1_000_000_000)] decimal Deposit,
    [StringLength(500)] string? Note);

public record AddServiceRequest(
    [Range(1, int.MaxValue)] int ServiceItemId,
    [Range(1, 1000)] int Quantity);

public record CheckOutRequest(
    [Range(0, 1_000_000_000)] decimal Discount,
    PaymentMethod PaymentMethod = PaymentMethod.Cash);

public class BookingQuery : PagedQuery
{
    public BookingStatus? Status { get; set; }

    /// <summary>Lọc các đơn có thời gian lưu trú giao với khoảng [From, To].</summary>
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
}
