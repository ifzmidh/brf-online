using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace BrfOnline.Auth;

public sealed class MockAuthenticationStateProvider : AuthenticationStateProvider
{
    private const string StorageKey = "brf-mock-user-id";
    private readonly IJSRuntime _js;
    private readonly ILogger<MockAuthenticationStateProvider>? _logger;
    private MockUser? _authenticatedUser;
    private AuthenticationState? _cachedState;
    private bool _initialized;

    public MockAuthenticationStateProvider(IJSRuntime js, ILogger<MockAuthenticationStateProvider>? logger = null)
    {
        _js = js;
        _logger = logger;
    }

    public bool IsAuthenticated => _authenticatedUser is not null;

    public MockUser CurrentUser => _authenticatedUser ?? MockUsers.Default;

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        if (!_initialized)
        {
            _initialized = true;
            try
            {
                var savedId = await _js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
                _authenticatedUser = MockUsers.FindExactById(savedId);
                if (_authenticatedUser is not null)
                {
                    await _js.InvokeVoidAsync("brfInterop.setCookie", MockAuthHandler.CookieName, _authenticatedUser.Id);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogDebug(ex, "JS interop belum tersedia saat membaca mock auth state.");
            }
            _cachedState = BuildAuthState(_authenticatedUser);
        }

        return _cachedState ??= BuildAuthState(_authenticatedUser);
    }

    public async Task SwitchUserAsync(string userId)
    {
        _initialized = true;
        _authenticatedUser = MockUsers.FindById(userId);
        _cachedState = BuildAuthState(_authenticatedUser);
        try
        {
            await _js.InvokeVoidAsync("localStorage.setItem", StorageKey, _authenticatedUser.Id);
            await _js.InvokeVoidAsync("brfInterop.setCookie", MockAuthHandler.CookieName, _authenticatedUser.Id);
        }
        catch (Exception ex)
        {
            _logger?.LogDebug(ex, "JS interop belum tersedia saat menyimpan mock auth state.");
        }
        NotifyAuthenticationStateChanged(Task.FromResult(_cachedState));
    }

    /// <summary>
    /// Menghapus sesi mock auth pengguna aktif sehingga status kembali belum terautentikasi.
    /// </summary>
    public async Task LogoutAsync()
    {
        _initialized = true;
        _authenticatedUser = null;
        _cachedState = BuildAuthState(null);
        try
        {
            await _js.InvokeVoidAsync("localStorage.removeItem", StorageKey);
            await _js.InvokeVoidAsync("brfInterop.deleteCookie", MockAuthHandler.CookieName);
        }
        catch (Exception ex)
        {
            _logger?.LogDebug(ex, "JS interop belum tersedia saat menghapus mock auth state.");
        }
        NotifyAuthenticationStateChanged(Task.FromResult(_cachedState));
    }

    private static AuthenticationState BuildAuthState(MockUser? user)
        => new(user is null ? MockUsers.AnonymousPrincipal : MockUsers.BuildPrincipal(user));
}
