using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NewsModule.Application.Abstractions;
using NewsModule.Infrastructure.Persistence;
using NewsModule.Infrastructure.Security;
using NewsModule.Infrastructure.Services;
using NewsModule.Infrastructure.Storage;

namespace NewsModule.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException(
                "Не задано рядок підключення. Вкажіть змінну середовища ConnectionStrings__Default.");

        services.AddDbContext<NewsDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<INewsRepository, NewsRepository>();

        services.AddSingleton(new StorageOptions
        {
            UploadsPath = Path.GetFullPath(configuration["Storage:UploadsPath"] ?? "uploads"),
        });
        services.AddSingleton<IImageStorage, LocalImageStorage>();
        services.AddSingleton<IHtmlContentSanitizer, HtmlContentSanitizer>();
        services.AddSingleton<IClock>(_ => new SystemClock(configuration["App:TimeZone"]));

        return services;
    }
}
