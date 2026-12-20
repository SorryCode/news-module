using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewsModule.Application.Models;
using NewsModule.Application.Services;

namespace NewsModule.Web.Pages;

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
    public int? Category { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    public PagedResult<NewsListItemDto> Result { get; private set; } = PagedResult<NewsListItemDto>.Empty;

    public IReadOnlyList<CategoryDto> Categories { get; private set; } = Array.Empty<CategoryDto>();

    public async Task OnGetAsync(CancellationToken ct)
    {
        Categories = await _news.GetCategoriesAsync(ct);
        Result = await _news.GetPublicFeedAsync(P, Category, Q, ct);
    }
}
