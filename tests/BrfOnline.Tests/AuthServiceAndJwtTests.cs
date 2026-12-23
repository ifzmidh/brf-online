using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using BrfOnline.Auth;
using BrfOnline.Controllers;
using BrfOnline.Data;
using BrfOnline.Dtos;
using BrfOnline.Entities;
using BrfOnline.Services.Login;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BrfOnline.Tests;

public class AuthServiceAndJwtTests
{
    private sealed class TestDbContextFactory(DbContextOptions<AppDbContext> options)
        : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() => new(options);
    }

    private sealed class StubHostEnvironment(string envName = "Development") : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = envName;
        public string ApplicationName { get; set; } = "BrfOnline.Tests";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static (AppDbContext Db, AuthService Service, JwtSigningKeyProvider KeyProvider, IOptions<JwtOptions> JwtOpt) CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"AuthJwtTest_{Guid.NewGuid():N}")
            .Options;
        var factory = new TestDbContextFactory(options);
        var jwtOpt = Options.Create(new JwtOptions
        {
            Issuer = "BrfOnline",
            Audience = "BrfOnline.Api",
            SigningKey = "TestSigningKey_ForJwtUnitTests_AtLeast32Bytes!",
            AccessTokenMinutes = 30
        });
        var keyProvider = new JwtSigningKeyProvider(jwtOpt, new StubHostEnvironment("Production"));
        var jwtService = new JwtTokenService(jwtOpt, keyProvider);
        var service = new AuthService(factory, new PasswordHasher<UsersAuth>(), jwtService);

        return (factory.CreateDbContext(), service, keyProvider, jwtOpt);
    }

    private static async Task SeedTestUsersAsync(AppDbContext db)
    {
        var hasher = new PasswordHasher<UsersAuth>();
        await DbSeeder.SeedAsync(db, hasher);

        var adminRole = await db.Roles.FirstAsync(r => r.Code == "ADMIN");
        var pemohonRole = await db.Roles.FirstAsync(r => r.Code == "PEMOHON");
        var prodDept = await db.Departements.FirstAsync(d => d.Code == "PROD");
        var itDept = await db.Departements.FirstAsync(d => d.Code == "IT-OPS");

        await EnsureTestUserAsync(db, hasher, "Hendra Gunawan", "hendra.gunawan@pertamina-placeholder.com", adminRole.Id, itDept.Id);
        await EnsureTestUserAsync(db, hasher, "Andi Wijaya", "andi.wijaya@pertamina-placeholder.com", pemohonRole.Id, prodDept.Id);
    }

    private static async Task EnsureTestUserAsync(
        AppDbContext db,
        IPasswordHasher<UsersAuth> hasher,
        string fullName,
        string email,
        Guid roleId,
        Guid deptId)
    {
        if (await db.UsersAuth.AnyAsync(a => a.Email == email))
        {
            return;
        }

        var user = new Users
        {
            Id = Guid.NewGuid(),
            FullName = fullName,
            IsActive = true,
            RoleId = roleId,
            DepartmentId = deptId
        };
        var auth = new UsersAuth
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Email = email,
            PasswordHash = string.Empty,
            Otp = "123456"
        };
        auth.PasswordHash = hasher.HashPassword(auth, DbSeeder.DefaultSeedPassword);
        db.Users.Add(user);
        db.UsersAuth.Add(auth);
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task LoginOtpAndVerifyOtp_UsesDatabaseOtp_IssuesJwtAndBlocksReplay()
    {
        var (db, service, keyProvider, jwtOpt) = CreateContext();
        await using var context = db;

        await SeedTestUsersAsync(db);

        // Wrong password -> 401
        var wrongPwd = await service.RequestLoginOtpAsync(new LoginRequest
        {
            Email = "hendra.gunawan@pertamina-placeholder.com",
            Password = "WrongPassword!"
        });
        Assert.False(wrongPwd.IsSuccess);
        Assert.Equal(401, wrongPwd.StatusCode);

        // Valid credentials -> keeps seeded DB OTP ("123456")
        var loginRes = await service.RequestLoginOtpAsync(new LoginRequest
        {
            Email = "hendra.gunawan@pertamina-placeholder.com",
            Password = DbSeeder.DefaultSeedPassword
        });
        Assert.True(loginRes.IsSuccess);
        Assert.True(loginRes.Data!.RequiresOtp);

        var storedAuth = await db.UsersAuth.AsNoTracking()
            .FirstAsync(a => a.Email == "hendra.gunawan@pertamina-placeholder.com");
        Assert.Equal("123456", storedAuth.Otp);

        // Wrong OTP -> 401
        var badOtp = await service.VerifyLoginOtpAsync(new VerifyOtpRequest
        {
            Email = "hendra.gunawan@pertamina-placeholder.com",
            Otp = "000000"
        });
        Assert.False(badOtp.IsSuccess);
        Assert.Equal(401, badOtp.StatusCode);

        // Valid DB OTP -> issues signed JWT with Admin permissions and clears OTP
        var tokenRes = await service.VerifyLoginOtpAsync(new VerifyOtpRequest
        {
            Email = "hendra.gunawan@pertamina-placeholder.com",
            Otp = storedAuth.Otp
        });
        Assert.True(tokenRes.IsSuccess);
        Assert.False(string.IsNullOrWhiteSpace(tokenRes.Data!.AccessToken));
        Assert.Equal("ADMIN", tokenRes.Data.User.RoleCode);
        Assert.Contains(Permissions.MasterDataAccess, tokenRes.Data.User.Permissions);

        // Validate JWT signature & claims
        var handler = new JwtSecurityTokenHandler();
        var principal = handler.ValidateToken(tokenRes.Data.AccessToken, new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOpt.Value.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOpt.Value.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = keyProvider.SecurityKey,
            ValidateLifetime = true
        }, out _);

        Assert.Equal("Hendra Gunawan", principal.FindFirstValue(ClaimTypes.Name));
        Assert.Contains(principal.FindAll(Permissions.ClaimType), c => c.Value == Permissions.CriteriaManage);

        // Replay same OTP -> 401
        var replay = await service.VerifyLoginOtpAsync(new VerifyOtpRequest
        {
            Email = "hendra.gunawan@pertamina-placeholder.com",
            Otp = storedAuth.Otp
        });
        Assert.False(replay.IsSuccess);
        Assert.Equal(401, replay.StatusCode);

        // Subsequent login when DB Otp is empty generates a fresh 6-digit OTP in DB
        var nextLogin = await service.RequestLoginOtpAsync(new LoginRequest
        {
            Email = "hendra.gunawan@pertamina-placeholder.com",
            Password = DbSeeder.DefaultSeedPassword
        });
        Assert.True(nextLogin.IsSuccess);
        var rotatedAuth = await db.UsersAuth.AsNoTracking()
            .FirstAsync(a => a.Email == "hendra.gunawan@pertamina-placeholder.com");
        Assert.Equal(6, rotatedAuth.Otp.Length);

        // AuthController.Me returns user info from principal
        var controller = new AuthController(service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = principal }
            }
        };
        var meResult = Assert.IsType<OkObjectResult>(controller.Me());
        var me = Assert.IsType<AuthUserInfo>(meResult.Value);
        Assert.Equal("hendra.gunawan@pertamina-placeholder.com", me.Email);
        Assert.Contains(Permissions.MasterDataAccess, me.Permissions);
    }

    [Fact]
    public async Task ExpiredOtp_IsRejectedAndPasswordResetUpdatesHash()
    {
        var (db, service, _, _) = CreateContext();
        await using var _ = db;

        await SeedTestUsersAsync(db);

        // Expired OTP check
        var auth = await db.UsersAuth.FirstAsync(a => a.Email == "andi.wijaya@pertamina-placeholder.com");
        auth.Otp = "654321";
        auth.OtpExpiresAt = DateTime.UtcNow.AddMinutes(-1);
        await db.SaveChangesAsync();

        var expired = await service.VerifyLoginOtpAsync(new VerifyOtpRequest
        {
            Email = "andi.wijaya@pertamina-placeholder.com",
            Otp = "654321"
        });
        Assert.False(expired.IsSuccess);
        Assert.Equal(401, expired.StatusCode);

        // Forgot password generates fresh DB OTP -> Reset password
        var forgot = await service.RequestPasswordResetOtpAsync(new ForgotPasswordRequest
        {
            Email = "andi.wijaya@pertamina-placeholder.com"
        });
        Assert.True(forgot.IsSuccess);

        var updatedAuth = await db.UsersAuth.AsNoTracking()
            .FirstAsync(a => a.Email == "andi.wijaya@pertamina-placeholder.com");
        Assert.Equal(6, updatedAuth.Otp.Length);

        var reset = await service.ResetPasswordAsync(new ResetPasswordRequest
        {
            Email = "andi.wijaya@pertamina-placeholder.com",
            Otp = updatedAuth.Otp,
            NewPassword = "NewPassword456!"
        });
        Assert.True(reset.IsSuccess);

        // Old password fails, new password works
        var oldLogin = await service.RequestLoginOtpAsync(new LoginRequest
        {
            Email = "andi.wijaya@pertamina-placeholder.com",
            Password = DbSeeder.DefaultSeedPassword
        });
        Assert.False(oldLogin.IsSuccess);

        var newLogin = await service.RequestLoginOtpAsync(new LoginRequest
        {
            Email = "andi.wijaya@pertamina-placeholder.com",
            Password = "NewPassword456!"
        });
        Assert.True(newLogin.IsSuccess);
    }
}
