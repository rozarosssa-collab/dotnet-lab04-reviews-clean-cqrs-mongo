namespace Reviews.Infrastructure.Persistence;

/// <summary>Секція MongoDb в appsettings.json.</summary>
public sealed class MongoDbOptions
{
    public const string SectionName = "MongoDb";

    public string ConnectionString { get; set; } = "";
    public string DatabaseName { get; set; } = "";

    /// <summary>Наповнювати порожні колекції початковими даними під час старту.</summary>
    public bool SeedOnStartup { get; set; } = true;
}
