namespace Dashop.Api.Infrastructure.Options;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "Dashop.Api";
    public string Audience { get; set; } = "Dashop.Client";

    /// <summary>Secret used to sign tokens. At least 32 characters. Dev value only.</summary>
    public string Key { get; set; } = string.Empty;

    public int ExpiresMinutes { get; set; } = 60;
}
