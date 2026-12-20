using NewsModule.Domain.Entities;

namespace NewsModule.Application.Models;

public sealed record CategoryDto(int Id, string Name, string Slug);

/// <summary>Картка новини у списках.</summary>
public sealed class NewsListItemDto
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string Summary { get; set; } = string.Empty;

    public int CategoryId { get; set; }

    public string CategoryName { get; set; } = string.Empty;

    public string? CoverImageFile { get; set; }

    public NewsStatus Status { get; set; }

    public DateTime? PublishedAtUtc { get; set; }

    public int ViewCount { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public string? UpdatedByName { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public bool IsScheduled { get; set; }

    public bool IsDeleted { get; set; }
}

/// <summary>Повна новина для сторінки перегляду.</summary>
public sealed class NewsDetailsDto
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string Summary { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string CategoryName { get; set; } = string.Empty;

    public string? CoverImageFile { get; set; }

    public NewsStatus Status { get; set; }

    public DateTime? PublishedAtUtc { get; set; }

    public int ViewCount { get; set; }

    /// <summary>Новина ще не видима публічно (чернетка, архів або відкладена публікація).</summary>
    public bool IsHiddenFromPublic { get; set; }
}

/// <summary>Користувач, що виконує дію (для аудиту).</summary>
public sealed record UserInfo(string Id, string Name);

/// <summary>Завантажений файл обкладинки.</summary>
public sealed record ImageUpload(Stream Content, string FileName, long Length);
