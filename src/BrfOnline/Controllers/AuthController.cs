using System.Security.Claims;
using BrfOnline.Auth;
using BrfOnline.Dtos;
using BrfOnline.Routing;
using BrfOnline.Services.Login;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrfOnline.Controllers;

[Route(AppRoutes.ApiAuth)]
public sealed class AuthController(AuthService authService) : ApiControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
        => ToActionResult(await authService.RequestLoginOtpAsync(request, ct));

    [HttpPost("verify-otp")]
    [AllowAnonymous]
    public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequest request, CancellationToken ct)
        => ToActionResult(await authService.VerifyLoginOtpAsync(request, ct));

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken ct)
        => ToActionResult(await authService.RequestPasswordResetOtpAsync(request, ct));

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken ct)
        => ToActionResult(await authService.ResetPasswordAsync(request, ct));

    [HttpGet("me")]
    [Authorize]
    public IActionResult Me()
    {
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId);
        Guid.TryParse(User.FindFirstValue("DepartmentId"), out var deptId);

        return Ok(new AuthUserInfo
        {
            Id = userId,
            FullName = User.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
            Email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty,
            RoleCode = User.FindFirstValue("RoleCode") ?? string.Empty,
            RoleName = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty,
            DepartmentId = deptId,
            DepartmentCode = User.FindFirstValue("department_id") ?? string.Empty,
            DepartmentName = User.FindFirstValue("department_name") ?? string.Empty,
            Permissions = User.FindAll(Permissions.ClaimType).Select(c => c.Value).Distinct().ToArray()
        });
    }
}
