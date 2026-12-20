namespace NewsModule.Domain.Entities;

/// <summary>Новина (публікація).</summary>
public class News
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    /// <summary>ЧПУ-адреса, унікальна.</summary>
    public string Slug { get; set; } = string.Empty;

    public string Summary { get; set; } = string.Empty;

    /// <summary>Основний текст (HTML, вже очищений від небезпечних тегів).</summary>
    public string Content { get; set; } = string.Empty;

    public int CategoryId { get; set; }

    public Category? Category { get; set; }

    /// <summary>Ім'я файлу обкладинки у сховищі зображень (без шляху).</summary>
    public string? CoverImageFile { get; set; }

    public NewsStatus Status { get; set; } = NewsStatus.Draft;

    /// <summary>Дата публікації (UTC). Якщо в майбутньому — публікація відкладена.</summary>
    public DateTime? PublishedAtUtc { get; set; }

    public int ViewCount { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public string CreatedById { get; set; } = string.Empty;

    public string CreatedByName { get; set; } = string.Empty;

    public DateTime? UpdatedAtUtc { get; set; }

    public string? UpdatedById { get; set; }

    public string? UpdatedByName { get; set; }

    /// <summary>М'яке видалення.</summary>
    public bool IsDeleted { get; set; }

    public DateTime? DeletedAtUtc { get; set; }

    public string? DeletedByName { get; set; }

    /// <summary>Чи бачать новину анонімні відвідувачі у вказаний момент часу.</summary>
    public bool IsVisibleToPublic(DateTime nowUtc) =>
        !IsDeleted
        && Status == NewsStatus.Published
        && PublishedAtUtc.HasValue
        && PublishedAtUtc.Value <= nowUtc;

    /// <summary>Опубліковано, але дата публікації ще не настала (відкладена публікація).</summary>
    public bool IsScheduled(DateTime nowUtc) =>
        Status == NewsStatus.Published
        && PublishedAtUtc.HasValue
        && PublishedAtUtc.Value > nowUtc;
}
