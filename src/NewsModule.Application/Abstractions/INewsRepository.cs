using NewsModule.Application.Models;
using NewsModule.Domain.Entities;

namespace NewsModule.Application.Abstractions;

/// <summary>Доступ до даних новин і категорій.</summary>
public interface INewsRepository
{
    Task<PagedResult<NewsListItemDto>> SearchAsync(NewsQuery query, CancellationToken ct = default);

    /// <summary>Знаходить новину за slug (без відстеження змін). Видалені не повертаються.</summary>
    Task<News?> GetBySlugAsync(string slug, CancellationToken ct = default);

    /// <summary>Знаходить новину за ідентифікатором (з відстеженням змін).</summary>
    Task<News?> GetByIdAsync(int id, bool includeDeleted, CancellationToken ct = default);

    Task<bool> SlugExistsAsync(string slug, int? excludeId, CancellationToken ct = default);

    Task AddAsync(News news, CancellationToken ct = default);

    Task SaveChangesAsync(CancellationToken ct = default);

    /// <summary>Атомарно збільшує лічильник переглядів.</summary>
    Task IncrementViewsAsync(int id, CancellationToken ct = default);

    Task<int> CountPublishedAsync(DateTime nowUtc, CancellationToken ct = default);

    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct = default);
}
