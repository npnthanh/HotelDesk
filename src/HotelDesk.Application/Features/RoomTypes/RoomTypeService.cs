using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using HotelDesk.Application.Abstractions;
using HotelDesk.Application.Common;
using HotelDesk.Domain.Entities;

namespace HotelDesk.Application.Features.RoomTypes;

/// <summary>ImageIds: ảnh theo thứ tự hiển thị, phần tử đầu là ảnh bìa.</summary>
public record RoomTypeDto(int Id, string Name, decimal PricePerNight, int Capacity, string? Description, int RoomCount, IReadOnlyList<int> ImageIds);

public record SaveRoomTypeRequest(
    [Required, StringLength(100)] string Name,
    [Range(0, 1_000_000_000)] decimal PricePerNight,
    [Range(1, 20)] int Capacity,
    [StringLength(500)] string? Description);

public interface IRoomTypeService
{
    Task<IReadOnlyList<RoomTypeDto>> GetAllAsync(CancellationToken ct);
    Task<RoomTypeDto> GetByIdAsync(int id, CancellationToken ct);
    Task<RoomTypeDto> CreateAsync(SaveRoomTypeRequest request, CancellationToken ct);
    Task<RoomTypeDto> UpdateAsync(int id, SaveRoomTypeRequest request, CancellationToken ct);
    Task DeleteAsync(int id, CancellationToken ct);
}

public class RoomTypeService(IApplicationDbContext db) : IRoomTypeService
{
    public async Task<IReadOnlyList<RoomTypeDto>> GetAllAsync(CancellationToken ct) =>
        await db.RoomTypes
            .OrderBy(t => t.PricePerNight)
            .Select(t => new RoomTypeDto(t.Id, t.Name, t.PricePerNight, t.Capacity, t.Description, t.Rooms.Count,
                t.Images.OrderBy(i => i.SortOrder).ThenBy(i => i.Id).Select(i => i.Id).ToList()))
            .ToListAsync(ct);

    public async Task<RoomTypeDto> GetByIdAsync(int id, CancellationToken ct) =>
        await db.RoomTypes
            .Where(t => t.Id == id)
            .Select(t => new RoomTypeDto(t.Id, t.Name, t.PricePerNight, t.Capacity, t.Description, t.Rooms.Count,
                t.Images.OrderBy(i => i.SortOrder).ThenBy(i => i.Id).Select(i => i.Id).ToList()))
            .FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException("loại phòng", id);

    public async Task<RoomTypeDto> CreateAsync(SaveRoomTypeRequest request, CancellationToken ct)
    {
        await EnsureNameIsUniqueAsync(request.Name, null, ct);
        var entity = new RoomType();
        Apply(entity, request);
        db.RoomTypes.Add(entity);
        await db.SaveChangesAsync(ct);
        return await GetByIdAsync(entity.Id, ct);
    }

    public async Task<RoomTypeDto> UpdateAsync(int id, SaveRoomTypeRequest request, CancellationToken ct)
    {
        var entity = await db.RoomTypes.FindAsync([id], ct) ?? throw new NotFoundException("loại phòng", id);
        await EnsureNameIsUniqueAsync(request.Name, id, ct);
        Apply(entity, request);
        await db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var entity = await db.RoomTypes.FindAsync([id], ct) ?? throw new NotFoundException("loại phòng", id);
        if (await db.Rooms.AnyAsync(r => r.RoomTypeId == id, ct))
            throw new ConflictException("Loại phòng đang được gán cho phòng, không thể xóa.");
        db.RoomTypes.Remove(entity);
        await db.SaveChangesAsync(ct);
    }

    private async Task EnsureNameIsUniqueAsync(string name, int? exceptId, CancellationToken ct)
    {
        var trimmed = name.Trim();
        if (await db.RoomTypes.AnyAsync(t => t.Name == trimmed && t.Id != exceptId, ct))
            throw new ConflictException($"Loại phòng \"{trimmed}\" đã tồn tại.");
    }

    private static void Apply(RoomType entity, SaveRoomTypeRequest request)
    {
        entity.Name = request.Name.Trim();
        entity.PricePerNight = request.PricePerNight;
        entity.Capacity = request.Capacity;
        entity.Description = request.Description?.Trim();
    }
}
