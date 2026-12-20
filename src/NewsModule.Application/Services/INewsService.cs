using NewsModule.Application.Models;
using NewsModule.Domain.Entities;

namespace NewsModule.Application.Services;

public interface INewsService
{
    // ----- публічна частина -----
    Task<PagedResult<NewsListItemDto>> GetPublicFeedAsync(int page, int? categoryId, string? search, CancellationToken ct = default);

    /// <param name="includeHidden">Показувати чернетки/архів/заплановані (для редакторів).</param>
    /// <param name="countView">Збільшити лічильник переглядів (лише для публічного перегляду).</param>
    Task<NewsDetailsDto?> GetBySlugAsync(string slug, bool includeHidden, bool countView, CancellationToken ct = default);

    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct = default);

    // ----- частина редактора -----
    Task<PagedResult<NewsListItemDto>> GetEditorListAsync(int page, NewsStatus? status, int? categoryId, string? search, bool trash, CancellationToken ct = default);

    Task<NewsInput?> GetForEditAsync(int id, CancellationToken ct = default);

    Task<int> CreateAsync(NewsInput input, ImageUpload? cover, UserInfo user, CancellationToken ct = default);

    Task<bool> UpdateAsync(int id, NewsInput input, ImageUpload? cover, UserInfo user, CancellationToken ct = default);

    Task<bool> ChangeStatusAsync(int id, NewsStatus status, UserInfo user, CancellationToken ct = default);

    /// <summary>М'яке видалення (новина потрапляє до кошика).</summary>
    Task<bool> SoftDeleteAsync(int id, UserInfo user, CancellationToken ct = default);

    /// <summary>Відновлення з кошика (новина повертається як чернетка).</summary>
    Task<bool> RestoreAsync(int id, UserInfo user, CancellationToken ct = default);
}
