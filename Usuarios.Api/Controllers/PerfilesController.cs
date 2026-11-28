using System.Security.Claims;
using Usuarios.Api.Data;
using Usuarios.Api.DTOs;
using Usuarios.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Usuarios.Api.Controllers;

[ApiController]
[Route("api/perfiles")]
[Authorize]
public sealed class PerfilesController(UsuariosDbContext db) : ControllerBase
{
    [HttpGet("me")]
    public async Task<ActionResult<ProfileResponse>> GetMine()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var profile = await db.Profiles.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == userId.Value);
        return profile is null ? NotFound(new { mensaje = "El perfil no existe." }) : Ok(ToResponse(profile));
    }

    [HttpPut("me")]
    public async Task<ActionResult<ProfileResponse>> UpdateMine(UpdateProfileRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var profile = await db.Profiles.SingleOrDefaultAsync(x => x.UserId == userId.Value);
        if (profile is null) return NotFound(new { mensaje = "El perfil no existe." });

        profile.FullName = request.FullName.Trim();
        profile.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        profile.Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim();
        profile.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Ok(ToResponse(profile));
    }

    [Authorize(Roles = "Administrador")]
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProfileResponse>>> ListAll()
    {
        var profiles = await db.Profiles.AsNoTracking().OrderBy(x => x.FullName).ToListAsync();
        return Ok(profiles.Select(ToResponse));
    }

    [Authorize(Roles = "Administrador")]
    [HttpGet("{userId:guid}")]
    public async Task<ActionResult<ProfileResponse>> GetByUserId(Guid userId)
    {
        var profile = await db.Profiles.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == userId);
        return profile is null ? NotFound(new { mensaje = "El perfil no existe." }) : Ok(ToResponse(profile));
    }

    private Guid? GetUserId()
    {
        var value = User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var id) ? id : null;
    }

    private static ProfileResponse ToResponse(Profile profile) =>
        new(profile.UserId, profile.FullName, profile.Phone, profile.Address, profile.CreatedAtUtc, profile.UpdatedAtUtc);
}
