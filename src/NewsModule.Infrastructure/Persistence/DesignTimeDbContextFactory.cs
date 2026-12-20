using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace NewsModule.Infrastructure.Persistence;

/// <summary>Використовується лише інструментом <c>dotnet ef</c> для створення міграцій.</summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<NewsDbContext>
{
    public NewsDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? "Host=localhost;Port=5432;Database=newsmodule;Username=news;Password=news";

        var options = new DbContextOptionsBuilder<NewsDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new NewsDbContext(options);
    }
}
