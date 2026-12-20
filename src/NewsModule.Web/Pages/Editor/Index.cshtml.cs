using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewsModule.Application.Models;
using NewsModule.Application.Services;
using NewsModule.Domain.Entities;

namespace NewsModule.Web.Pages.Editor;

public class IndexModel : PageModel
{
    private readonly INewsService _news;

    public IndexModel(INewsService news)
    {
        _news = news;
    }

    [BindProperty(SupportsGet = true)]
    public int P { get; set; } = 1;

    [BindProperty(SupportsGet = true)]
    public NewsStatus? Status { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? Category { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    [BindProperty(SupportsGet = true)]
    public bool Trash { get; set; }

    public PagedResult<NewsListItemDto> Result { get; private set; } = PagedResult<NewsListItemDto>.Empty;

    public IReadOnlyList<CategoryDto> Categories { get; private set; } = Array.Empty<CategoryDto>();

    public async Task OnGetAsync(CancellationToken ct)
    {
        await LoadAsync(ct);
    }

    public async Task<IActionResult> OnPostSetStatusAsync(int id, NewsStatus newStatus, CancellationToken ct)
    {
        var ok = await _news.ChangeStatusAsync(id, newStatus, User.ToUserInfo(), ct);
        TempData[ok ? "Message" : "Error"] = ok ? "Статус новини змінено." : "Новину не знайдено.";
        return RedirectBack();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken ct)
    {
        var ok = await _news.SoftDeleteAsync(id, User.ToUserInfo(), ct);
        TempData[ok ? "Message" : "Error"] = ok ? "Новину переміщено до кошика." : "Новину не знайдено.";
        return RedirectBack();
    }

    public async Task<IActionResult> OnPostRestoreAsync(int id, CancellationToken ct)
    {
        var ok = await _news.RestoreAsync(id, User.ToUserInfo(), ct);
        TempData[ok ? "Message" : "Error"] = ok ? "Новину відновлено як чернетку." : "Новину не знайдено в кошику.";
        return RedirectBack();
    }

    /// <summary>Значення маршруту для форм дій: ідентифікатор + поточні фільтри списку.</summary>
    public Dictionary<string, string> RouteFor(int id, NewsStatus? newStatus = null)
    {
        var data = new Dictionary<string, string> { ["id"] = id.ToString() };
        if (newStatus.HasValue)
        {
            data["newStatus"] = newStatus.Value.ToString();
        }

        if (P > 1)
        {
            data["p"] = P.ToString();
        }

        if (Status.HasValue)
        {
            data["status"] = Status.Value.ToString();
        }

        if (Category.HasValue)
        {
            data["category"] = Category.Value.ToString();
        }

        if (!string.IsNullOrWhiteSpace(Q))
        {
            data["q"] = Q;
        }

        if (Trash)
        {
            data["trash"] = "true";
        }

        return data;
    }

    private IActionResult RedirectBack() =>
        RedirectToPage(new
        {
            p = P > 1 ? P : (int?)null,
            status = Status,
            category = Category,
            q = string.IsNullOrWhiteSpace(Q) ? null : Q,
            trash = Trash ? "true" : null,
        });

    private async Task LoadAsync(CancellationToken ct)
    {
        Categories = await _news.GetCategoriesAsync(ct);
        Result = await _news.GetEditorListAsync(P, Status, Category, Q, Trash, ct);
    }
}
