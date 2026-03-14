namespace WebApiP33.Configuration;

public sealed class MongoSettings
{
    public const string SectionName = "MongoSettings";

    public string ConnectionString { get; init; } = "mongodb://localhost:27017";
    public string DatabaseName { get; init; } = "telegram_clone_db";
}
