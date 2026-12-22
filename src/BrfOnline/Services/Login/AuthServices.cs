using System.Security.Claims;
using BrfOnline.Data;
using BrfOnline.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BrfOnline.Services;

public record AuthResult(bool Success, string? ErrorMessage = null, UsersAuth? UserAuth = null);

public class AuthService
{
  private readonly AppDbContext _db;
  private readonly IPasswordHasher<UsersAuth> _passwordHasher;

  public AuthService(AppDbContext db, IPasswordHasher<UsersAuth> passwordHasher)
  {
    _db = db;
    _passwordHasher = passwordHasher;
  }

  // Step 1: Verify Email & Password                                                                                                                                                                     
  public async Task<AuthResult> ValidateCredentialsAsync(string email, string password)
  {
    var userAuth = await _db.UsersAuth
        .Include(ua => ua.User)
            .ThenInclude(u => u!.Role)
        .Include(ua => ua.User)
            .ThenInclude(u => u!.Department)
        .FirstOrDefaultAsync(ua => ua.Email == email);

    //check apakah ada user, atau tidak aktif
    if (userAuth?.User == null || !userAuth.User.IsActive)
      return new AuthResult(false, "Invalid email or inactive account.");

    //check apakah user memiliki role yang valid
    if (userAuth.User.Role?.Name == null)
      return new AuthResult(false, "User has no assigned role.");

    //check password salah
    var verifyResult = _passwordHasher.VerifyHashedPassword(userAuth, userAuth.PasswordHash, password);
    if (verifyResult == PasswordVerificationResult.Failed)
      return new AuthResult(false, "Invalid email or password.");

    return new AuthResult(true, UserAuth: userAuth);
  }

  // Step 2: Verify OTP from database                                                                                                                                                                    
  public async Task<AuthResult> VerifyOtpAsync(Guid userId, string otp)
  {
    var userAuth = await _db.UsersAuth
        .Include(ua => ua.User)
            .ThenInclude(u => u!.Role)
        .Include(ua => ua.User)
            .ThenInclude(u => u!.Department)
        .FirstOrDefaultAsync(ua => ua.UserId == userId);

    if (userAuth?.User == null || !userAuth.User.IsActive)
      return new AuthResult(false, "User not found or inactive.");

    if (userAuth.User.Role?.Name == null)
      return new AuthResult(false, "User has no assigned role.");

    if (string.IsNullOrWhiteSpace(userAuth.Otp) || userAuth.Otp != otp.Trim())
      return new AuthResult(false, "Invalid OTP.");

    // Optional: clear or rotate OTP after successful verification
    userAuth.Otp = string.Empty;
    userAuth.UpdatedAt = DateTime.UtcNow;
    await _db.SaveChangesAsync();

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