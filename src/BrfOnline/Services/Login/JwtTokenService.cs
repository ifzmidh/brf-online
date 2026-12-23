using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BrfOnline.Services.Login;

/// <summary>
/// Menyediakan SymmetricSecurityKey konsisten untuk penerbitan dan validasi JWT.
/// Jika Jwt:SigningKey kosong di Development, key ephemeral 256-bit dibuat otomatis per proses.
/// </summary>
public sealed class JwtSigningKeyProvider
{
    public SymmetricSecurityKey SecurityKey { get; }

    public JwtSigningKeyProvider(IOptions<JwtOptions> options, IHostEnvironment env)
    {
        var rawKey = options.Value.SigningKey;
        if (string.IsNullOrWhiteSpace(rawKey))
        {
            if (!env.IsDevelopment())
            {
                throw new InvalidOperationException(
                    "Jwt:SigningKey wajib dikonfigurasi (minimal 32 karakter) pada environment non-Development.");
            }

            SecurityKey = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32));
            return;
        }

        var keyBytes = Encoding.UTF8.GetBytes(rawKey);
        if (keyBytes.Length < 32)
        {
            throw new InvalidOperationException("Jwt:SigningKey minimal 32 byte (256 bit) untuk HS256.");
        }

        SecurityKey = new SymmetricSecurityKey(keyBytes);
    }
}

public sealed class JwtTokenService(
    IOptions<JwtOptions> options,
    JwtSigningKeyProvider keyProvider)
{
    private readonly JwtOptions _opt = options.Value;

    public (string AccessToken, DateTime ExpiresAtUtc) CreateToken(IEnumerable<Claim> claims)
    {
        var now = DateTime.UtcNow;
        var minutes = Math.Clamp(_opt.AccessTokenMinutes, 5, 1440);
        var expiresAt = now.AddMinutes(minutes);

        var credentials = new SigningCredentials(keyProvider.SecurityKey, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _opt.Issuer,
            audience: _opt.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
