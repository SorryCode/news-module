using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewsModule.Application.Abstractions;
using NewsModule.Application.Models;
using NewsModule.Application.Services;

namespace NewsModule.Web.Pages.Editor;

public class EditModel : PageModel
{
    private readonly INewsService _news;

    public EditModel(INewsService news)
    {
        _news = news;
    }

    [BindProperty]
    public NewsInput Input { get; set; } = new();

    [BindProperty]
    public IFormFile? Cover { get; set; }

    public IReadOnlyList<CategoryDto> Categories { get; private set; } = Array.Empty<CategoryDto>();

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
    {
        var input = await _news.GetForEditAsync(id, ct);
        if (input is null)
        {
            return NotFound();
        }

        Input = input;
        Categories = await _news.GetCategoriesAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken ct)
    {
        var existing = await _news.GetForEditAsync(id, ct);
        if (existing is null)
        {
            return NotFound();
        }

        Categories = await _news.GetCategoriesAsync(ct);
        Input.CoverImageFile = existing.CoverImageFile;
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

            var updated = await _news.UpdateAsync(id, Input, upload, User.ToUserInfo(), ct);
            if (!updated)
            {
                return NotFound();
            }

            TempData["Message"] = "Зміни збережено.";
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
