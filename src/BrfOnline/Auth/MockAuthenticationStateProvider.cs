using System.Security.Claims;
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
                // Abaikan jika JS interop belum tersedia (mis. saat unit test)
            }
            _cachedState = new AuthenticationState(BuildPrincipal(_currentUser));
        }

        return _cachedState ??= new AuthenticationState(BuildPrincipal(_currentUser));
    }

    public async Task SwitchUserAsync(string userId)
    {
        _currentUser = MockUsers.FindById(userId);
        _cachedState = new AuthenticationState(BuildPrincipal(_currentUser));
        try
        {
            await _js.InvokeVoidAsync("localStorage.setItem", StorageKey, _currentUser.Id);
        }
        catch
        {
            // Abaikan jika JS interop tidak tersedia
        }
        NotifyAuthenticationStateChanged(Task.FromResult(_cachedState));
    }

    private static ClaimsPrincipal BuildPrincipal(MockUser user)
    {
        var claims = new List<Claim>(6 + user.Permissions.Length)
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role),
            new("department_id", user.DepartmentId),
            new("department_name", user.DepartmentName)
        };

        foreach (var permission in user.Permissions)
        {
            claims.Add(new Claim(Permissions.ClaimType, permission));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "MockAuth"));
    }
}
