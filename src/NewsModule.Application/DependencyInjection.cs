using Microsoft.Extensions.DependencyInjection;
using NewsModule.Application.Services;

namespace NewsModule.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<INewsService, NewsService>();
        return services;
    }
}
