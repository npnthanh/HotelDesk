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

    // Dành cho khách trên trang web
    Task<IReadOnlyList<RoomTypeAvailabilityDto>> GetAvailabilityAsync(AvailabilityQuery query, CancellationToken ct);
    Task<GuestBookingDto> CreateOnlineAsync(int customerId, OnlineBookingRequest request, CancellationToken ct);
    Task<IReadOnlyList<GuestBookingDto>> GetByCustomerAsync(int customerId, CancellationToken ct);
    Task<GuestBookingDto> CancelByCustomerAsync(int customerId, int bookingId, CancellationToken ct);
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

        var clash = await FindClashAsync(request.RoomId, request.CheckInDate, request.CheckOutDate, ct);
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
            PricePerNight = room.RoomType.PricePerNight,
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

    // ---------- Khách tự đặt trên trang web ----------

    public async Task<IReadOnlyList<RoomTypeAvailabilityDto>> GetAvailabilityAsync(AvailabilityQuery query, CancellationToken ct)
    {
        Booking.ValidateStay(query.CheckIn, query.CheckOut, DateOnly.FromDateTime(Now));
        var nights = query.CheckOut.DayNumber - query.CheckIn.DayNumber;

        var types = await db.RoomTypes.AsNoTracking()
            .Where(t => t.Capacity >= query.Guests)
            .Select(t => new
            {
                t.Id, t.Name, t.PricePerNight, t.Capacity, t.Description,
                Available = t.Rooms.Count(r => r.Status != RoomStatus.Maintenance && !r.Bookings.Any(b =>
                    (b.Status == BookingStatus.Reserved || b.Status == BookingStatus.CheckedIn)
                    && b.CheckInDate < query.CheckOut && query.CheckIn < b.CheckOutDate)),
                ImageIds = t.Images.OrderBy(i => i.SortOrder).ThenBy(i => i.Id).Select(i => i.Id).ToList()
            })
            .ToListAsync(ct);

        // Sắp xếp theo giá sau khi tải về: danh sách loại phòng chỉ vài dòng,
        // và SQLite (dùng trong test) không ORDER BY được cột decimal.
        return types
            .OrderBy(t => t.PricePerNight)
            .Select(t => new RoomTypeAvailabilityDto(t.Id, t.Name, t.PricePerNight, t.Capacity, t.Description,
                t.Available, nights, nights * t.PricePerNight, t.ImageIds))
            .ToList();
    }

    /// <summary>
    /// Khách chọn loại phòng, hệ thống gán phòng trống đầu tiên của loại đó.
    /// Mỗi phòng ứng viên được thử trong một transaction riêng: khóa phòng trước, rồi mới kiểm tra trùng lịch
    /// và ghi đơn, nên hai khách đặt cùng lúc không thể nhận cùng một phòng. Chỉ giữ một khóa tại một thời điểm
    /// nên không có deadlock giữa các request.
    /// </summary>
    public async Task<GuestBookingDto> CreateOnlineAsync(int customerId, OnlineBookingRequest request, CancellationToken ct)
    {
        Booking.ValidateStay(request.CheckInDate, request.CheckOutDate, DateOnly.FromDateTime(Now));

        var type = await db.RoomTypes.AsNoTracking().FirstOrDefaultAsync(t => t.Id == request.RoomTypeId, ct)
                   ?? throw new NotFoundException("loại phòng", request.RoomTypeId);
        if (request.Guests > type.Capacity)
            throw new ConflictException($"Phòng {type.Name} chỉ chứa tối đa {type.Capacity} khách.");

        // Đọc danh sách ứng viên ngoài transaction. Ở REPEATABLE READ, SELECT thường đầu tiên chốt snapshot
        // của transaction; nếu nó chạy trước khi khóa phòng thì khóa xong vẫn đọc dữ liệu cũ và đặt trùng.
        var candidateIds = await db.Rooms
            .Where(r => r.RoomTypeId == type.Id && r.Status != RoomStatus.Maintenance)
            .OrderBy(r => r.Id)
            .Select(r => r.Id)
            .ToListAsync(ct);

        foreach (var roomId in candidateIds)
        {
            // Mỗi phòng một transaction, khóa là lệnh đầu tiên: snapshot luôn được chốt sau khi có khóa.
            await using var transaction = await db.BeginTransactionAsync(ct);
            await db.LockRoomAsync(roomId, ct);
            if (!await db.Rooms.AnyAsync(r => r.Id == roomId && r.Status != RoomStatus.Maintenance, ct)) continue;
            if (await FindClashAsync(roomId, request.CheckInDate, request.CheckOutDate, ct) is not null) continue;

            var booking = new Booking
            {
                Code = NewCode("BK"),
                CustomerId = customerId,
                RoomId = roomId,
                CheckInDate = request.CheckInDate,
                CheckOutDate = request.CheckOutDate,
                Guests = request.Guests,
                PricePerNight = type.PricePerNight,
                Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
                Source = BookingSource.Online
            };
            db.Bookings.Add(booking);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return await GetForCustomerAsync(customerId, booking.Id, ct);
        }

        throw new ConflictException(
            $"Phòng {type.Name} đã hết từ {request.CheckInDate:dd/MM/yyyy} đến {request.CheckOutDate:dd/MM/yyyy}. Vui lòng chọn loại phòng hoặc ngày khác.");
    }

    public async Task<IReadOnlyList<GuestBookingDto>> GetByCustomerAsync(int customerId, CancellationToken ct)
    {
        var bookings = await QueryGuestBookings()
            .Where(b => b.CustomerId == customerId)
            .OrderByDescending(b => b.CheckInDate).ThenByDescending(b => b.Id)
            .ToListAsync(ct);
        var covers = await CoverImagesAsync(bookings.Select(b => b.Room.RoomTypeId), ct);
        return bookings.Select(b => ToGuestDto(b, covers)).ToList();
    }

    /// <summary>Khách chỉ hủy được đơn của chính mình; đơn của người khác trả 404 để không lộ là đơn tồn tại.</summary>
    public async Task<GuestBookingDto> CancelByCustomerAsync(int customerId, int bookingId, CancellationToken ct)
    {
        var booking = await db.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId && b.CustomerId == customerId, ct)
                      ?? throw new NotFoundException("đơn đặt phòng", bookingId);
        booking.Cancel();
        await db.SaveChangesAsync(ct);
        return await GetForCustomerAsync(customerId, bookingId, ct);
    }

    private async Task<GuestBookingDto> GetForCustomerAsync(int customerId, int bookingId, CancellationToken ct)
    {
        var booking = await QueryGuestBookings().FirstOrDefaultAsync(b => b.Id == bookingId && b.CustomerId == customerId, ct)
                      ?? throw new NotFoundException("đơn đặt phòng", bookingId);
        return ToGuestDto(booking, await CoverImagesAsync([booking.Room.RoomTypeId], ct));
    }

    private IQueryable<Booking> QueryGuestBookings() =>
        db.Bookings.AsNoTracking().Include(b => b.Room).ThenInclude(r => r.RoomType).Include(b => b.Invoice);

    /// <summary>Ảnh bìa (ảnh đầu tiên) của từng hạng phòng. Chỉ đọc Id, không tải dữ liệu ảnh.</summary>
    private async Task<Dictionary<int, int>> CoverImagesAsync(IEnumerable<int> roomTypeIds, CancellationToken ct)
    {
        var ids = roomTypeIds.Distinct().ToList();
        var images = await db.RoomTypeImages.AsNoTracking()
            .Where(i => ids.Contains(i.RoomTypeId))
            .Select(i => new { i.RoomTypeId, i.Id, i.SortOrder })
            .ToListAsync(ct);
        return images.GroupBy(i => i.RoomTypeId)
            .ToDictionary(g => g.Key, g => g.OrderBy(i => i.SortOrder).ThenBy(i => i.Id).First().Id);
    }

    private static GuestBookingDto ToGuestDto(Booking b, IReadOnlyDictionary<int, int> covers)
    {
        var nights = b.CheckOutDate.DayNumber - b.CheckInDate.DayNumber;
        var price = b.PricePerNight;
        return new GuestBookingDto(
            b.Id, b.Code, b.Room.RoomType.Name, b.Room.Number,
            b.CheckInDate, b.CheckOutDate, b.Guests, nights,
            price, nights * price, b.Deposit,
            b.Status, b.Note, b.Invoice?.Total, b.CreatedAt, covers.TryGetValue(b.Room.RoomTypeId, out var cover) ? cover : null);
    }

    // ---------- Dùng chung ----------

    /// <summary>Đơn còn hiệu lực (đã đặt hoặc đang ở) của phòng có khoảng lưu trú giao với [checkIn, checkOut).</summary>
    private Task<BookingClash?> FindClashAsync(int roomId, DateOnly checkIn, DateOnly checkOut, CancellationToken ct) =>
        db.Bookings
            .Where(b => b.RoomId == roomId && ActiveStatuses.Contains(b.Status))
            .Where(b => b.CheckInDate < checkOut && checkIn < b.CheckOutDate)
            .Select(b => new BookingClash(b.Code, b.CheckInDate, b.CheckOutDate))
            .FirstOrDefaultAsync(ct);

    private sealed record BookingClash(string Code, DateOnly CheckInDate, DateOnly CheckOutDate);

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
        b.CheckInDate, b.CheckOutDate, b.Guests, b.Deposit, b.Status, b.Source);

    private static BookingDetailDto ToDetail(Booking b)
    {
        var item = new BookingListItemDto(
            b.Id, b.Code, b.CustomerId, b.Customer.FullName, b.Customer.Phone,
            b.RoomId, b.Room.Number, b.Room.RoomType.Name,
            b.CheckInDate, b.CheckOutDate, b.Guests, b.Deposit, b.Status, b.Source);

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

        return new BookingDetailDto(item, b.Note, b.PricePerNight,
            b.ActualCheckInAt, b.ActualCheckOutAt, services, invoice);
    }
}
