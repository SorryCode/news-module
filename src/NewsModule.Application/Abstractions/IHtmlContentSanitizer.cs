namespace NewsModule.Application.Abstractions;

/// <summary>Очищення HTML від небезпечних тегів і атрибутів (захист від XSS).</summary>
public interface IHtmlContentSanitizer
{
    string Sanitize(string html);
}
