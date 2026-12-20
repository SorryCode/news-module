namespace NewsModule.Infrastructure.Storage;

/// <summary>Визначення формату зображення за сигнатурою (магічними байтами), а не за розширенням.</summary>
public static class ImageSignature
{
    /// <returns><c>"jpeg"</c>, <c>"png"</c>, <c>"webp"</c> або <c>null</c>, якщо формат не дозволений.</returns>
    public static string? Detect(ReadOnlySpan<byte> data)
    {
        if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
        {
            return "jpeg";
        }

        if (data.Length >= 8
            && data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47
            && data[4] == 0x0D && data[5] == 0x0A && data[6] == 0x1A && data[7] == 0x0A)
        {
            return "png";
        }

        if (data.Length >= 12 && data[..4].SequenceEqual("RIFF"u8) && data[8..12].SequenceEqual("WEBP"u8))
        {
            return "webp";
        }

        return null;
    }
}
