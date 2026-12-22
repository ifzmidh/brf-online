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
    private static readonly string[] PemohonPermissions =
    [
        Permissions.BrfCreate,
        Permissions.BrfReadOwn,
        Permissions.BrfEditOwn,
        Permissions.BrfDeleteOwn,
        Permissions.BrfFinalize,
        Permissions.PdfExport
    ];

    private static readonly string[] BusinessSolutionPermissions =
    [
        Permissions.BrfReadAll,
        Permissions.ConclusionWrite,
        Permissions.ScoreWrite,
        Permissions.RankingRead,
        Permissions.PdfExport
    ];

    private static readonly string[] AdminPermissions =
    [
        ..BusinessSolutionPermissions,
        Permissions.CriteriaManage,
        Permissions.MasterDataAccess
    ];

    public static readonly IReadOnlyList<MockUser> All =
    [
        new("pemohon-prod", "Andi Wijaya", "andi.wijaya@pertamina-placeholder.com", "Pemohon", "PROD", "Operasi Produksi (PLACEHOLDER)", PemohonPermissions),
        new("pemohon-hsse", "Siti Rahmawati", "siti.rahmawati@pertamina-placeholder.com", "Pemohon", "HSSE", "HSSE & Keberlanjutan (PLACEHOLDER)", PemohonPermissions),
        new("pemohon-expl", "Bambang Nugroho", "bambang.nugroho@pertamina-placeholder.com", "Pemohon", "EXPL", "Eksplorasi & Pengembangan (PLACEHOLDER)", PemohonPermissions),
        new("bs-rina", "Rina Kusuma", "rina.kusuma@pertamina-placeholder.com", "Business Solution", "BSOL", "Business Solution (PLACEHOLDER)", BusinessSolutionPermissions),
        new("bs-budi", "Budi Santoso", "budi.santoso@pertamina-placeholder.com", "Business Solution", "BSOL", "Business Solution (PLACEHOLDER)", BusinessSolutionPermissions),
        new("admin-1", "Hendra Gunawan", "hendra.gunawan@pertamina-placeholder.com", "Admin", "IT-OPS", "IT & Digital Operations (PLACEHOLDER)", AdminPermissions),
        new("admin-2", "Dewi Lestari", "dewi.lestari@pertamina-placeholder.com", "Admin", "BSOL", "Business Solution (PLACEHOLDER)", AdminPermissions)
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
        return FindById(userId);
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
