using AngleSharp.Dom;
using Ganss.Xss;
using NewsModule.Application.Abstractions;

namespace NewsModule.Infrastructure.Security;

/// <summary>
/// Білий список тегів і атрибутів для тексту новини. Усе інше (script, iframe, обробники подій,
/// javascript:-посилання, style тощо) видаляється.
/// </summary>
public sealed class HtmlContentSanitizer : IHtmlContentSanitizer
{
    private static readonly string[] Tags =
    {
        "p", "br", "strong", "b", "em", "i", "u", "ul", "ol", "li", "a",
        "h2", "h3", "h4", "blockquote", "hr",
    };

    public string Sanitize(string html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return string.Empty;
        }

        // Екземпляр створюється на кожен виклик: збереження новин — рідкісна операція,
        // а так уникаємо проблем із потокобезпечністю налаштувань.
        var sanitizer = new HtmlSanitizer();
        sanitizer.AllowedTags.Clear();
        foreach (var tag in Tags)
        {
            sanitizer.AllowedTags.Add(tag);
        }

        sanitizer.AllowedAttributes.Clear();
        sanitizer.AllowedAttributes.Add("href");
        sanitizer.AllowedAttributes.Add("title");

        sanitizer.AllowedSchemes.Clear();
        sanitizer.AllowedSchemes.Add("http");
        sanitizer.AllowedSchemes.Add("https");
        sanitizer.AllowedSchemes.Add("mailto");

        sanitizer.PostProcessNode += (_, e) =>
        {
            if (e.Node is IElement element && element.LocalName == "a")
            {
                element.SetAttribute("rel", "noopener noreferrer nofollow");
            }
        };

        return sanitizer.Sanitize(html);
    }
}
