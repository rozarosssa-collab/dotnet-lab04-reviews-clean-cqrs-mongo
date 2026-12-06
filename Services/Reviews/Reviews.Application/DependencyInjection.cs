using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reviews.Application.Behaviors;
using Reviews.Application.Common.Services;

namespace Reviews.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration config)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddMediatR(cfg =>
        {
            // без ключа MediatR працює, але пише в лог попередження про відсутність ліцензії
            cfg.LicenseKey = config["LuckyPenny:LicenseKey"];
            cfg.RegisterServicesFromAssembly(assembly);

            // порядок AddOpenBehavior = порядок виконання: перший — найзовнішній
            cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));        // 1 — бачить усе, зокрема відмову валідації
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));     // 2 — відсікає некоректні запити
            cfg.AddOpenBehavior(typeof(PerformanceBehavior<,>));    // 3 — біля обробника
        });

        services.AddValidatorsFromAssembly(assembly);
        services.AddScoped<ProductStatsUpdater>();

        return services;
    }
}
