using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NewsModule.Application.Models;
using NewsModule.Application.Services;
using NewsModule.Domain.Entities;
using NewsModule.Infrastructure.Persistence;
using NewsModule.Infrastructure.Security;

namespace NewsModule.Tests;

public class NewsServiceTests
{
    private static readonly UserInfo Editor = new("user-1", "editor@test.local");
    private static readonly UserInfo Admin = new("user-2", "admin@test.local");

    private NewsDbContext _db = null!;
    private FakeClock _clock = null!;
    private FakeImageStorage _images = null!;
    private NewsService _service = null!;

    [SetUp]
    public void SetUp()
    {
        var options = new DbContextOptionsBuilder<NewsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _db = new NewsDbContext(options);
        _db.Categories.Add(new Category { Id = 1, Name = "Новини", Slug = "novyny" });
        _db.Categories.Add(new Category { Id = 2, Name = "Акції", Slug = "aktsii" });
        _db.SaveChanges();

        _clock = new FakeClock();
        _images = new FakeImageStorage();
        _service = new NewsService(
            new NewsRepository(_db),
            _images,
            new HtmlContentSanitizer(),
            _clock,
            NullLogger<NewsService>.Instance);
    }

    [TearDown]
    public void TearDown() => _db.Dispose();

    private static NewsInput Input(
        string title,
        NewsStatus status = NewsStatus.Draft,
        DateTime? publishAt = null,
        int categoryId = 1,
        string content = "<p>Текст</p>") => new()
        {
            Title = title,
            Summary = "Короткий опис",
            Content = content,
            CategoryId = categoryId,
            Status = status,
            PublishAt = publishAt,
        };

    private async Task<List<string>> PublicTitlesAsync() =>
        (await _service.GetPublicFeedAsync(1, null, null)).Items.Select(i => i.Title).ToList();

    // ----- Додавання: slug -----

    [Test]
    public async Task Create_GeneratesSlugFromTitle()
    {
        var id = await _service.CreateAsync(Input("Відкриття нового офісу"), null, Editor);

        var news = await _db.News.SingleAsync(n => n.Id == id);
        Assert.That(news.Slug, Is.EqualTo("vidkryttya-novoho-ofisu"));
    }

    [Test]
    public async Task Create_SameTitleTwice_GetsUniqueSlugs()
    {
        var first = await _service.CreateAsync(Input("Однакова новина"), null, Editor);
        var second = await _service.CreateAsync(Input("Однакова новина"), null, Editor);
        var third = await _service.CreateAsync(Input("Однакова новина"), null, Editor);

        var slugs = await _db.News.OrderBy(n => n.Id).Select(n => n.Slug).ToListAsync();
        Assert.That(slugs, Is.EqualTo(new[] { "odnakova-novyna", "odnakova-novyna-2", "odnakova-novyna-3" }));
        Assert.That(new[] { first, second, third }.Distinct().Count(), Is.EqualTo(3));
    }

    [Test]
    public async Task Create_RecordsAuthorAndCreationDate()
    {
        var id = await _service.CreateAsync(Input("Автор"), null, Editor);

        var news = await _db.News.SingleAsync(n => n.Id == id);
        Assert.That(news.CreatedById, Is.EqualTo(Editor.Id));
        Assert.That(news.CreatedByName, Is.EqualTo(Editor.Name));
        Assert.That(news.CreatedAtUtc, Is.EqualTo(_clock.UtcNow));
    }

    // ----- Статуси -----

    [Test]
    public async Task Create_AsDraft_IsNotVisibleInPublicFeed()
    {
        await _service.CreateAsync(Input("Чернетка", NewsStatus.Draft), null, Editor);

        Assert.That(await PublicTitlesAsync(), Is.Empty);
    }

    [Test]
    public async Task Create_AsPublishedWithoutDate_PublishesImmediately()
    {
        var id = await _service.CreateAsync(Input("Опублікована", NewsStatus.Published), null, Editor);

        var news = await _db.News.SingleAsync(n => n.Id == id);
        Assert.That(news.PublishedAtUtc, Is.EqualTo(_clock.UtcNow));
        Assert.That(await PublicTitlesAsync(), Is.EqualTo(new[] { "Опублікована" }));
    }

