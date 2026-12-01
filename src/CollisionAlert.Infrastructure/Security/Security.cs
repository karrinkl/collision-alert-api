using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CollisionAlert.Application.Abstractions;
using CollisionAlert.Application.Dtos;
using CollisionAlert.Domain;
using Isopoh.Cryptography.Argon2;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace CollisionAlert.Infrastructure.Security;

/// <summary>Хеширование паролей Argon2id. Требует пакет
/// Isopoh.Cryptography.Argon2, поэтому тестами не проверяется.</summary>
public sealed class Argon2IdPasswordHasher : IPasswordHasher
{
    private const int SaltLength = 16;
    private const int HashLength = 32;
    private const int Iterations = 4;
    private const int MemorySize = 64 * 1024;
    private const int DegreeOfParallelism = 2;

    public string Hash(string password)
    {
        var config = new Argon2Config
        {
            Type = Argon2Type.HybridAddressing,
            TimeCost = Iterations,
            MemoryCost = MemorySize,
            Lanes = DegreeOfParallelism,
            Threads = DegreeOfParallelism,
            Password = Encoding.UTF8.GetBytes(password),
            Salt = RandomNumberGenerator.GetBytes(SaltLength),
            HashLength = HashLength
        };
        return Argon2.Hash(config);
    }

    public bool Verify(string password, string passwordHash)
    {
        try
        {
            return Argon2.Verify(passwordHash, password);
        }
        catch
        {
            return false;
        }
    }
}

/// <summary>Выдача маркеров JWT. Требует пакет JwtBearer, поэтому тестами
/// не проверяется.</summary>
public sealed class JwtTokenService : ITokenService
{
    private readonly string _key;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly int _lifetimeSeconds;

    public JwtTokenService(IConfiguration configuration)
    {
        _key = configuration["Jwt:Key"] ??
            throw new InvalidOperationException("Не задан Jwt:Key.");
        _issuer = configuration["Jwt:Issuer"] ?? "collision-alert";
        _audience = configuration["Jwt:Audience"] ?? "collision-alert";
        _lifetimeSeconds = configuration.GetValue("Jwt:LifetimeSeconds", 28800);
    }

    public TokenResult Issue(Operator user)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Role, user.Role?.Code ?? string.Empty)
        };
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_key)),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(_issuer, _audience, claims,
            expires: DateTime.UtcNow.AddSeconds(_lifetimeSeconds),
            signingCredentials: credentials);
        return new TokenResult(new JwtSecurityTokenHandler().WriteToken(token),
            _lifetimeSeconds);
    }
}
