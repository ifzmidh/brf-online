using System.Security.Claims;
using BrfOnline.Data;
using BrfOnline.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BrfOnline.Services.Login;

public record AuthResult(bool Success, string? ErrorMessage = null, UsersAuth? UserAuth = null);

public class AuthService(
    IDbContextFactory<AppDbContext> dbFactory,
    IPasswordHasher<UsersAuth> passwordHasher)
{
    // Step 1: Verify Email & Password
    public async Task<AuthResult> ValidateCredentialsAsync(string email, string password, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var userAuth = await db.UsersAuth
            .AsNoTracking()
            .Include(ua => ua.User)
                .ThenInclude(u => u!.Role)
            .Include(ua => ua.User)
                .ThenInclude(u => u!.Department)
            .FirstOrDefaultAsync(ua => ua.Email == email, ct);

        // Check apakah ada user atau tidak aktif
        if (userAuth?.User == null || !userAuth.User.IsActive)
            return new AuthResult(false, "Invalid email or inactive account.");

        // Check apakah user memiliki role yang valid
        if (userAuth.User.Role?.Name == null)
            return new AuthResult(false, "User has no assigned role.");

        // Check password salah
        var verifyResult = passwordHasher.VerifyHashedPassword(userAuth, userAuth.PasswordHash, password);
        if (verifyResult == PasswordVerificationResult.Failed)
            return new AuthResult(false, "Invalid email or password.");

        return new AuthResult(true, UserAuth: userAuth);
    }

    // Step 2: Verify OTP from database
    public async Task<AuthResult> VerifyOtpAsync(Guid userId, string otp, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var userAuth = await db.UsersAuth
            .Include(ua => ua.User)
                .ThenInclude(u => u!.Role)
            .Include(ua => ua.User)
                .ThenInclude(u => u!.Department)
            .FirstOrDefaultAsync(ua => ua.UserId == userId, ct);

        if (userAuth?.User == null || !userAuth.User.IsActive)
            return new AuthResult(false, "User not found or inactive.");

        if (userAuth.User.Role?.Name == null)
            return new AuthResult(false, "User has no assigned role.");

        if (string.IsNullOrWhiteSpace(userAuth.Otp) || userAuth.Otp != otp.Trim())
            return new AuthResult(false, "Invalid OTP.");

        // Optional: clear or rotate OTP after successful verification
        userAuth.Otp = string.Empty;
        userAuth.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        return new AuthResult(true, UserAuth: userAuth);
    }

  // Step 3: Build ClaimsPrincipal with Role level (ITC ADMIN, BUSINESS ANALYST, USER)
  public ClaimsPrincipal BuildClaimsPrincipal(UsersAuth userAuth, string authenticationScheme)
  {
    var user = userAuth.User!;
    var roleName = user.Role!.Name;

    var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.FullName),
                new(ClaimTypes.Email, userAuth.Email),
                new(ClaimTypes.Role, roleName),
                new("RoleCode", user.Role?.Code ?? string.Empty),
                new("DepartmentId", user.DepartmentId.ToString())
            };

    var identity = new ClaimsIdentity(claims, authenticationScheme);
    return new ClaimsPrincipal(identity);
  }
}