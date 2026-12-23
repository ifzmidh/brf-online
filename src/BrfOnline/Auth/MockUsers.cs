using System.Security.Claims;

namespace BrfOnline.Auth;

public sealed record MockUser(
    string Id,
    string Name,
    string Email,
    string Role,
    string DepartmentId,
    string DepartmentName,
    string[] Permissions)
{
    public string Initials { get; } = ComputeInitials(Name);

    private static string ComputeInitials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2
            ? $"{parts[0][0]}{parts[1][0]}".ToUpperInvariant()
            : name[..Math.Min(2, name.Length)].ToUpperInvariant();
    }
}

public static class MockUsers
{
    public static readonly IReadOnlyList<MockUser> All =
    [
        new("admin-hanif", "Hanif Azmi", "hafizcurup@gmail.com", "Admin", "BSOL", "Business Solution", Permissions.Admin)
    ];

    public static MockUser Default => All[0];

    public static ClaimsPrincipal AnonymousPrincipal { get; } = new(new ClaimsIdentity());

    public static MockUser? FindExactById(string? id)
        => string.IsNullOrWhiteSpace(id)
            ? null
            : All.FirstOrDefault(u => string.Equals(u.Id, id.Trim(), StringComparison.Ordinal));

    public static MockUser FindById(string? id)
        => FindExactById(id) ?? Default;

    public static MockUser FromPrincipal(ClaimsPrincipal? principal)
    {
        var userId = principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var exact = FindExactById(userId);
        if (exact is not null)
        {
            return exact;
        }

        if (principal?.Identity?.IsAuthenticated == true && !string.IsNullOrWhiteSpace(userId))
        {
            var email = principal.FindFirst(ClaimTypes.Email)?.Value ?? string.Empty;
            var name = principal.FindFirst(ClaimTypes.Name)?.Value ?? email;
            var role = principal.FindFirst(ClaimTypes.Role)?.Value ?? "Pemohon";
            var deptId = principal.FindFirst("department_id")?.Value
                         ?? principal.FindFirst("DepartmentId")?.Value
                         ?? string.Empty;
            var deptName = principal.FindFirst("department_name")?.Value ?? deptId;
            var permissions = principal.FindAll(Permissions.ClaimType)
                .Select(c => c.Value)
                .Distinct(StringComparer.Ordinal)
                .ToArray();

            return new MockUser(userId, name, email, role, deptId, deptName, permissions);
        }

        return Default;
    }

    public static ClaimsPrincipal BuildPrincipal(MockUser user)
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
