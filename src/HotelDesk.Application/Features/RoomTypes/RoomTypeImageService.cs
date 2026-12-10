using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using HotelDesk.Application.Abstractions;
using HotelDesk.Application.Common;
using HotelDesk.Domain.Common;
using HotelDesk.Domain.Entities;

namespace HotelDesk.Application.Features.RoomTypes;

public record ReorderRoomTypeImagesRequest([Required] IReadOnlyList<int> ImageIds);

public interface IRoomTypeImageService
{
    /// <summary>Id ảnh theo thứ tự hiển thị; phần tử đầu là ảnh bìa.</summary>
    Task<IReadOnlyList<int>> GetIdsAsync(int roomTypeId, CancellationToken ct);
    Task<ImageFile> GetAsync(int imageId, CancellationToken ct);
    Task<IReadOnlyList<int>> AddAsync(int roomTypeId, byte[] data, CancellationToken ct);
    Task<IReadOnlyList<int>> DeleteAsync(int roomTypeId, int imageId, CancellationToken ct);
    Task<IReadOnlyList<int>> ReorderAsync(int roomTypeId, IReadOnlyList<int> imageIds, CancellationToken ct);
}

/// <summary>Ảnh giới thiệu hạng phòng (tối đa MaxImages ảnh mỗi hạng). Thứ tự quyết định ảnh bìa.</summary>
public class RoomTypeImageService(IApplicationDbContext db) : IRoomTypeImageService
{
    public const int MaxImages = 8;

    public async Task<IReadOnlyList<int>> GetIdsAsync(int roomTypeId, CancellationToken ct)
    {
        await EnsureRoomTypeAsync(roomTypeId, ct);
        return await db.RoomTypeImages.AsNoTracking()
            .Where(i => i.RoomTypeId == roomTypeId)
            .OrderBy(i => i.SortOrder).ThenBy(i => i.Id)
            .Select(i => i.Id)
            .ToListAsync(ct);
    }

    public async Task<ImageFile> GetAsync(int imageId, CancellationToken ct) =>
        await db.RoomTypeImages.AsNoTracking()
            .Where(i => i.Id == imageId)
            .Select(i => new ImageFile(i.Data, i.ContentType))
            .FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException("ảnh hạng phòng", imageId);

    public async Task<IReadOnlyList<int>> AddAsync(int roomTypeId, byte[] data, CancellationToken ct)
    {
        var contentType = ImageFiles.Validate(data);
        await EnsureRoomTypeAsync(roomTypeId, ct);
        var orders = await db.RoomTypeImages.Where(i => i.RoomTypeId == roomTypeId).Select(i => i.SortOrder).ToListAsync(ct);
        if (orders.Count >= MaxImages) throw new DomainException($"Mỗi hạng phòng tối đa {MaxImages} ảnh. Hãy xóa bớt ảnh cũ.");

        db.RoomTypeImages.Add(new RoomTypeImage
        {
            RoomTypeId = roomTypeId,
            SortOrder = orders.Count == 0 ? 0 : orders.Max() + 1,
            ContentType = contentType,
            Data = data
        });
        await db.SaveChangesAsync(ct);
        return await GetIdsAsync(roomTypeId, ct);
    }

    public async Task<IReadOnlyList<int>> DeleteAsync(int roomTypeId, int imageId, CancellationToken ct)
    {
        var deleted = await db.RoomTypeImages.Where(i => i.Id == imageId && i.RoomTypeId == roomTypeId).ExecuteDeleteAsync(ct);
        if (deleted == 0) throw new NotFoundException("ảnh hạng phòng", imageId);
        return await GetIdsAsync(roomTypeId, ct);
    }

    /// <summary>Đặt lại thứ tự: danh sách phải gồm đúng các ảnh hiện có của hạng phòng, ảnh đầu thành ảnh bìa.</summary>
    public async Task<IReadOnlyList<int>> ReorderAsync(int roomTypeId, IReadOnlyList<int> imageIds, CancellationToken ct)
    {
        await EnsureRoomTypeAsync(roomTypeId, ct);
        var images = await db.RoomTypeImages.Where(i => i.RoomTypeId == roomTypeId).ToListAsync(ct);
        if (imageIds.Count != images.Count || !images.All(i => imageIds.Contains(i.Id)))
            throw new ConflictException("Danh sách ảnh đã thay đổi, hãy tải lại trang rồi sắp xếp lại.");

        foreach (var image in images) image.SortOrder = imageIds.ToList().IndexOf(image.Id);
        await db.SaveChangesAsync(ct);
        return await GetIdsAsync(roomTypeId, ct);
    }

    private async Task EnsureRoomTypeAsync(int roomTypeId, CancellationToken ct)
    {
        if (!await db.RoomTypes.AnyAsync(t => t.Id == roomTypeId, ct))
            throw new NotFoundException("loại phòng", roomTypeId);
    }
}
