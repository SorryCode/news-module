using Microsoft.EntityFrameworkCore;
using NewsModule.Application.Abstractions;
using NewsModule.Application.Models;
using NewsModule.Domain.Entities;

namespace NewsModule.Infrastructure.Persistence;

public sealed class NewsRepository : INewsRepository
{
    private readonly NewsDbContext _db;

    public NewsRepository(NewsDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<NewsListItemDto>> SearchAsync(NewsQuery q, CancellationToken ct = default)
    {
        IQueryable<News> query = q.Scope == NewsScope.Trash
            ? _db.News.IgnoreQueryFilters().Where(n => n.IsDeleted)
            : _db.News;

        query = query.AsNoTracking();

        var now = q.NowUtc;
        if (q.Scope == NewsScope.Public)
        {
            query = query.Where(n =>
                n.Status == NewsStatus.Published
                && n.PublishedAtUtc != null
                && n.PublishedAtUtc <= now);
        }
        else if (q.Status.HasValue)
        {
            var status = q.Status.Value;
            query = query.Where(n => n.Status == status);
        }

        if (q.CategoryId.HasValue)
        {
            var categoryId = q.CategoryId.Value;
            query = query.Where(n => n.CategoryId == categoryId);
        }

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim().ToLower();
            query = query.Where(n => n.Title.ToLower().Contains(term));
        }

        var total = await query.CountAsync(ct);

        query = q.Scope switch
        {
            NewsScope.Public => query.OrderByDescending(n => n.PublishedAtUtc).ThenByDescending(n => n.Id),
            NewsScope.Trash => query.OrderByDescending(n => n.DeletedAtUtc).ThenByDescending(n => n.Id),
            _ => query.OrderByDescending(n => n.UpdatedAtUtc ?? n.CreatedAtUtc).ThenByDescending(n => n.Id),
        };

        var page = Math.Max(1, q.Page);
        var size = Math.Clamp(q.PageSize, 1, 100);

        var items = await query
            .Skip((page - 1) * size)
            .Take(size)
            .Select(n => new NewsListItemDto
            {
                Id = n.Id,
                Title = n.Title,
                Slug = n.Slug,
                Summary = n.Summary,
                CategoryId = n.CategoryId,
                CategoryName = n.Category!.Name,
                CoverImageFile = n.CoverImageFile,
                Status = n.Status,
                PublishedAtUtc = n.PublishedAtUtc,
                ViewCount = n.ViewCount,
                UpdatedAtUtc = n.UpdatedAtUtc,
                UpdatedByName = n.UpdatedByName,
                CreatedAtUtc = n.CreatedAtUtc,
                IsDeleted = n.IsDeleted,
                IsScheduled = n.Status == NewsStatus.Published
                    && n.PublishedAtUtc != null
                    && n.PublishedAtUtc > now,
            })
            .ToListAsync(ct);

        return new PagedResult<NewsListItemDto>(items, total, page, size);
    }

    public Task<News?> GetBySlugAsync(string slug, CancellationToken ct = default) =>
        _db.News.AsNoTracking().Include(n => n.Category).FirstOrDefaultAsync(n => n.Slug == slug, ct);

    public Task<News?> GetByIdAsync(int id, bool includeDeleted, CancellationToken ct = default)
    {
        IQueryable<News> query = includeDeleted ? _db.News.IgnoreQueryFilters() : _db.News;
        return query.Include(n => n.Category).FirstOrDefaultAsync(n => n.Id == id, ct);
    }

    public Task<bool> SlugExistsAsync(string slug, int? excludeId, CancellationToken ct = default) =>
        _db.News.IgnoreQueryFilters().AnyAsync(n => n.Slug == slug && (excludeId == null || n.Id != excludeId), ct);

    public async Task AddAsync(News news, CancellationToken ct = default) =>
        await _db.News.AddAsync(news, ct);

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);

    public Task IncrementViewsAsync(int id, CancellationToken ct = default) =>
        _db.News
            .Where(n => n.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.ViewCount, n => n.ViewCount + 1), ct);

    public Task<int> CountPublishedAsync(DateTime nowUtc, CancellationToken ct = default) =>
        _db.News.CountAsync(
            n => n.Status == NewsStatus.Published && n.PublishedAtUtc != null && n.PublishedAtUtc <= nowUtc,
            ct);

    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct = default) =>
        await _db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Slug))
            .ToListAsync(ct);
}
