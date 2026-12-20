using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NewsModule.Application.Services;
using NewsModule.Domain.Entities;
using NewsModule.Infrastructure.Identity;
using NewsModule.Infrastructure.Persistence;

namespace NewsModule.Infrastructure.Seeding;

/// <summary>
/// Автоматичне застосування міграцій, створення стартових категорій, ролей та облікових записів.
/// Логіни й паролі беруться лише зі змінних середовища (SEED_*).
/// </summary>
public static class DbSeeder
{
    public const string EditorRole = "Editor";
    public const string AdminRole = "Admin";

    private static readonly string[] CategoryNames = { "Новини", "Оголошення", "Акції", "Події" };

    public static async Task InitializeAsync(
        IServiceProvider services,
        IConfiguration config,
        ILogger logger,
        CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<NewsDbContext>();

        await WaitForDatabaseAsync(db, logger, ct);

        if (db.Database.GetMigrations().Any())
        {
            await db.Database.MigrateAsync(ct);
            logger.LogInformation("Міграції бази даних застосовано.");
        }
        else
        {
            logger.LogWarning(
                "Міграцій не знайдено — схема створюється через EnsureCreated. " +
                "Для експлуатації створіть міграцію: dotnet ef migrations add InitialCreate.");
            await db.Database.EnsureCreatedAsync(ct);
        }

        await SeedRolesAsync(sp.GetRequiredService<RoleManager<IdentityRole>>());
        await SeedCategoriesAsync(db, ct);

        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
        await EnsureUserAsync(users, config["SEED_EDITOR_EMAIL"], config["SEED_EDITOR_PASSWORD"], EditorRole, "Редактор", logger);
        await EnsureUserAsync(users, config["SEED_ADMIN_EMAIL"], config["SEED_ADMIN_PASSWORD"], AdminRole, "Адміністратор", logger);

        if (string.Equals(config["SEED_DEMO_DATA"], "true", StringComparison.OrdinalIgnoreCase))
        {
            await SeedDemoNewsAsync(db, logger, ct);
        }
    }

    private static async Task WaitForDatabaseAsync(NewsDbContext db, ILogger logger, CancellationToken ct)
    {
        for (var attempt = 1; attempt <= 20; attempt++)
        {
            if (await db.Database.CanConnectAsync(ct))
            {
                return;
            }

            logger.LogWarning("База даних ще недоступна (спроба {Attempt}/20), очікування…", attempt);
            await Task.Delay(TimeSpan.FromSeconds(3), ct);
        }

        throw new InvalidOperationException("Не вдалося підключитися до бази даних.");
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roles)
    {
        foreach (var role in new[] { EditorRole, AdminRole })
        {
            if (!await roles.RoleExistsAsync(role))
            {
                await roles.CreateAsync(new IdentityRole(role));
            }
        }
    }

    private static async Task SeedCategoriesAsync(NewsDbContext db, CancellationToken ct)
    {
        if (await db.Categories.AnyAsync(ct))
        {
            return;
        }

        db.Categories.AddRange(CategoryNames.Select(name => new Category
        {
            Name = name,
            Slug = SlugGenerator.Generate(name),
        }));
        await db.SaveChangesAsync(ct);
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> users,
        string? email,
        string? password,
        string role,
        string displayName,
        ILogger logger)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Обліковий запис для ролі {Role} не створено: не задано email/пароль у змінних середовища.", role);
            return;
        }

        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                DisplayName = displayName,
            };

            var result = await users.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                logger.LogError(
                    "Не вдалося створити користувача для ролі {Role}: {Errors}",
                    role,
                    string.Join("; ", result.Errors.Select(e => e.Description)));
                return;
            }

            logger.LogInformation("Створено обліковий запис ролі {Role}: {Email}", role, email);
        }

        if (!await users.IsInRoleAsync(user, role))
        {
            await users.AddToRoleAsync(user, role);
        }
    }

    private static async Task SeedDemoNewsAsync(NewsDbContext db, ILogger logger, CancellationToken ct)
    {
        if (await db.News.IgnoreQueryFilters().AnyAsync(ct))
        {
            return;
        }

        var categories = await db.Categories.OrderBy(c => c.Id).ToListAsync(ct);
        if (categories.Count == 0)
        {
            return;
        }

        var now = DateTime.UtcNow;
        for (var i = 1; i <= 24; i++)
        {
            var title = $"Демонстраційна новина {i}";
            db.News.Add(new News
            {
                Title = title,
                Slug = SlugGenerator.Generate(title),
                Summary = $"Короткий опис демонстраційної новини {i}. Використовується для перевірки стрічки та навантажувального тестування.",
                Content = $"<p>Основний текст демонстраційної новини <strong>{i}</strong>.</p><p>Це приклад публікації з форматуванням і <a href=\"https://example.com\">посиланням</a>.</p>",
                CategoryId = categories[i % categories.Count].Id,
                Status = NewsStatus.Published,
                PublishedAtUtc = now.AddHours(-6 * i),
                CreatedAtUtc = now.AddHours(-6 * i),
                CreatedById = "seed",
                CreatedByName = "seed",
            });
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Додано демонстраційні новини.");
    }
}
