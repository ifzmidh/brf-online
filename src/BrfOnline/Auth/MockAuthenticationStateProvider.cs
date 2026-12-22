using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace BrfOnline.Auth;

public sealed class MockAuthenticationStateProvider : AuthenticationStateProvider
{
    private const string StorageKey = "brf-mock-user-id";
    private readonly IJSRuntime _js;
    private readonly ILogger<MockAuthenticationStateProvider>? _logger;
    private MockUser _currentUser = MockUsers.Default;
    private AuthenticationState? _cachedState;
    private bool _initialized;

    public MockAuthenticationStateProvider(IJSRuntime js, ILogger<MockAuthenticationStateProvider>? logger = null)
    {
        _js = js;
        _logger = logger;
    }

    public MockUser CurrentUser => _currentUser;

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        if (!_initialized)
        {
            _initialized = true;
            try
            {
                var savedId = await _js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
                if (!string.IsNullOrWhiteSpace(savedId))
                {
                    _currentUser = MockUsers.FindById(savedId);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogDebug(ex, "JS interop belum tersedia saat membaca mock auth state.");
            }
            _cachedState = new AuthenticationState(MockUsers.BuildPrincipal(_currentUser));
        }

        return _cachedState ??= new AuthenticationState(MockUsers.BuildPrincipal(_currentUser));
    }

    public async Task SwitchUserAsync(string userId)
    {
        _currentUser = MockUsers.FindById(userId);
        _cachedState = new AuthenticationState(MockUsers.BuildPrincipal(_currentUser));
        try
        {
            await _js.InvokeVoidAsync("localStorage.setItem", StorageKey, _currentUser.Id);
            await _js.InvokeVoidAsync("brfInterop.setCookie", MockAuthHandler.CookieName, _currentUser.Id);
        }
        catch (Exception ex)
        {
            _logger?.LogDebug(ex, "JS interop belum tersedia saat menyimpan mock auth state.");
        }
        NotifyAuthenticationStateChanged(Task.FromResult(_cachedState));
    }
}
