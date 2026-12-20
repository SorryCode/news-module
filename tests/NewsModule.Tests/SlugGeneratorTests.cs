using NewsModule.Application.Services;

namespace NewsModule.Tests;

public class SlugGeneratorTests
{
    [TestCase("Привіт, світе!", "pryvit-svite")]
    [TestCase("Щука та їжак", "shchuka-ta-yizhak")]
    [TestCase("  Акція   -50%  ", "aktsiya-50")]
    [TestCase("Новий сайт: п'ять причин", "novyy-sayt-pyat-prychyn")]
    [TestCase("Hello, World 2026", "hello-world-2026")]
    [TestCase("Ґанок і Європа", "ganok-i-yevropa")]
    public void Generate_TransliteratesAndNormalizes(string title, string expected)
    {
        Assert.That(SlugGenerator.Generate(title), Is.EqualTo(expected));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("!!!???")]
    public void Generate_EmptyOrSymbolsOnly_FallsBackToNews(string? title)
    {
        Assert.That(SlugGenerator.Generate(title), Is.EqualTo("news"));
    }

    [Test]
    public void Generate_LongTitle_IsTruncatedWithoutTrailingDash()
    {
        var title = string.Join(" ", Enumerable.Repeat("слово", 40));

        var slug = SlugGenerator.Generate(title, maxLength: 30);

        Assert.That(slug.Length, Is.LessThanOrEqualTo(30));
        Assert.That(slug, Does.Not.EndWith("-"));
    }
}
