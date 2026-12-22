using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace BrfOnline.Auth;

/// <summary>
/// Authentication handler untuk HTTP request ke ASP.NET Core MVC Controllers.
/// Membaca header X-User-Id atau cookie brf-mock-user-id. Mengembalikan NoResult jika belum terautentikasi.
/// </summary>
public sealed class MockAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "MockAuth";
    public const string HeaderName = "X-User-Id";
    public const string CookieName = "brf-mock-user-id";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? userId = null;

        if (Request.Headers.TryGetValue(HeaderName, out var headerVal) && !string.IsNullOrWhiteSpace(headerVal))
        {
            userId = headerVal.ToString();
        }
        else if (Request.Cookies.TryGetValue(CookieName, out var cookieVal) && !string.IsNullOrWhiteSpace(cookieVal))
        {
            userId = cookieVal;
        }

        var user = MockUsers.FindExactById(userId);
        if (user != null)
        {
            var principal = MockUsers.BuildPrincipal(user);
            var ticket = new AuthenticationTicket(principal, SchemeName);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }

        return Task.FromResult(AuthenticateResult.NoResult());
    }
}
