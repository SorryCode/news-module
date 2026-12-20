using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.FileProviders;
using NewsModule.Application;
using NewsModule.Infrastructure;
using NewsModule.Infrastructure.Identity;
using NewsModule.Infrastructure.Persistence;
using NewsModule.Infrastructure.Seeding;
using NewsModule.Infrastructure.Storage;
using NewsModule.Web.Monitoring;
using Prometheus;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;
using Serilog.Sinks.Grafana.Loki;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console(new RenderedCompactJsonFormatter())
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // ----- Логування: Serilog, JSON у консоль (docker logs) + Grafana Loki -----
    builder.Host.UseSerilog((context, services, logger) =>
    {
        logger
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("App", "news-module")
            .WriteTo.Console(new RenderedCompactJsonFormatter());

        var lokiUrl = context.Configuration["Loki:Url"];
        if (!string.IsNullOrWhiteSpace(lokiUrl))
        {
            logger.WriteTo.GrafanaLoki(
                lokiUrl,
                labels: new[]
                {
                    new LokiLabel { Key = "app", Value = "news-module" },
                    new LokiLabel { Key = "env", Value = context.HostingEnvironment.EnvironmentName },
                });
        }
    });

    // ----- Сервіси -----
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    builder.Services
        .AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            options.Password.RequiredLength = 10;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = false;
            options.User.RequireUniqueEmail = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
        })
        .AddEntityFrameworkStores<NewsDbContext>()
        .AddDefaultTokenProviders();

    builder.Services.ConfigureApplicationCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

    builder.Services.AddAuthorization(options =>
        options.AddPolicy("EditorOrAdmin", policy => policy.RequireRole(DbSeeder.EditorRole, DbSeeder.AdminRole)));

    builder.Services.AddRazorPages(options =>
        options.Conventions.AuthorizeFolder("/Editor", "EditorOrAdmin"));

    // Ключі захисту даних зберігаються у томі, щоб сесії та anti-forgery токени переживали перезапуск контейнера.
    var keysPath = builder.Configuration["DataProtection:KeysPath"];
    if (!string.IsNullOrWhiteSpace(keysPath))
    {
        Directory.CreateDirectory(keysPath);
        builder.Services.AddDataProtection()
            .PersistKeysToFileSystem(new DirectoryInfo(keysPath))
            .SetApplicationName("NewsModule");
    }

    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownNetworks.Clear();
        options.KnownProxies.Clear();
    });

    // Обмеження розміру запиту: обкладинка до 5 МБ + службові поля форми.
    builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 7 * 1024 * 1024);
    builder.Services.Configure<FormOptions>(options => options.MultipartBodyLengthLimit = 7 * 1024 * 1024);

    builder.Services.AddHealthChecks().AddDbContextCheck<NewsDbContext>("postgres");
    builder.Services.AddHostedService<NewsMetricsUpdater>();

    var app = builder.Build();

    // ----- Міграції, ролі, початкові дані -----
    var startupLogger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");
    await DbSeeder.InitializeAsync(app.Services, app.Configuration, startupLogger);

    // ----- Конвеєр запитів -----
    app.UseForwardedHeaders();

    if (app.Environment.IsDevelopment())
    {
        app.UseDeveloperExceptionPage();
    }
    else
    {
        app.UseExceptionHandler("/Error");
    }

    app.UseStatusCodePagesWithReExecute("/Error", "?code={0}");

    app.UseStaticFiles();

    var uploadsPath = app.Services.GetRequiredService<StorageOptions>().UploadsPath;
    Directory.CreateDirectory(uploadsPath);
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(uploadsPath),
        RequestPath = "/uploads",
        OnPrepareResponse = context =>
        {
            context.Context.Response.Headers.CacheControl = "public,max-age=604800,immutable";
            context.Context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        },
    });

    app.UseSerilogRequestLogging(options =>
        options.GetLevel = (httpContext, _, exception) =>
        {
            if (exception is not null || httpContext.Response.StatusCode >= 500)
            {
                return LogEventLevel.Error;
            }

            var path = httpContext.Request.Path;
            return path.StartsWithSegments("/health") || path.StartsWithSegments("/metrics")
                ? LogEventLevel.Verbose
                : LogEventLevel.Information;
        });

    app.UseRouting();
    app.UseHttpMetrics();
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapRazorPages();
    app.MapHealthChecks("/health");
    app.MapMetrics("/metrics");

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Застосунок аварійно завершив роботу під час запуску.");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

/// <summary>Потрібен для інтеграційних тестів (WebApplicationFactory).</summary>
public partial class Program
{
}
