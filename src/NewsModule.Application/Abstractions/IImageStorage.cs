namespace NewsModule.Application.Abstractions;

/// <summary>Сховище зображень-обкладинок.</summary>
public interface IImageStorage
{
    /// <summary>
    /// Перевіряє, обробляє та зберігає зображення. Повертає ім'я збереженого файлу.
    /// </summary>
    /// <exception cref="ImageValidationException">Файл не пройшов перевірку.</exception>
    Task<string> SaveCoverAsync(Stream content, long length, CancellationToken ct = default);

    /// <summary>Видаляє раніше збережений файл (якщо існує).</summary>
    Task DeleteAsync(string fileName, CancellationToken ct = default);
}

/// <summary>Помилка перевірки завантаженого зображення.</summary>
public sealed class ImageValidationException : Exception
{
    public ImageValidationException(string message) : base(message)
    {
    }
}
