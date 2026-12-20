using System.Text.RegularExpressions;

namespace NewsModule.E2E;

/// <summary>
/// Наскрізні тести. Потрібен запущений застосунок (за замовчуванням http://localhost:8080)
/// із обліковим записом редактора, створеним сідером.
/// Змінні середовища: BASE_URL, E2E_EDITOR_EMAIL, E2E_EDITOR_PASSWORD.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public class EditorFlowTests : PageTest
{
    private static string BaseUrl => Environment.GetEnvironmentVariable("BASE_URL") ?? "http://localhost:8080";

    private static string EditorEmail =>
        Environment.GetEnvironmentVariable("E2E_EDITOR_EMAIL")
        ?? throw new InvalidOperationException("Не задано змінну середовища E2E_EDITOR_EMAIL.");

    private static string EditorPassword =>
        Environment.GetEnvironmentVariable("E2E_EDITOR_PASSWORD")
        ?? throw new InvalidOperationException("Не задано змінну середовища E2E_EDITOR_PASSWORD.");

    public override BrowserNewContextOptions ContextOptions() => new()
    {
        BaseURL = BaseUrl,
        IgnoreHTTPSErrors = true,
        Locale = "uk-UA",
    };

    private async Task LoginAsync()
    {
        await Page.GotoAsync("/Account/Login");
        await Page.FillAsync("#Input_Email", EditorEmail);
        await Page.FillAsync("#Input_Password", EditorPassword);
        await Page.ClickAsync("button[type=submit]");
        await Expect(Page).ToHaveURLAsync(new Regex("/Editor"));
    }

    private async Task SetContentAsync(string html)
    {
        // Якщо TinyMCE завантажився — задаємо вміст через редактор, інакше — через звичайне поле.
        await Page.EvaluateAsync(
            @"(html) => {
                const editor = window.tinymce && window.tinymce.get('Input_Content');
                if (editor) { editor.setContent(html); editor.save(); }
                else { document.getElementById('Input_Content').value = html; }
            }",
            html);
    }

    [Test]
    public async Task Editor_CanCreateEditArchiveAndDeleteNews()
    {
        var title = $"E2E новина {Guid.NewGuid():N}";
        var editedTitle = title + " (ред.)";

        await LoginAsync();

        // 1. Створення та публікація
        await Page.GotoAsync("/Editor/Create");
        await Page.FillAsync("#Input_Title", title);
        await Page.FillAsync("#Input_Summary", "Короткий опис для наскрізного тесту");
        await SetContentAsync("<p>Основний <strong>текст</strong> новини</p>");
        await Page.SelectOptionAsync("#Input_CategoryId", new SelectOptionValue { Index = 1 });
        await Page.SelectOptionAsync("#Input_Status", new[] { "1" }); // Опубліковано
        await Page.ClickAsync("button[type=submit]:has-text('Створити')");

        await Expect(Page).ToHaveURLAsync(new Regex("/Editor/?$"));
        var row = Page.Locator("tr", new PageLocatorOptions { HasText = title });
        await Expect(row).ToBeVisibleAsync();
        await Expect(row).ToContainTextAsync("Опубліковано");

        // 2. Новина з'явилась у публічній стрічці
        await Page.GotoAsync("/?q=" + Uri.EscapeDataString(title));
        await Expect(Page.GetByText(title)).ToBeVisibleAsync();

        // 3. Редагування
        await Page.GotoAsync("/Editor");
        await Page.Locator("tr", new PageLocatorOptions { HasText = title })
            .GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = "Редагувати" })
            .ClickAsync();
        await Page.FillAsync("#Input_Title", editedTitle);
        await Page.ClickAsync("button[type=submit]:has-text('Зберегти')");
        await Expect(Page.Locator("tr", new PageLocatorOptions { HasText = editedTitle })).ToBeVisibleAsync();

        // 4. Архівація: зникає з публічної стрічки
        await Page.Locator("tr", new PageLocatorOptions { HasText = editedTitle })
            .GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "В архів" })
            .ClickAsync();
        await Expect(Page.Locator("tr", new PageLocatorOptions { HasText = editedTitle })).ToContainTextAsync("В архіві");

        await Page.GotoAsync("/?q=" + Uri.EscapeDataString(title));
        await Expect(Page.GetByText("Новин не знайдено.")).ToBeVisibleAsync();

        // 5. М'яке видалення з підтвердженням
        await Page.GotoAsync("/Editor");
        Page.Dialog += (_, dialog) => dialog.AcceptAsync();
        await Page.Locator("tr", new PageLocatorOptions { HasText = editedTitle })
            .GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Видалити" })
            .ClickAsync();
        await Expect(Page.Locator("tr", new PageLocatorOptions { HasText = editedTitle })).ToHaveCountAsync(0);
    }

    [TestCase("/Editor")]
    [TestCase("/Editor/Create")]
    public async Task Anonymous_IsRedirectedToLogin_WhenOpeningEditorPages(string path)
    {
        await Page.GotoAsync(path);

        await Expect(Page).ToHaveURLAsync(new Regex("/Account/Login"));
        await Expect(Page.Locator("#Input_Password")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Anonymous_CannotSeeEditorControlsOnPublicFeed()
    {
        await Page.GotoAsync("/");

        await Expect(Page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = "Редактор", Exact = true })).ToHaveCountAsync(0);
        await Expect(Page.GetByText("Додати новину")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task Anonymous_PostToEditorEndpoint_DoesNotChangeData()
    {
        // Прямий POST без автентифікації й anti-forgery токена має відхилятися.
        var response = await Page.APIRequest.PostAsync("/Editor?handler=Delete&id=1", new APIRequestContextOptions { MaxRedirects = 0 });

        Assert.That(response.Status, Is.Not.EqualTo(200));
    }

    [Test]
    public async Task PublicFeed_IsRenderedWithoutHorizontalScroll_OnMobileWidth()
    {
        await Page.SetViewportSizeAsync(360, 740);
        await Page.GotoAsync("/");

        var overflow = await Page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > document.documentElement.clientWidth");
        Assert.That(overflow, Is.False, "на ширині 360 px не повинно бути горизонтальної прокрутки");
    }
}
