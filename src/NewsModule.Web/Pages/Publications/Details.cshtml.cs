using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewsModule.Application.Models;
using NewsModule.Application.Services;

namespace NewsModule.Web.Pages.Publications;

public class DetailsModel : PageModel
{
    private readonly INewsService _news;

    public DetailsModel(INewsService news)
    {
        _news = news;
    }

    public NewsDetailsDto? Item { get; private set; }

    public async Task<IActionResult> OnGetAsync(string slug, CancellationToken ct)
    {
        // Редактори бачать і чернетки/архів (без збільшення лічильника переглядів).
        var isEditor = User.CanEdit();
        Item = await _news.GetBySlugAsync(slug, includeHidden: isEditor, countView: !isEditor, ct);
        return Item is null ? NotFound() : Page();
    }
}
