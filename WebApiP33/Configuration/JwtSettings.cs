namespace WebApiP33.Configuration;

public sealed class JwtSettings
{
    public const string SectionName = "JwtSettings";

    public string SecretKey { get; init; } = string.Empty;
    public string Issuer { get; init; } = "WebApiP33";
    public string Audience { get; init; } = "WebApiP33.Client";
    public int ExpiresHours { get; init; } = 72;
}
