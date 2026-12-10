namespace HotelDesk.Application.Common;

/// <summary>Ảnh đọc từ database để trả về trình duyệt.</summary>
public record ImageFile(byte[] Data, string ContentType);

/// <summary>Kiểm tra file ảnh tải lên, dùng chung cho ảnh CCCD và ảnh hạng phòng.</summary>
public static class ImageFiles
{
    public const int MaxBytes = 5 * 1024 * 1024;

    /// <summary>Nhận diện ảnh qua chữ ký đầu file (magic bytes), không tin đuôi tên hay Content-Type trình duyệt gửi.</summary>
    public static string? DetectType(ReadOnlySpan<byte> data)
    {
        if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF) return "image/jpeg";
        if (data.Length >= 8 && data[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return "image/png";
        if (data.Length >= 12 && data[..4].SequenceEqual("RIFF"u8) && data[8..12].SequenceEqual("WEBP"u8)) return "image/webp";
        return null;
    }

    /// <summary>Kiểm tra kích thước và định dạng; trả về Content-Type, sai thì ném DomainException (HTTP 400).</summary>
    public static string Validate(byte[] data)
    {
        if (data.Length == 0) throw new Domain.Common.DomainException("File ảnh trống.");
        if (data.Length > MaxBytes) throw new Domain.Common.DomainException($"Ảnh quá lớn, tối đa {MaxBytes / 1024 / 1024} MB.");
        return DetectType(data) ?? throw new Domain.Common.DomainException("Chỉ nhận ảnh JPEG, PNG hoặc WebP.");
    }
}
