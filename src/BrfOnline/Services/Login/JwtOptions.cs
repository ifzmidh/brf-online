namespace BrfOnline.Services.Login;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "BrfOnline";
    public string Audience { get; set; } = "BrfOnline.Api";
    public string SigningKey { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 60;
}
