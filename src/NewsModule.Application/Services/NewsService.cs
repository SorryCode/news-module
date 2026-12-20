using Microsoft.Extensions.Logging;
using NewsModule.Application.Abstractions;
using NewsModule.Application.Models;
using NewsModule.Domain.Entities;

namespace NewsModule.Application.Services;

public sealed class NewsService : INewsService
{
    public const int PageSize = 10;

    private readonly INewsRepository _repo;
    private readonly IImageStorage _images;
    private readonly IHtmlContentSanitizer _sanitizer;
    private readonly IClock _clock;
    private readonly ILogger<NewsService> _logger;

    public NewsService(
        INewsRepository repo,
        IImageStorage images,
        IHtmlContentSanitizer sanitizer,
        IClock clock,
        ILogger<NewsService> logger)
    {
        _repo = repo;
        _images = images;
        _sanitizer = sanitizer;
        _clock = clock;
        _logger = logger;
    }

    // ------------------------------------------------------------------
    // Публічна частина
    // ------------------------------------------------------------------

    public Task<PagedResult<NewsListItemDto>> GetPublicFeedAsync(int page, int? categoryId, string? search, CancellationToken ct = default) =>
        _repo.SearchAsync(
            new NewsQuery
            {
                Scope = NewsScope.Public,
                Page = Math.Max(1, page),
                PageSize = PageSize,
                CategoryId = categoryId,
                Search = NormalizeSearch(search),
                NowUtc = _clock.UtcNow,
            },
            ct);

    public async Task<NewsDetailsDto?> GetBySlugAsync(string slug, bool includeHidden, bool countView, CancellationToken ct = default)
    {
        var news = await _repo.GetBySlugAsync(slug, ct);
        if (news is null)
        {
            return null;
        }

        var visible = news.IsVisibleToPublic(_clock.UtcNow);
        if (!visible && !includeHidden)
        {
            return null;
        }

        var views = news.ViewCount;
        if (visible && countView)
        {
            await _repo.IncrementViewsAsync(news.Id, ct);
            views++;
        }

        return new NewsDetailsDto
        {
            Id = news.Id,
            Title = news.Title,
            Slug = news.Slug,
            Summary = news.Summary,
            Content = news.Content,
            CategoryName = news.Category?.Name ?? string.Empty,
            CoverImageFile = news.CoverImageFile,
            Status = news.Status,
            PublishedAtUtc = news.PublishedAtUtc,
            ViewCount = views,
            IsHiddenFromPublic = !visible,
        };
    }

