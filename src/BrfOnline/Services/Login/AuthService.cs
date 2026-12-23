using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BrfOnline.Auth;
using BrfOnline.Data;
using BrfOnline.Dtos;
using BrfOnline.Entities;
using BrfOnline.Validation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BrfOnline.Services.Login;

public record AuthResult(bool Success, string? ErrorMessage = null, UsersAuth? UserAuth = null);

public sealed class AuthService(
    IDbContextFactory<AppDbContext> dbFactory,
    IPasswordHasher<UsersAuth> passwordHasher,
    JwtTokenService jwtTokenService)
{
    private static readonly TimeSpan OtpLifetime = TimeSpan.FromMinutes(5);
    private static readonly LoginRequestValidator LoginValidator = new();
    private static readonly VerifyOtpRequestValidator VerifyOtpValidator = new();
    private static readonly ForgotPasswordRequestValidator ForgotPasswordValidator = new();
    private static readonly ResetPasswordRequestValidator ResetPasswordValidator = new();

    public async Task<ApiResult<LoginResponse>> RequestLoginOtpAsync(
        LoginRequest request,
        CancellationToken ct = default)
    {
        var validation = LoginValidator.Validate(request);
        if (!validation.IsValid)
        {
            return ApiResult<LoginResponse>.Failure(
                422,
                "Validasi login gagal.",
                ValidationHelpers.ToErrorDictionary(validation));
        }

        var email = NormalizeEmail(request.Email);
        await using var db = await dbFactory.CreateDbContextAsync(ct);

        var userAuth = await QueryUserAuth(db, asNoTracking: false)
            .FirstOrDefaultAsync(ua => ua.Email == email, ct);

        if (userAuth?.User is null || !userAuth.User.IsActive)
        {
            return ApiResult<LoginResponse>.Failure(401, "Email atau kata sandi salah, atau akun tidak aktif.");
        }

        if (string.IsNullOrWhiteSpace(userAuth.User.Role?.Name))
        {
            return ApiResult<LoginResponse>.Failure(403, "Akun belum memiliki role yang valid.");
        }

        var verifyResult = passwordHasher.VerifyHashedPassword(userAuth, userAuth.PasswordHash, request.Password);
        if (verifyResult == PasswordVerificationResult.Failed)
        {
            return ApiResult<LoginResponse>.Failure(401, "Email atau kata sandi salah, atau akun tidak aktif.");
        }

        var expiresAt = EnsureDatabaseOtp(userAuth);
        await db.SaveChangesAsync(ct);

        return ApiResult<LoginResponse>.Success(new LoginResponse
        {
            RequiresOtp = true,
            UserId = userAuth.UserId,
            Email = userAuth.Email,
            Message = "Kredensial valid. Silakan verifikasi kode OTP dari database.",
            ExpiresAtUtc = expiresAt
        });
    }

    public async Task<ApiResult<AuthTokenResponse>> VerifyLoginOtpAsync(
        VerifyOtpRequest request,
        CancellationToken ct = default)
    {
        var validation = VerifyOtpValidator.Validate(request);
        if (!validation.IsValid)
        {
            return ApiResult<AuthTokenResponse>.Failure(
                422,
                "Validasi OTP gagal.",
                ValidationHelpers.ToErrorDictionary(validation));
        }

        var email = NormalizeEmail(request.Email);
        await using var db = await dbFactory.CreateDbContextAsync(ct);

        var userAuth = await QueryUserAuth(db, asNoTracking: false)
            .FirstOrDefaultAsync(ua => ua.Email == email, ct);

        var otpError = ValidateStoredOtp(userAuth, request.Otp);
        if (otpError is not null)
        {
            return ApiResult<AuthTokenResponse>.Failure(401, otpError);
        }

        ClearOtp(userAuth!);
        await db.SaveChangesAsync(ct);

        var claims = BuildClaims(userAuth!);
        var (token, expiresAt) = jwtTokenService.CreateToken(claims);

        return ApiResult<AuthTokenResponse>.Success(new AuthTokenResponse
        {
            AccessToken = token,
            TokenType = "Bearer",
            ExpiresAtUtc = expiresAt,
            User = MapUserInfo(userAuth!, claims)
        });
    }

    public async Task<ApiResult<ForgotPasswordResponse>> RequestPasswordResetOtpAsync(
        ForgotPasswordRequest request,
        CancellationToken ct = default)
    {
        var validation = ForgotPasswordValidator.Validate(request);
        if (!validation.IsValid)
        {
            return ApiResult<ForgotPasswordResponse>.Failure(
                422,
                "Validasi email gagal.",
                ValidationHelpers.ToErrorDictionary(validation));
        }

        var email = NormalizeEmail(request.Email);
        await using var db = await dbFactory.CreateDbContextAsync(ct);

        var userAuth = await QueryUserAuth(db, asNoTracking: false)
            .FirstOrDefaultAsync(ua => ua.Email == email, ct);

        DateTime? expiresAt = null;
        if (userAuth?.User is not null && userAuth.User.IsActive)
        {
            expiresAt = EnsureDatabaseOtp(userAuth, forceRotate: true);
            await db.SaveChangesAsync(ct);
        }

        return ApiResult<ForgotPasswordResponse>.Success(new ForgotPasswordResponse
        {
            Message = "Jika email terdaftar dan aktif, OTP reset kata sandi telah disiapkan di database.",
            ExpiresAtUtc = expiresAt
        });
    }

    public async Task<ApiResult<bool>> ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken ct = default)
    {
        var validation = ResetPasswordValidator.Validate(request);
        if (!validation.IsValid)
        {
            return ApiResult<bool>.Failure(
                422,
                "Validasi reset kata sandi gagal.",
                ValidationHelpers.ToErrorDictionary(validation));
        }

        var email = NormalizeEmail(request.Email);
        await using var db = await dbFactory.CreateDbContextAsync(ct);

        var userAuth = await QueryUserAuth(db, asNoTracking: false)
            .FirstOrDefaultAsync(ua => ua.Email == email, ct);

        var otpError = ValidateStoredOtp(userAuth, request.Otp);
        if (otpError is not null)
        {
            return ApiResult<bool>.Failure(401, otpError);
        }

        userAuth!.PasswordHash = passwordHasher.HashPassword(userAuth, request.NewPassword);
        ClearOtp(userAuth);
        await db.SaveChangesAsync(ct);

        return ApiResult<bool>.Success(true);
    }

    public async Task<AuthResult> ValidateCredentialsAsync(string email, string password, CancellationToken ct = default)
    {
        var normalized = NormalizeEmail(email);
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var userAuth = await QueryUserAuth(db, asNoTracking: true)
            .FirstOrDefaultAsync(ua => ua.Email == normalized, ct);

        if (userAuth?.User == null || !userAuth.User.IsActive)
            return new AuthResult(false, "Invalid email or inactive account.");

        if (userAuth.User.Role?.Name == null)
            return new AuthResult(false, "User has no assigned role.");

        var verifyResult = passwordHasher.VerifyHashedPassword(userAuth, userAuth.PasswordHash, password);
        if (verifyResult == PasswordVerificationResult.Failed)
            return new AuthResult(false, "Invalid email or password.");

        return new AuthResult(true, UserAuth: userAuth);
    }

    public async Task<AuthResult> VerifyOtpAsync(Guid userId, string otp, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var userAuth = await QueryUserAuth(db, asNoTracking: false)
            .FirstOrDefaultAsync(ua => ua.UserId == userId, ct);

        var otpError = ValidateStoredOtp(userAuth, otp);
        if (otpError is not null)
        {
            return new AuthResult(false, otpError);
        }

        ClearOtp(userAuth!);
        await db.SaveChangesAsync(ct);

        return new AuthResult(true, UserAuth: userAuth);
    }

    public ClaimsPrincipal BuildClaimsPrincipal(UsersAuth userAuth, string authenticationScheme)
    {
        var identity = new ClaimsIdentity(BuildClaims(userAuth), authenticationScheme);
        return new ClaimsPrincipal(identity);
    }

    private static IQueryable<UsersAuth> QueryUserAuth(AppDbContext db, bool asNoTracking)
    {
        IQueryable<UsersAuth> q = db.UsersAuth
            .Include(ua => ua.User)
                .ThenInclude(u => u!.Role)
            .Include(ua => ua.User)
                .ThenInclude(u => u!.Department);

        return asNoTracking ? q.AsNoTracking() : q;
    }

    private static DateTime EnsureDatabaseOtp(UsersAuth userAuth, bool forceRotate = false)
    {
        var now = DateTime.UtcNow;
        var hasValidExistingOtp = !forceRotate &&
                                  !string.IsNullOrWhiteSpace(userAuth.Otp) &&
                                  (!userAuth.OtpExpiresAt.HasValue || userAuth.OtpExpiresAt.Value > now);

        if (hasValidExistingOtp)
        {
            if (!userAuth.OtpExpiresAt.HasValue)
            {
                userAuth.OtpExpiresAt = now.Add(OtpLifetime);
                userAuth.UpdatedAt = now;
            }

            return userAuth.OtpExpiresAt.Value;
        }

        var otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        var expiresAt = now.Add(OtpLifetime);
        userAuth.Otp = otp;
        userAuth.OtpExpiresAt = expiresAt;
        userAuth.UpdatedAt = now;
        return expiresAt;
    }

    private static void ClearOtp(UsersAuth userAuth)
    {
        userAuth.Otp = string.Empty;
        userAuth.OtpExpiresAt = null;
        userAuth.UpdatedAt = DateTime.UtcNow;
    }

    private static string? ValidateStoredOtp(UsersAuth? userAuth, string otp)
    {
        if (userAuth?.User is null || !userAuth.User.IsActive)
        {
            return "Akun tidak ditemukan atau tidak aktif.";
        }

        if (string.IsNullOrWhiteSpace(userAuth.User.Role?.Name))
        {
            return "Akun belum memiliki role yang valid.";
        }

        if (string.IsNullOrWhiteSpace(userAuth.Otp) ||
            !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(userAuth.Otp),
                Encoding.UTF8.GetBytes(otp.Trim())))
        {
            return "Kode OTP tidak valid.";
        }

        if (userAuth.OtpExpiresAt.HasValue && userAuth.OtpExpiresAt.Value < DateTime.UtcNow)
        {
            return "Kode OTP sudah kadaluarsa. Silakan login ulang untuk membuat OTP baru.";
        }

        return null;
    }

    private static List<Claim> BuildClaims(UsersAuth userAuth)
    {
        var user = userAuth.User!;
        var roleName = user.Role!.Name;
        var roleCode = user.Role.Code;
        var deptCode = user.Department?.Code ?? string.Empty;
        var deptName = user.Department?.Name ?? string.Empty;

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, userAuth.Email),
            new(ClaimTypes.Role, roleName),
            new("RoleCode", roleCode),
            new("department_id", deptCode),
            new("department_name", deptName),
            new("DepartmentId", user.DepartmentId.ToString())
        };

        var permissions = Permissions.GetForRole(roleCode);
        if (permissions.Length == 0)
        {
            permissions = Permissions.GetForRole(roleName);
        }

        foreach (var permission in permissions)
        {
            claims.Add(new Claim(Permissions.ClaimType, permission));
        }

        return claims;
    }

    private static AuthUserInfo MapUserInfo(UsersAuth userAuth, IEnumerable<Claim> claims)
    {
        var user = userAuth.User!;
        return new AuthUserInfo
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = userAuth.Email,
            RoleCode = user.Role?.Code ?? string.Empty,
            RoleName = user.Role?.Name ?? string.Empty,
            DepartmentId = user.DepartmentId,
            DepartmentCode = user.Department?.Code ?? string.Empty,
            DepartmentName = user.Department?.Name ?? string.Empty,
            Permissions = claims
                .Where(c => c.Type == Permissions.ClaimType)
                .Select(c => c.Value)
                .ToArray()
        };
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
