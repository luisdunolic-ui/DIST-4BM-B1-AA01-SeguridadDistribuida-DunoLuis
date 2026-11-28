using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Auth.Api.DTOs;
using Auth.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace Auth.Api.Services;

public interface IJwtTokenService
{
    Task<TokenResponse> CreateAsync(AppUser user);
}

public sealed class JwtTokenService(
    IConfiguration configuration,
    UserManager<AppUser> userManager) : IJwtTokenService
{
    public async Task<TokenResponse> CreateAsync(AppUser user)
    {
        var roles = (await userManager.GetRolesAsync(user)).ToArray();
        var minutes = configuration.GetValue<int>("Jwt:Minutes", 15);
        var expires = DateTime.UtcNow.AddMinutes(Math.Clamp(minutes, 5, 60));
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new("name", user.FullName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        claims.AddRange(roles.Select(role => new Claim("role", role)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:Key"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"],
            audience: configuration["Jwt:Audience"],
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expires,
            signingCredentials: credentials);

        return new TokenResponse(new JwtSecurityTokenHandler().WriteToken(token), expires, "Bearer", roles);
    }
}
