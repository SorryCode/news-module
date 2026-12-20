using System.Text;
using System.Text.RegularExpressions;

namespace NewsModule.Application.Services;

/// <summary>Формування ЧПУ-адреси (slug) із заголовка з транслітерацією української абетки.</summary>
public static class SlugGenerator
{
    private static readonly Dictionary<char, string> Map = new()
    {
        ['а'] = "a",
        ['б'] = "b",
        ['в'] = "v",
        ['г'] = "h",
        ['ґ'] = "g",
        ['д'] = "d",
        ['е'] = "e",
        ['є'] = "ye",
        ['ж'] = "zh",
        ['з'] = "z",
        ['и'] = "y",
        ['і'] = "i",
        ['ї'] = "yi",
        ['й'] = "y",
        ['к'] = "k",
        ['л'] = "l",
        ['м'] = "m",
        ['н'] = "n",
        ['о'] = "o",
        ['п'] = "p",
        ['р'] = "r",
        ['с'] = "s",
        ['т'] = "t",
        ['у'] = "u",
        ['ф'] = "f",
        ['х'] = "kh",
        ['ц'] = "ts",
        ['ч'] = "ch",
        ['ш'] = "sh",
        ['щ'] = "shch",
        ['ь'] = string.Empty,
        ['ю'] = "yu",
        ['я'] = "ya",
        ['ы'] = "y",
        ['э'] = "e",
        ['ё'] = "yo",
        ['ъ'] = string.Empty,
        ['\''] = string.Empty,
        ['’'] = string.Empty,
        ['ʼ'] = string.Empty,
    };

    private static readonly Regex MultiDash = new("-{2,}", RegexOptions.Compiled);

    public static string Generate(string? title, int maxLength = 80)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return "news";
        }

        var sb = new StringBuilder();
        foreach (var ch in title.Trim().ToLowerInvariant())
        {
            if (Map.TryGetValue(ch, out var replacement))
            {
                sb.Append(replacement);
            }
            else if (ch is (>= 'a' and <= 'z') or (>= '0' and <= '9'))
            {
                sb.Append(ch);
            }
            else
            {
                sb.Append('-');
            }
        }

        var slug = MultiDash.Replace(sb.ToString(), "-").Trim('-');
        if (slug.Length > maxLength)
        {
            slug = slug[..maxLength].Trim('-');
        }

        return slug.Length == 0 ? "news" : slug;
    }
}
