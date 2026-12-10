using Microsoft.AspNetCore.Mvc;
using HotelDesk.Application.Common;
using HotelDesk.Domain.Common;

namespace HotelDesk.Api.Infrastructure;

/// <summary>Đọc ảnh tải lên và trả ảnh về trình duyệt; dùng cho ảnh CCCD và ảnh hạng phòng.</summary>
public static class ImageUpload
{
    /// <summary>Giới hạn body của request tải ảnh: ảnh tối đa 5 MB cộng phần bao của multipart.</summary>
    public const long RequestLimit = ImageFiles.MaxBytes + 64 * 1024;

    public static async Task<byte[]> ReadAsync(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0) throw new DomainException("Chưa chọn ảnh.");
        if (file.Length > ImageFiles.MaxBytes) throw new DomainException("Ảnh quá lớn, tối đa 5 MB.");
        using var buffer = new MemoryStream((int)file.Length);
        await file.CopyToAsync(buffer, ct);
        return buffer.ToArray();
    }

    /// <summary>Ảnh riêng tư (CCCD): không cho lưu cache, vì máy ở quầy lễ tân có thể dùng chung.</summary>
    public static FileContentResult ToPrivateResult(this ControllerBase controller, ImageFile image)
    {
        controller.Response.Headers.CacheControl = "no-store, private";
        controller.Response.Headers["X-Content-Type-Options"] = "nosniff";
        return controller.File(image.Data, image.ContentType);
    }

    /// <summary>Ảnh công khai (hạng phòng): nội dung của một Id không bao giờ đổi, nên cho trình duyệt lưu cache lâu.</summary>
    public static FileContentResult ToPublicResult(this ControllerBase controller, ImageFile image)
    {
        controller.Response.Headers.CacheControl = "public, max-age=2592000, immutable";
        controller.Response.Headers["X-Content-Type-Options"] = "nosniff";
        return controller.File(image.Data, image.ContentType);
    }
}
