using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using HotelDesk.Application.Abstractions;
using HotelDesk.Application.Common;
using HotelDesk.Domain.Entities;
using HotelDesk.Domain.Enums;

namespace HotelDesk.Application.Features.Bookings;

public interface IBookingService
{
    Task<PagedResult<BookingListItemDto>> GetPagedAsync(BookingQuery query, CancellationToken ct);
    Task<BookingDetailDto> GetByIdAsync(int id, CancellationToken ct);
    Task<BookingDetailDto> CreateAsync(CreateBookingRequest request, CancellationToken ct);
    Task<BookingDetailDto> CheckInAsync(int id, CancellationToken ct);
    Task<BookingDetailDto> AddServiceAsync(int id, AddServiceRequest request, CancellationToken ct);
    Task<BookingDetailDto> CheckOutAsync(int id, CheckOutRequest request, CancellationToken ct);
    Task<BookingDetailDto> CancelAsync(int id, CancellationToken ct);
}

public class BookingService(IApplicationDbContext db, TimeProvider clock) : IBookingService
{
    private static readonly BookingStatus[] ActiveStatuses = [BookingStatus.Reserved, BookingStatus.CheckedIn];

    private DateTime Now => clock.GetLocalNow().DateTime;

    public Task<PagedResult<BookingListItemDto>> GetPagedAsync(BookingQuery query, CancellationToken ct)
    {
        var bookings = db.Bookings.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            var keyword = query.Keyword.Trim();
            bookings = bookings.Where(b =>
                b.Code.Contains(keyword) || b.Customer.FullName.Contains(keyword) ||
                b.Customer.Phone.Contains(keyword) || b.Room.Number.Contains(keyword));
        }
        if (query.Status is not null) bookings = bookings.Where(b => b.Status == query.Status);
        if (query.From is not null) bookings = bookings.Where(b => b.CheckOutDate > query.From);
        if (query.To is not null) bookings = bookings.Where(b => b.CheckInDate <= query.To);

