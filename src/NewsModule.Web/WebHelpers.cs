using System.Security.Claims;
using NewsModule.Application.Abstractions;
using NewsModule.Application.Models;
using NewsModule.Domain.Entities;

namespace NewsModule.Web;

public static class WebHelpers
{
    public static UserInfo ToUserInfo(this ClaimsPrincipal user) =>
        new(user.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown", user.Identity?.Name ?? "unknown");

    public static bool CanEdit(this ClaimsPrincipal user) =>
        user.IsInRole("Editor") || user.IsInRole("Admin");

    public static string StatusLabel(NewsStatus status) => status switch
    {
        NewsStatus.Draft => "Чернетка",
        NewsStatus.Published => "Опубліковано",
        NewsStatus.Archived => "В архіві",
        _ => status.ToString(),
    };

    public static string StatusBadge(NewsStatus status) => status switch
    {
        NewsStatus.Draft => "text-bg-secondary",
        NewsStatus.Published => "text-bg-success",
        NewsStatus.Archived => "text-bg-dark",
        _ => "text-bg-light",
    };

    public static string FormatDate(DateTime? utc, IClock clock, bool withTime = false)
    {
        if (!utc.HasValue)
        {
            return "—";
        }

        var local = clock.ToLocal(utc.Value);
        return local.ToString(withTime ? "dd.MM.yyyy HH:mm" : "dd.MM.yyyy");
    }

    public static string CoverUrl(string fileName) => "/uploads/" + Uri.EscapeDataString(fileName);
}
