using Usuarios.Api.Data;
using Usuarios.Api.DTOs;
using Usuarios.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Usuarios.Api.Controllers;

[ApiController]
[Route("api/perfiles/internal")]
[Authorize(AuthenticationSchemes = "InternalKey")]
public sealed class InternalProfilesController(UsuariosDbContext db, ILogger<InternalProfilesController> logger, IConfiguration configuration, IWebHostEnvironment environment) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreateProfileRequest request, CancellationToken cancellationToken)
    {
        var testDelay = environment.IsDevelopment()
            ? configuration.GetValue<int>("Development:TestDelayMilliseconds", 0)
            : 0;
        if (testDelay > 0)
            await Task.Delay(Math.Clamp(testDelay, 0, 60000), cancellationToken);

        if (request.UserId == Guid.Empty)
            return BadRequest(new { mensaje = "UserId es obligatorio." });

        var existing = await db.Profiles.SingleOrDefaultAsync(x => x.UserId == request.UserId);
        if (existing is not null) return Ok(ToResponse(existing));

        var profile = new Profile
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            FullName = request.FullName.Trim(),
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        db.Profiles.Add(profile);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            logger.LogWarning("Posible creación concurrente del perfil {UserId}; error {ErrorType}.", request.UserId, ex.GetType().Name);
            var saved = await db.Profiles.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == request.UserId);
            if (saved is not null) return Ok(ToResponse(saved));
            throw;
        }

        return Created($"/api/perfiles/{profile.UserId}", ToResponse(profile));
    }

    private static ProfileResponse ToResponse(Profile profile) =>
        new(profile.UserId, profile.FullName, profile.Phone, profile.Address, profile.CreatedAtUtc, profile.UpdatedAtUtc);
}
