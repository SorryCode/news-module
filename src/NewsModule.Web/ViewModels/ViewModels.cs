using NewsModule.Application.Models;
using NewsModule.Domain.Entities;

namespace NewsModule.Web.ViewModels;

public sealed record PagerViewModel(
    string PagePath,
    int Page,
    int TotalPages,
    string? Q,
    int? Category,
    NewsStatus? Status,
    bool Trash);

public sealed class NewsFormViewModel
{
    public NewsInput Input { get; init; } = new();

    public IReadOnlyList<CategoryDto> Categories { get; init; } = Array.Empty<CategoryDto>();

    public string SubmitText { get; init; } = "Зберегти";
}
