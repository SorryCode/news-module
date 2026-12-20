using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewsModule.Application.Abstractions;
using NewsModule.Application.Models;
using NewsModule.Application.Services;

namespace NewsModule.Web.Pages.Editor;

public class CreateModel : PageModel
{
    private readonly INewsService _news;

    public CreateModel(INewsService news)
    {
        _news = news;
    }

    [BindProperty]
    public NewsInput Input { get; set; } = new();

    [BindProperty]
    public IFormFile? Cover { get; set; }

    public IReadOnlyList<CategoryDto> Categories { get; private set; } = Array.Empty<CategoryDto>();

    public async Task OnGetAsync(CancellationToken ct)
    {
        Categories = await _news.GetCategoriesAsync(ct);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        Categories = await _news.GetCategoriesAsync(ct);
        if (!ModelState.IsValid)
        {
            return Page();
        }

        Stream? stream = null;
        try
        {
            ImageUpload? upload = null;
            if (Cover is { Length: > 0 })
            {
                stream = Cover.OpenReadStream();
                upload = new ImageUpload(stream, Cover.FileName, Cover.Length);
            }

            await _news.CreateAsync(Input, upload, User.ToUserInfo(), ct);
            TempData["Message"] = "Новину створено.";
            return RedirectToPage("Index");
        }
        catch (ImageValidationException ex)
        {
            ModelState.AddModelError("Cover", ex.Message);
            return Page();
        }
        finally
        {
            if (stream is not null)
            {
                await stream.DisposeAsync();
            }
        }
    }
}
