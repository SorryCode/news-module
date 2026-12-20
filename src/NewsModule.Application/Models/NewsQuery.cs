using NewsModule.Domain.Entities;

namespace NewsModule.Application.Models;

public enum NewsScope
{
    /// <summary>Публічна стрічка: лише опубліковані, дата публікації настала.</summary>
    Public,

    /// <summary>Список редактора: усі статуси, крім видалених.</summary>
    Editor,

    /// <summary>Кошик: м'яко видалені новини.</summary>
    Trash,
}

public sealed class NewsQuery
{
    public NewsScope Scope { get; set; } = NewsScope.Public;

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public int? CategoryId { get; set; }

    public string? Search { get; set; }

    /// <summary>Фільтр за статусом (лише для списку редактора).</summary>
    public NewsStatus? Status { get; set; }

    public DateTime NowUtc { get; set; } = DateTime.UtcNow;
}
