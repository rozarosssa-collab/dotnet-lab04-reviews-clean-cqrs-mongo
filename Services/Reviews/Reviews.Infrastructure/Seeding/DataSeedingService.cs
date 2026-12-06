using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Reviews.Application.Common.Interfaces;
using Reviews.Infrastructure.Persistence;

namespace Reviews.Infrastructure.Seeding;

/// <summary>Запускає всі IDataSeeder під час старту застосунку (після створення індексів).</summary>
public sealed class DataSeedingService(
    IEnumerable<IDataSeeder> seeders, IOptions<MongoDbOptions> options, ILogger<DataSeedingService> logger)
    : IHostedService
{
    public async Task StartAsync(CancellationToken ct)
    {
        if (!options.Value.SeedOnStartup)
        {
            logger.LogInformation("Seeding is disabled (MongoDb:SeedOnStartup = false)");
            return;
        }

        foreach (var seeder in seeders)
            await seeder.SeedAsync(ct);

        logger.LogInformation("Seeding finished");
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