    public Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct = default) =>
        _repo.GetCategoriesAsync(ct);

    // ------------------------------------------------------------------
    // Частина редактора
    // ------------------------------------------------------------------

    public Task<PagedResult<NewsListItemDto>> GetEditorListAsync(int page, NewsStatus? status, int? categoryId, string? search, bool trash, CancellationToken ct = default) =>
        _repo.SearchAsync(
            new NewsQuery
            {
                Scope = trash ? NewsScope.Trash : NewsScope.Editor,
                Page = Math.Max(1, page),
                PageSize = PageSize,
                CategoryId = categoryId,
                Search = NormalizeSearch(search),
                Status = trash ? null : status,
                NowUtc = _clock.UtcNow,
            },
            ct);

    public async Task<NewsInput?> GetForEditAsync(int id, CancellationToken ct = default)
    {
        var news = await _repo.GetByIdAsync(id, includeDeleted: false, ct);
        if (news is null)
        {
            return null;
        }

        return new NewsInput
        {
            Title = news.Title,
            Summary = news.Summary,
            Content = news.Content,
            CategoryId = news.CategoryId,
            Status = news.Status,
            PublishAt = news.PublishedAtUtc.HasValue ? _clock.ToLocal(news.PublishedAtUtc.Value) : null,
            CoverImageFile = news.CoverImageFile,
        };
    }

    public async Task<int> CreateAsync(NewsInput input, ImageUpload? cover, UserInfo user, CancellationToken ct = default)
    {
        var now = _clock.UtcNow;
        var title = input.Title.Trim();

        string? coverFile = null;
        if (cover is not null)
        {
            coverFile = await _images.SaveCoverAsync(cover.Content, cover.Length, ct);
        }

        try
        {
            var news = new News
            {
                Title = title,
                Slug = await GenerateUniqueSlugAsync(title, null, ct),
                Summary = input.Summary.Trim(),
                Content = _sanitizer.Sanitize(input.Content),
                CategoryId = input.CategoryId,
                CoverImageFile = coverFile,
                Status = input.Status,
                CreatedAtUtc = now,
                CreatedById = user.Id,
                CreatedByName = user.Name,
            };

            ApplyPublishDate(news, ToUtcOrNull(input.PublishAt), now);

            await _repo.AddAsync(news, ct);
            await _repo.SaveChangesAsync(ct);

            LogAction("created", news, user);
            if (news.Status == NewsStatus.Published)
            {
                LogAction("published", news, user);
            }

            return news.Id;
        }
        catch
        {
            if (coverFile is not null)
            {
                await _images.DeleteAsync(coverFile, ct);
            }

            throw;
        }
    }

    public async Task<bool> UpdateAsync(int id, NewsInput input, ImageUpload? cover, UserInfo user, CancellationToken ct = default)
    {
        var news = await _repo.GetByIdAsync(id, includeDeleted: false, ct);
        if (news is null)
        {
            return false;
        }

        var now = _clock.UtcNow;
        var title = input.Title.Trim();
        var oldCover = news.CoverImageFile;
        var previousStatus = news.Status;

        string? newCover = null;
        if (cover is not null)
        {
            newCover = await _images.SaveCoverAsync(cover.Content, cover.Length, ct);
        }

        try
        {
            // Slug стабільний після публікації; для чернеток без переглядів він оновлюється разом із заголовком.
            if (!string.Equals(title, news.Title, StringComparison.Ordinal)
                && news.Status == NewsStatus.Draft
                && news.ViewCount == 0)
            {
                news.Slug = await GenerateUniqueSlugAsync(title, news.Id, ct);
            }

            news.Title = title;
            news.Summary = input.Summary.Trim();
            news.Content = _sanitizer.Sanitize(input.Content);
            news.CategoryId = input.CategoryId;
            news.Status = input.Status;
            ApplyPublishDate(news, ToUtcOrNull(input.PublishAt), now);

            if (newCover is not null)
            {
                news.CoverImageFile = newCover;
            }

            news.UpdatedAtUtc = now;
            news.UpdatedById = user.Id;
            news.UpdatedByName = user.Name;

            await _repo.SaveChangesAsync(ct);
        }
        catch
        {
            if (newCover is not null)
            {
                await _images.DeleteAsync(newCover, ct);
            }

            throw;
        }

        if (newCover is not null && oldCover is not null)
        {
            await _images.DeleteAsync(oldCover, ct);
        }

        LogAction("updated", news, user);
        if (previousStatus != news.Status)
        {
            LogAction(StatusAction(news.Status), news, user);
        }

        return true;
    }

    public async Task<bool> ChangeStatusAsync(int id, NewsStatus status, UserInfo user, CancellationToken ct = default)
    {
        var news = await _repo.GetByIdAsync(id, includeDeleted: false, ct);
        if (news is null)
        {
            return false;
        }

        if (news.Status == status)
        {
            return true;
        }

        var now = _clock.UtcNow;
        news.Status = status;
        if (status == NewsStatus.Published)
        {
            news.PublishedAtUtc ??= now;
        }

        news.UpdatedAtUtc = now;
        news.UpdatedById = user.Id;
        news.UpdatedByName = user.Name;

        await _repo.SaveChangesAsync(ct);
        LogAction(StatusAction(status), news, user);
        return true;
    }

    public async Task<bool> SoftDeleteAsync(int id, UserInfo user, CancellationToken ct = default)
    {
        var news = await _repo.GetByIdAsync(id, includeDeleted: false, ct);
        if (news is null)
        {
            return false;
        }

        var now = _clock.UtcNow;
        news.IsDeleted = true;
        news.DeletedAtUtc = now;
        news.DeletedByName = user.Name;
        news.UpdatedAtUtc = now;
        news.UpdatedById = user.Id;
        news.UpdatedByName = user.Name;

        await _repo.SaveChangesAsync(ct);
        LogAction("deleted", news, user);
        return true;
    }

    public async Task<bool> RestoreAsync(int id, UserInfo user, CancellationToken ct = default)
    {
        var news = await _repo.GetByIdAsync(id, includeDeleted: true, ct);
        if (news is null || !news.IsDeleted)
        {
            return false;
        }

        var now = _clock.UtcNow;
        news.IsDeleted = false;
        news.DeletedAtUtc = null;
        news.DeletedByName = null;

        // Безпечніше повертати новину як чернетку, щоб вона не з'явилася на сайті непомітно.
        news.Status = NewsStatus.Draft;
        news.UpdatedAtUtc = now;
        news.UpdatedById = user.Id;
        news.UpdatedByName = user.Name;

        await _repo.SaveChangesAsync(ct);
        LogAction("restored", news, user);
        return true;
    }

    // ------------------------------------------------------------------
    // Допоміжні методи
    // ------------------------------------------------------------------

    private async Task<string> GenerateUniqueSlugAsync(string title, int? excludeId, CancellationToken ct)
    {
        var baseSlug = SlugGenerator.Generate(title);
        var candidate = baseSlug;
        var suffix = 2;
        while (await _repo.SlugExistsAsync(candidate, excludeId, ct))
        {
            candidate = $"{baseSlug}-{suffix++}";
        }

        return candidate;
    }

    private DateTime? ToUtcOrNull(DateTime? local) => local.HasValue ? _clock.ToUtc(local.Value) : null;

    /// <summary>
    /// Дата публікації: явно задана редактором має пріоритет; для опублікованої без дати — «зараз»;
    /// для чернетки без дати — порожньо.
    /// </summary>
    private static void ApplyPublishDate(News news, DateTime? requestedUtc, DateTime nowUtc)
    {
        if (requestedUtc.HasValue)
        {
            news.PublishedAtUtc = requestedUtc;
        }
        else if (news.Status == NewsStatus.Published)
        {
            news.PublishedAtUtc ??= nowUtc;
        }
        else if (news.Status == NewsStatus.Draft)
        {
            news.PublishedAtUtc = null;
        }
    }

    private static string? NormalizeSearch(string? search) =>
        string.IsNullOrWhiteSpace(search) ? null : search.Trim();

    private static string StatusAction(NewsStatus status) => status switch
    {
        NewsStatus.Published => "published",
        NewsStatus.Archived => "archived",
        _ => "unpublished",
    };

    private void LogAction(string action, News news, UserInfo user) =>
        _logger.LogInformation(
            "News {Action}: id={NewsId} slug={Slug} status={Status} user={UserName}",
            action,
            news.Id,
            news.Slug,
            news.Status,
            user.Name);
}
