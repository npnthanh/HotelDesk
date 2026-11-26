using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using HotelDesk.Application.Abstractions;
using HotelDesk.Application.Common;
using HotelDesk.Domain.Entities;

namespace HotelDesk.Application.Features.ServiceItems;

public record ServiceItemDto(int Id, string Name, decimal Price, bool IsActive);

public record SaveServiceItemRequest(
    [Required, StringLength(100)] string Name,
    [Range(0, 100_000_000)] decimal Price,
    bool IsActive = true);

public interface IServiceItemService
{
    Task<IReadOnlyList<ServiceItemDto>> GetAllAsync(bool includeInactive, CancellationToken ct);
    Task<ServiceItemDto> CreateAsync(SaveServiceItemRequest request, CancellationToken ct);
    Task<ServiceItemDto> UpdateAsync(int id, SaveServiceItemRequest request, CancellationToken ct);
}

public class ServiceItemService(IApplicationDbContext db) : IServiceItemService
{
    public async Task<IReadOnlyList<ServiceItemDto>> GetAllAsync(bool includeInactive, CancellationToken ct) =>
        await db.ServiceItems.AsNoTracking()
            .Where(s => includeInactive || s.IsActive)
            .OrderBy(s => s.Name)
            .Select(s => new ServiceItemDto(s.Id, s.Name, s.Price, s.IsActive))
            .ToListAsync(ct);

    public async Task<ServiceItemDto> CreateAsync(SaveServiceItemRequest request, CancellationToken ct)
    {
        await EnsureNameIsUniqueAsync(request.Name, null, ct);
        var item = new ServiceItem { Name = request.Name.Trim(), Price = request.Price, IsActive = request.IsActive };
        db.ServiceItems.Add(item);
        await db.SaveChangesAsync(ct);
        return new ServiceItemDto(item.Id, item.Name, item.Price, item.IsActive);
    }

    /// <summary>
    /// Đổi giá chỉ áp dụng cho lần dùng sau; các lần dùng cũ giữ đơn giá đã lưu.
    /// Ngừng cung cấp bằng IsActive = false thay vì xóa để không mất lịch sử.
    /// </summary>
    public async Task<ServiceItemDto> UpdateAsync(int id, SaveServiceItemRequest request, CancellationToken ct)
    {
        var item = await db.ServiceItems.FindAsync([id], ct) ?? throw new NotFoundException("dịch vụ", id);
        await EnsureNameIsUniqueAsync(request.Name, id, ct);
        item.Name = request.Name.Trim();
        item.Price = request.Price;
        item.IsActive = request.IsActive;
        await db.SaveChangesAsync(ct);
        return new ServiceItemDto(item.Id, item.Name, item.Price, item.IsActive);
    }

    private async Task EnsureNameIsUniqueAsync(string name, int? exceptId, CancellationToken ct)
    {
        var trimmed = name.Trim();
        if (await db.ServiceItems.AnyAsync(s => s.Name == trimmed && s.Id != exceptId, ct))
            throw new ConflictException($"Dịch vụ \"{trimmed}\" đã tồn tại.");
    }
}