        return bookings
            .OrderByDescending(b => b.CheckInDate).ThenByDescending(b => b.Id)
            .Select(ToListItem)
            .ToPagedResultAsync(query, ct);
    }

    public async Task<BookingDetailDto> GetByIdAsync(int id, CancellationToken ct)
    {
        var booking = await db.Bookings.AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.Room).ThenInclude(r => r.RoomType)
            .Include(b => b.ServiceUsages).ThenInclude(s => s.ServiceItem)
            .Include(b => b.Invoice)
            .FirstOrDefaultAsync(b => b.Id == id, ct)
            ?? throw new NotFoundException("đơn đặt phòng", id);

        return ToDetail(booking);
    }

    public async Task<BookingDetailDto> CreateAsync(CreateBookingRequest request, CancellationToken ct)
    {
        Booking.ValidateStay(request.CheckInDate, request.CheckOutDate, DateOnly.FromDateTime(Now));

        if (!await db.Customers.AnyAsync(c => c.Id == request.CustomerId, ct))
            throw new NotFoundException("khách hàng", request.CustomerId);

        // Kiểm tra trùng lịch và ghi đơn phải nằm trong cùng một transaction có khóa phòng,
        // nếu không hai request đồng thời đều thấy "phòng trống" và cùng đặt thành công.
        await using var transaction = await db.BeginTransactionAsync(ct);
        await db.LockRoomAsync(request.RoomId, ct);

        var room = await db.Rooms.Include(r => r.RoomType).FirstOrDefaultAsync(r => r.Id == request.RoomId, ct)
                   ?? throw new NotFoundException("phòng", request.RoomId);

        if (room.Status == RoomStatus.Maintenance)
            throw new ConflictException($"Phòng {room.Number} đang bảo trì.");
        if (request.Guests > room.RoomType.Capacity)
            throw new ConflictException($"Phòng {room.Number} chỉ chứa tối đa {room.RoomType.Capacity} khách.");

        var clash = await db.Bookings
            .Where(b => b.RoomId == request.RoomId && ActiveStatuses.Contains(b.Status))
            .Where(b => b.CheckInDate < request.CheckOutDate && request.CheckInDate < b.CheckOutDate)
            .Select(b => new { b.Code, b.CheckInDate, b.CheckOutDate })
            .FirstOrDefaultAsync(ct);
        if (clash is not null)
            throw new ConflictException(
                $"Phòng {room.Number} đã được đặt từ {clash.CheckInDate:dd/MM/yyyy} đến {clash.CheckOutDate:dd/MM/yyyy} (đơn {clash.Code}).");

        var booking = new Booking
        {
            Code = NewCode("BK"),
            CustomerId = request.CustomerId,
            RoomId = room.Id,
            CheckInDate = request.CheckInDate,
            CheckOutDate = request.CheckOutDate,
            Guests = request.Guests,
            Deposit = request.Deposit,
            Note = request.Note?.Trim()
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return await GetByIdAsync(booking.Id, ct);
    }

    public async Task<BookingDetailDto> CheckInAsync(int id, CancellationToken ct)
    {
        var booking = await LoadForUpdateAsync(id, ct);
        booking.CheckIn(Now);
        await db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task<BookingDetailDto> AddServiceAsync(int id, AddServiceRequest request, CancellationToken ct)
    {
        var booking = await LoadForUpdateAsync(id, ct);
        var item = await db.ServiceItems.FindAsync([request.ServiceItemId], ct)
                   ?? throw new NotFoundException("dịch vụ", request.ServiceItemId);

        booking.AddService(item, request.Quantity, Now);
        await db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task<BookingDetailDto> CheckOutAsync(int id, CheckOutRequest request, CancellationToken ct)
    {
        var booking = await LoadForUpdateAsync(id, ct, includeServices: true);
        booking.CheckOut(Now, request.Discount, request.PaymentMethod, NewCode("HD"));
        await db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task<BookingDetailDto> CancelAsync(int id, CancellationToken ct)
    {
        var booking = await LoadForUpdateAsync(id, ct);
        booking.Cancel();
        await db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    private async Task<Booking> LoadForUpdateAsync(int id, CancellationToken ct, bool includeServices = false)
    {
        IQueryable<Booking> query = db.Bookings.Include(b => b.Room).ThenInclude(r => r.RoomType);
        if (includeServices) query = query.Include(b => b.ServiceUsages);
        return await query.FirstOrDefaultAsync(b => b.Id == id, ct)
               ?? throw new NotFoundException("đơn đặt phòng", id);
    }

    /// <summary>Mã dạng BK261126-4F9A2C: tiền tố + ngày + 6 ký tự ngẫu nhiên (cột Code có unique index).</summary>
    private string NewCode(string prefix) =>
        $"{prefix}{Now:yyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

    private static readonly Expression<Func<Booking, BookingListItemDto>> ToListItem = b => new BookingListItemDto(
        b.Id, b.Code, b.CustomerId, b.Customer.FullName, b.Customer.Phone,
        b.RoomId, b.Room.Number, b.Room.RoomType.Name,
        b.CheckInDate, b.CheckOutDate, b.Guests, b.Deposit, b.Status);

    private static BookingDetailDto ToDetail(Booking b)
    {
        var item = new BookingListItemDto(
            b.Id, b.Code, b.CustomerId, b.Customer.FullName, b.Customer.Phone,
            b.RoomId, b.Room.Number, b.Room.RoomType.Name,
            b.CheckInDate, b.CheckOutDate, b.Guests, b.Deposit, b.Status);

        var services = b.ServiceUsages
            .OrderBy(s => s.UsedAt)
            .Select(s => new ServiceUsageDto(s.Id, s.ServiceItem.Name, s.Quantity, s.UnitPrice, s.Amount, s.UsedAt))
            .ToList();

        var invoice = b.Invoice is null
            ? null
            : new InvoiceDto(
                b.Invoice.Id, b.Invoice.Code, b.Invoice.Nights, b.Invoice.PricePerNight, b.Invoice.RoomCharge,
                b.Invoice.ServiceCharge, b.Invoice.Discount, b.Invoice.Deposit, b.Invoice.Total,
                b.Invoice.AmountDue, b.Invoice.PaymentMethod, b.Invoice.IssuedAt);

        return new BookingDetailDto(item, b.Note, b.Room.RoomType.PricePerNight,
            b.ActualCheckInAt, b.ActualCheckOutAt, services, invoice);
    }
}