    [Test]
    public async Task ChangeStatus_DraftToPublished_SetsPublishDateAndShowsInFeed()
    {
        var id = await _service.CreateAsync(Input("До публікації"), null, Editor);

        var ok = await _service.ChangeStatusAsync(id, NewsStatus.Published, Admin);

        Assert.That(ok, Is.True);
        var news = await _db.News.SingleAsync(n => n.Id == id);
        Assert.That(news.Status, Is.EqualTo(NewsStatus.Published));
        Assert.That(news.PublishedAtUtc, Is.EqualTo(_clock.UtcNow));
        Assert.That(news.UpdatedByName, Is.EqualTo(Admin.Name));
        Assert.That(await PublicTitlesAsync(), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task ChangeStatus_PublishedToArchived_HidesFromPublicFeedButKeepsInEditorList()
    {
        var id = await _service.CreateAsync(Input("В архів", NewsStatus.Published), null, Editor);

        await _service.ChangeStatusAsync(id, NewsStatus.Archived, Editor);

        Assert.That(await PublicTitlesAsync(), Is.Empty);
        var editorList = await _service.GetEditorListAsync(1, NewsStatus.Archived, null, null, trash: false);
        Assert.That(editorList.Items.Select(i => i.Id), Is.EqualTo(new[] { id }));
    }

    [Test]
    public async Task ChangeStatus_UnknownId_ReturnsFalse()
    {
        Assert.That(await _service.ChangeStatusAsync(12345, NewsStatus.Published, Editor), Is.False);
    }

    // ----- Відкладена публікація -----

    [Test]
    public async Task Create_PublishedWithFutureDate_IsScheduledAndAppearsOnlyWhenDateArrives()
    {
        var publishAt = _clock.UtcNow.AddDays(2);
        var id = await _service.CreateAsync(Input("Відкладена", NewsStatus.Published, publishAt), null, Editor);

        Assert.That(await PublicTitlesAsync(), Is.Empty, "до настання дати новини немає у стрічці");
        var editorList = await _service.GetEditorListAsync(1, null, null, null, trash: false);
        Assert.That(editorList.Items.Single().IsScheduled, Is.True);

        _clock.UtcNow = publishAt.AddMinutes(1);

        Assert.That(await PublicTitlesAsync(), Is.EqualTo(new[] { "Відкладена" }));
        Assert.That((await _service.GetEditorListAsync(1, null, null, null, false)).Items.Single().IsScheduled, Is.False);
        Assert.That(id, Is.GreaterThan(0));
    }

    [Test]
    public async Task GetBySlug_ScheduledNews_HiddenForVisitorsVisibleForEditors()
    {
        var id = await _service.CreateAsync(
            Input("Майбутня", NewsStatus.Published, _clock.UtcNow.AddHours(5)), null, Editor);
        var slug = (await _db.News.SingleAsync(n => n.Id == id)).Slug;

        Assert.That(await _service.GetBySlugAsync(slug, includeHidden: false, countView: false), Is.Null);

        var preview = await _service.GetBySlugAsync(slug, includeHidden: true, countView: false);
        Assert.That(preview, Is.Not.Null);
        Assert.That(preview!.IsHiddenFromPublic, Is.True);
    }

    // ----- Редагування -----

    [Test]
    public async Task Update_ChangesFieldsAndRecordsLastEditor()
    {
        var id = await _service.CreateAsync(Input("Старий заголовок"), null, Editor);
        _clock.UtcNow = _clock.UtcNow.AddHours(3);

        var ok = await _service.UpdateAsync(id, Input("Новий заголовок", categoryId: 2), null, Admin);

        Assert.That(ok, Is.True);
        var news = await _db.News.SingleAsync(n => n.Id == id);
        Assert.That(news.Title, Is.EqualTo("Новий заголовок"));
        Assert.That(news.CategoryId, Is.EqualTo(2));
        Assert.That(news.UpdatedByName, Is.EqualTo(Admin.Name));
        Assert.That(news.UpdatedById, Is.EqualTo(Admin.Id));
        Assert.That(news.UpdatedAtUtc, Is.EqualTo(_clock.UtcNow));
        Assert.That(news.CreatedByName, Is.EqualTo(Editor.Name));
    }

    [Test]
    public async Task Update_DraftWithoutViews_RegeneratesSlug()
    {
        var id = await _service.CreateAsync(Input("Помилка в заголовку"), null, Editor);

        await _service.UpdateAsync(id, Input("Виправлений заголовок"), null, Editor);

        Assert.That((await _db.News.SingleAsync(n => n.Id == id)).Slug, Is.EqualTo("vypravlenyy-zaholovok"));
    }

    [Test]
    public async Task Update_PublishedNews_KeepsSlugStable()
    {
        var id = await _service.CreateAsync(Input("Стабільна адреса", NewsStatus.Published), null, Editor);

        await _service.UpdateAsync(id, Input("Зовсім інший заголовок", NewsStatus.Published), null, Editor);

        Assert.That((await _db.News.SingleAsync(n => n.Id == id)).Slug, Is.EqualTo("stabilna-adresa"));
    }

    [Test]
    public async Task Update_UnknownId_ReturnsFalse()
    {
        Assert.That(await _service.UpdateAsync(999, Input("X"), null, Editor), Is.False);
    }

    [Test]
    public async Task Update_WithNewCover_ReplacesAndDeletesOldFile()
    {
        using var first = new MemoryStream(new byte[] { 1 });
        var id = await _service.CreateAsync(Input("З обкладинкою"), new ImageUpload(first, "a.png", 1), Editor);
        Assert.That((await _db.News.SingleAsync(n => n.Id == id)).CoverImageFile, Is.EqualTo("file1.webp"));

        using var second = new MemoryStream(new byte[] { 2 });
        await _service.UpdateAsync(id, Input("З обкладинкою"), new ImageUpload(second, "b.png", 1), Editor);

        Assert.That((await _db.News.SingleAsync(n => n.Id == id)).CoverImageFile, Is.EqualTo("file2.webp"));
        Assert.That(_images.Deleted, Is.EqualTo(new[] { "file1.webp" }));
    }

    [Test]
    public async Task Create_SanitizesDangerousHtmlInContent()
    {
        var id = await _service.CreateAsync(
            Input("XSS", content: "<p onclick=\"evil()\">Текст</p><script>alert(1)</script><a href=\"javascript:alert(2)\">x</a>"),
            null,
            Editor);

        var content = (await _db.News.SingleAsync(n => n.Id == id)).Content;
        Assert.That(content, Does.Not.Contain("<script"));
        Assert.That(content, Does.Not.Contain("onclick"));
        Assert.That(content, Does.Not.Contain("javascript:"));
        Assert.That(content, Does.Contain("Текст"));
    }

    // ----- М'яке видалення -----

    [Test]
    public async Task SoftDelete_HidesNewsEverywhereExceptTrash_AndRestoreReturnsDraft()
    {
        var id = await _service.CreateAsync(Input("Видалення", NewsStatus.Published), null, Editor);

        Assert.That(await _service.SoftDeleteAsync(id, Editor), Is.True);

        Assert.That(await PublicTitlesAsync(), Is.Empty);
        Assert.That((await _service.GetEditorListAsync(1, null, null, null, trash: false)).Items, Is.Empty);
        Assert.That((await _service.GetEditorListAsync(1, null, null, null, trash: true)).Items.Select(i => i.Id), Is.EqualTo(new[] { id }));
        Assert.That(await _service.GetForEditAsync(id), Is.Null);

        Assert.That(await _service.RestoreAsync(id, Admin), Is.True);

        var restored = await _db.News.SingleAsync(n => n.Id == id);
        Assert.That(restored.IsDeleted, Is.False);
        Assert.That(restored.Status, Is.EqualTo(NewsStatus.Draft), "після відновлення новина не публікується автоматично");
        Assert.That((await _service.GetEditorListAsync(1, null, null, null, trash: false)).Items, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Restore_NewsNotInTrash_ReturnsFalse()
    {
        var id = await _service.CreateAsync(Input("Не в кошику"), null, Editor);

        Assert.That(await _service.RestoreAsync(id, Editor), Is.False);
    }

    [Test]
    public async Task Create_AfterSoftDelete_DoesNotReuseDeletedSlug()
    {
        var id = await _service.CreateAsync(Input("Повторна адреса"), null, Editor);
        await _service.SoftDeleteAsync(id, Editor);

        var newId = await _service.CreateAsync(Input("Повторна адреса"), null, Editor);

        Assert.That((await _db.News.SingleAsync(n => n.Id == newId)).Slug, Is.EqualTo("povtorna-adresa-2"));
    }

    // ----- Список: сортування, пагінація, фільтри -----

    [Test]
    public async Task PublicFeed_IsSortedNewestFirst_AndPagedByTen()
    {
        for (var i = 1; i <= 25; i++)
        {
            await _service.CreateAsync(
                Input($"Новина {i}", NewsStatus.Published, _clock.UtcNow.AddMinutes(-(100 - i))), null, Editor);
        }

        var page1 = await _service.GetPublicFeedAsync(1, null, null);
        var page3 = await _service.GetPublicFeedAsync(3, null, null);

        Assert.That(page1.Items, Has.Count.EqualTo(10));
        Assert.That(page1.Items.First().Title, Is.EqualTo("Новина 25"));
        Assert.That(page1.TotalCount, Is.EqualTo(25));
        Assert.That(page1.TotalPages, Is.EqualTo(3));
        Assert.That(page3.Items, Has.Count.EqualTo(5));
        Assert.That(page3.Items.Last().Title, Is.EqualTo("Новина 1"));
    }

    [Test]
    public async Task PublicFeed_FiltersByCategoryAndSearchesByTitle()
    {
        await _service.CreateAsync(Input("Знижки на каву", NewsStatus.Published, categoryId: 2), null, Editor);
        await _service.CreateAsync(Input("Новий графік роботи", NewsStatus.Published, categoryId: 1), null, Editor);
        await _service.CreateAsync(Input("Нова кавова машина", NewsStatus.Published, categoryId: 1), null, Editor);

        var byCategory = await _service.GetPublicFeedAsync(1, 2, null);
        var bySearch = await _service.GetPublicFeedAsync(1, null, "КАВ");

        Assert.That(byCategory.Items.Select(i => i.Title), Is.EqualTo(new[] { "Знижки на каву" }));
        Assert.That(bySearch.Items.Select(i => i.Title), Is.EquivalentTo(new[] { "Знижки на каву", "Нова кавова машина" }));
    }

    [Test]
    public async Task EditorList_ShowsAllStatusesAndAllowsStatusFilter()
    {
        await _service.CreateAsync(Input("Ч", NewsStatus.Draft), null, Editor);
        await _service.CreateAsync(Input("О", NewsStatus.Published), null, Editor);
        await _service.CreateAsync(Input("А", NewsStatus.Archived), null, Editor);

        var all = await _service.GetEditorListAsync(1, null, null, null, trash: false);
        var drafts = await _service.GetEditorListAsync(1, NewsStatus.Draft, null, null, trash: false);

        Assert.That(all.TotalCount, Is.EqualTo(3));
        Assert.That(drafts.Items.Select(i => i.Title), Is.EqualTo(new[] { "Ч" }));
    }

    [Test]
    public async Task Create_ArchivedNews_NeverAppearsInPublicFeed()
    {
        await _service.CreateAsync(Input("Архівна", NewsStatus.Archived, _clock.UtcNow.AddDays(-1)), null, Editor);

        Assert.That(await PublicTitlesAsync(), Is.Empty);
    }
}
