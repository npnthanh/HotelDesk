using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using HotelDesk.Application.Abstractions;
using HotelDesk.Application.Common;
using HotelDesk.Domain.Entities;
using HotelDesk.Domain.Enums;

namespace HotelDesk.Application.Features.Rooms;

public record RoomDto(
    int Id, string Number, int Floor, int RoomTypeId, string RoomTypeName,
    decimal PricePerNight, int Capacity, RoomStatus Status, string? Note);

public record SaveRoomRequest(
    [Required, StringLength(10)] string Number,
    [Range(0, 200)] int Floor,
    [Range(1, int.MaxValue)] int RoomTypeId,
    [StringLength(500)] string? Note);

public enum RoomAction
{
    MarkCleaned = 1,
    StartMaintenance = 2,
    FinishMaintenance = 3
}

public record ChangeRoomStatusRequest([Required] RoomAction Action);

public class RoomQuery : PagedQuery
{
    public RoomStatus? Status { get; set; }
    public int? RoomTypeId { get; set; }
    public int? Floor { get; set; }
}

public class AvailableRoomQuery
{
    [Required] public DateOnly CheckIn { get; set; }
    [Required] public DateOnly CheckOut { get; set; }
    public int? RoomTypeId { get; set; }
    [Range(1, 20)] public int Guests { get; set; } = 1;
}

public interface IRoomService
{
    Task<PagedResult<RoomDto>> GetPagedAsync(RoomQuery query, CancellationToken ct);
    Task<RoomDto> GetByIdAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<RoomDto>> GetAvailableAsync(AvailableRoomQuery query, CancellationToken ct);
    Task<RoomDto> CreateAsync(SaveRoomRequest request, CancellationToken ct);
    Task<RoomDto> UpdateAsync(int id, SaveRoomRequest request, CancellationToken ct);
    Task<RoomDto> ChangeStatusAsync(int id, RoomAction action, CancellationToken ct);
    Task DeleteAsync(int id, CancellationToken ct);
}

public class RoomService(IApplicationDbContext db) : IRoomService
{
    public Task<PagedResult<RoomDto>> GetPagedAsync(RoomQuery query, CancellationToken ct)
    {
        var rooms = db.Rooms.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            var keyword = query.Keyword.Trim();
            rooms = rooms.Where(r => r.Number.Contains(keyword) || r.RoomType.Name.Contains(keyword));
        }
        if (query.Status is not null) rooms = rooms.Where(r => r.Status == query.Status);
        if (query.RoomTypeId is not null) rooms = rooms.Where(r => r.RoomTypeId == query.RoomTypeId);
        if (query.Floor is not null) rooms = rooms.Where(r => r.Floor == query.Floor);

        return rooms
            .OrderBy(r => r.Floor).ThenBy(r => r.Number)
            .Select(ToDto)
            .ToPagedResultAsync(query, ct);
    }

    public async Task<RoomDto> GetByIdAsync(int id, CancellationToken ct) =>
        await db.Rooms.AsNoTracking().Where(r => r.Id == id).Select(ToDto).FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException("phòng", id);

    public async Task<IReadOnlyList<RoomDto>> GetAvailableAsync(AvailableRoomQuery query, CancellationToken ct)
    {
        if (query.CheckOut <= query.CheckIn)
            throw new ConflictException("Ngày trả phòng phải sau ngày nhận phòng.");

        var rooms = db.Rooms.AsNoTracking()
            .Where(r => r.Status != RoomStatus.Maintenance && r.RoomType.Capacity >= query.Guests)
            .Where(r => !r.Bookings.Any(b =>
                (b.Status == BookingStatus.Reserved || b.Status == BookingStatus.CheckedIn)
                && b.CheckInDate < query.CheckOut
                && query.CheckIn < b.CheckOutDate));

        if (query.RoomTypeId is not null) rooms = rooms.Where(r => r.RoomTypeId == query.RoomTypeId);

        return await rooms.OrderBy(r => r.RoomType.PricePerNight).ThenBy(r => r.Number).Select(ToDto).ToListAsync(ct);
    }

    public async Task<RoomDto> CreateAsync(SaveRoomRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, null, ct);
        var room = new Room();
        Apply(room, request);
        db.Rooms.Add(room);
        await db.SaveChangesAsync(ct);
        return await GetByIdAsync(room.Id, ct);
    }

    public async Task<RoomDto> UpdateAsync(int id, SaveRoomRequest request, CancellationToken ct)
    {
        var room = await db.Rooms.FindAsync([id], ct) ?? throw new NotFoundException("phòng", id);
        await ValidateAsync(request, id, ct);
        Apply(room, request);
        await db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task<RoomDto> ChangeStatusAsync(int id, RoomAction action, CancellationToken ct)
    {
        var room = await db.Rooms.FindAsync([id], ct) ?? throw new NotFoundException("phòng", id);
        switch (action)
        {
            case RoomAction.MarkCleaned: room.MarkCleaned(); break;
            case RoomAction.StartMaintenance: room.StartMaintenance(); break;
            case RoomAction.FinishMaintenance: room.FinishMaintenance(); break;
            default: throw new ConflictException("Thao tác không hợp lệ.");
        }
        await db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var room = await db.Rooms.FindAsync([id], ct) ?? throw new NotFoundException("phòng", id);
        if (await db.Bookings.AnyAsync(b => b.RoomId == id, ct))
            throw new ConflictException("Phòng đã có lịch sử đặt phòng, không thể xóa. Hãy chuyển sang bảo trì.");
        db.Rooms.Remove(room);
        await db.SaveChangesAsync(ct);
    }

    private async Task ValidateAsync(SaveRoomRequest request, int? exceptId, CancellationToken ct)
    {
        var number = request.Number.Trim();
        if (await db.Rooms.AnyAsync(r => r.Number == number && r.Id != exceptId, ct))
            throw new ConflictException($"Số phòng {number} đã tồn tại.");
        if (!await db.RoomTypes.AnyAsync(t => t.Id == request.RoomTypeId, ct))
            throw new NotFoundException("loại phòng", request.RoomTypeId);
    }

    private static void Apply(Room room, SaveRoomRequest request)
    {
        room.Number = request.Number.Trim();
        room.Floor = request.Floor;
        room.RoomTypeId = request.RoomTypeId;
        room.Note = request.Note?.Trim();
    }

    private static readonly System.Linq.Expressions.Expression<Func<Room, RoomDto>> ToDto = r => new RoomDto(
        r.Id, r.Number, r.Floor, r.RoomTypeId, r.RoomType.Name,
        r.RoomType.PricePerNight, r.RoomType.Capacity, r.Status, r.Note);
}
