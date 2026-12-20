using NewsModule.Application.Abstractions;
using SkiaSharp;

namespace NewsModule.Infrastructure.Storage;

public sealed class StorageOptions
{
    /// <summary>Абсолютний шлях до каталогу із зображеннями (Docker volume).</summary>
    public string UploadsPath { get; set; } = "uploads";

    public long MaxBytes { get; set; } = 5 * 1024 * 1024;

    public int MaxWidth { get; set; } = 1600;

    /// <summary>Захист від «бомб розпакування»: максимум пікселів у зображенні.</summary>
    public long MaxPixels { get; set; } = 40_000_000;
}

/// <summary>
/// Локальне файлове сховище. Перевіряє сигнатуру файлу, розмір і розміри зображення,
/// видаляє метадані, перекодовує у WebP та зберігає під випадковим іменем.
/// </summary>
public sealed class LocalImageStorage : IImageStorage
{
    private readonly StorageOptions _options;

    public LocalImageStorage(StorageOptions options)
    {
        _options = options;
    }

    public async Task<string> SaveCoverAsync(Stream content, long length, CancellationToken ct = default)
    {
        if (length <= 0)
        {
            throw new ImageValidationException("Файл порожній.");
        }

        if (length > _options.MaxBytes)
        {
            throw new ImageValidationException("Розмір зображення перевищує 5 МБ.");
        }

        var bytes = await ReadLimitedAsync(content, _options.MaxBytes, ct);

        if (ImageSignature.Detect(bytes) is null)
        {
            throw new ImageValidationException("Дозволені лише зображення JPG, PNG або WebP.");
        }

        try
        {
            using var codec = SKCodec.Create(new MemoryStream(bytes))
                ?? throw new ImageValidationException("Файл не є коректним зображенням або пошкоджений.");

            if ((long)codec.Info.Width * codec.Info.Height > _options.MaxPixels)
            {
                throw new ImageValidationException("Зображення занадто велике за роздільною здатністю.");
            }

            using var decoded = SKBitmap.Decode(codec)
                ?? throw new ImageValidationException("Файл не є коректним зображенням або пошкоджений.");

            // Враховуємо EXIF-орієнтацію, після перекодування метадані зникають.
            using var oriented = ApplyOrigin(decoded, codec.EncodedOrigin);

            var maxWidth = _options.MaxWidth;
            SKBitmap? resized = null;
            try
            {
                var source = oriented;
                if (oriented.Width > maxWidth)
                {
                    var height = Math.Max(1, (int)Math.Round(oriented.Height * (double)maxWidth / oriented.Width));
                    resized = oriented.Resize(
                        new SKImageInfo(maxWidth, height, SKColorType.Rgba8888, SKAlphaType.Premul),
                        new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
                        ?? throw new ImageValidationException("Не вдалося обробити зображення.");
                    source = resized;
                }

                // Перекодування у WebP прибирає EXIF, ICC, XMP (геолокація, модель камери тощо).
                using var image = SKImage.FromBitmap(source);
                using var data = image.Encode(SKEncodedImageFormat.Webp, 82)
                    ?? throw new ImageValidationException("Не вдалося обробити зображення.");

                Directory.CreateDirectory(_options.UploadsPath);
                var fileName = $"{Guid.NewGuid():N}.webp";
                var fullPath = Path.Combine(_options.UploadsPath, fileName);
                await File.WriteAllBytesAsync(fullPath, data.ToArray(), ct);
                return fileName;
            }
            finally
            {
                resized?.Dispose();
            }
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or InvalidOperationException)
        {
            throw new ImageValidationException("Файл не є коректним зображенням або пошкоджений.");
        }
    }

    private static SKBitmap ApplyOrigin(SKBitmap bitmap, SKEncodedOrigin origin)
    {
        if (origin is SKEncodedOrigin.TopLeft or SKEncodedOrigin.Default)
        {
            return bitmap.Copy();
        }

        float w = bitmap.Width, h = bitmap.Height;
        var swap = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;

        var m = origin switch
        {
            SKEncodedOrigin.TopRight => Matrix(-1, 0, w, 0, 1, 0),
            SKEncodedOrigin.BottomRight => Matrix(-1, 0, w, 0, -1, h),
            SKEncodedOrigin.BottomLeft => Matrix(1, 0, 0, 0, -1, h),
            SKEncodedOrigin.LeftTop => Matrix(0, 1, 0, 1, 0, 0),
            SKEncodedOrigin.RightTop => Matrix(0, -1, h, 1, 0, 0),
            SKEncodedOrigin.RightBottom => Matrix(0, -1, h, -1, 0, w),
            SKEncodedOrigin.LeftBottom => Matrix(0, 1, 0, -1, 0, w),
            _ => SKMatrix.Identity,
        };

        var result = new SKBitmap(swap ? bitmap.Height : bitmap.Width, swap ? bitmap.Width : bitmap.Height);
        using var canvas = new SKCanvas(result);
        canvas.SetMatrix(m);
        canvas.DrawBitmap(bitmap, 0, 0);
        return result;
    }

    private static SKMatrix Matrix(float a, float b, float tx, float c, float d, float ty) =>
        new() { ScaleX = a, SkewX = b, TransX = tx, SkewY = c, ScaleY = d, TransY = ty, Persp0 = 0, Persp1 = 0, Persp2 = 1 };

    public Task DeleteAsync(string fileName, CancellationToken ct = default)
    {
        // Захист від виходу за межі каталогу (path traversal).
        if (!string.IsNullOrEmpty(fileName) && Path.GetFileName(fileName) == fileName)
        {
            var fullPath = Path.Combine(_options.UploadsPath, fileName);
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }

        return Task.CompletedTask;
    }

    private static async Task<byte[]> ReadLimitedAsync(Stream source, long maxBytes, CancellationToken ct)
    {
        using var ms = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = await source.ReadAsync(buffer, ct)) > 0)
        {
            ms.Write(buffer, 0, read);
            if (ms.Length > maxBytes)
            {
                throw new ImageValidationException("Розмір зображення перевищує 5 МБ.");
            }
        }

        return ms.ToArray();
    }
}
