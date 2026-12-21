using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace BrfOnline.Auth;

public sealed class MockAuthenticationStateProvider : AuthenticationStateProvider
{
    private const string StorageKey = "brf-mock-user-id";
    private readonly IJSRuntime _js;
    private MockUser _currentUser = MockUsers.Default;
    private AuthenticationState? _cachedState;
    private bool _initialized;

    public MockAuthenticationStateProvider(IJSRuntime js)
    {
        _js = js;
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
            catch
            {
                // Abaikan jika JS interop belum tersedia (mis. saat unit test / prerender)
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
            await _js.InvokeVoidAsync("eval", $"document.cookie='{MockAuthHandler.CookieName}={_currentUser.Id};path=/;SameSite=Lax'");
        }
        catch
        {
            // Abaikan jika JS interop tidak tersedia
        }
        NotifyAuthenticationStateChanged(Task.FromResult(_cachedState));
    }
}
