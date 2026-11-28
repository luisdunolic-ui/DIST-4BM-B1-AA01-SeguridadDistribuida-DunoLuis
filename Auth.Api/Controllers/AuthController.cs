using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Auth.Api.DTOs;
using Auth.Api.Data;
using Auth.Api.Models;
using Auth.Api.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace Auth.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    UserManager<AppUser> userManager,
    AuthDbContext db,
    SignInManager<AppUser> signInManager,
    IUsuariosApiClient usuariosClient,
    INotificacionesApiClient notificacionesClient,
    IJwtTokenService tokenService,
    IConfiguration configuration,
    ILogger<AuthController> logger) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await userManager.FindByEmailAsync(email) is not null)
            return Conflict(new { mensaje = "No fue posible registrar la cuenta con los datos proporcionados." });

        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            FullName = request.FullName.Trim(),
            EmailConfirmed = false,
            IsActive = false,
            ProvisioningCompleted = false
        };

        var creation = await userManager.CreateAsync(user, request.Password);
        if (!creation.Succeeded)
            return BadRequest(new { mensaje = "Los datos de registro no cumplen las validaciones.", errores = creation.Errors.Select(x => x.Description) });

        var roleResult = await userManager.AddToRoleAsync(user, "Cliente");
        if (!roleResult.Succeeded)
        {
            await userManager.DeleteAsync(user);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { mensaje = "No se pudo asignar el rol inicial. El registro fue revertido." });
        }

        try
        {
            await CompleteProvisioningAsync(user, cancellationToken);
        }
        catch (RemoteApiException ex)
        {
            logger.LogError("Provisionamiento pendiente para usuario {UserId}. Servicio {Service}; tipo {Kind}.", user.Id, ex.Service, ex.Kind);
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                codigo = "PROFILE_PROVISIONING_PENDING",
                mensaje = "La cuenta quedó pendiente y deshabilitada porque no se pudo crear el perfil. No intentes registrarte otra vez; un administrador podrá reintentar el provisionamiento.",
                servicio = ex.Service,
                tipo = ex.Kind
            });
        }

        try
        {
            await notificacionesClient.SendAsync(email, "Bienvenido al sistema",
                $"<p>Hola {HtmlEncoder.Default.Encode(user.FullName)}, tu cuenta fue creada correctamente.</p>",
                $"Hola {user.FullName}, tu cuenta fue creada correctamente.", cancellationToken);
        }
        catch (RemoteApiException ex)
        {
            logger.LogWarning("No se pudo enviar el correo de bienvenida para {UserId}. Servicio {Service}; tipo {Kind}.", user.Id, ex.Service, ex.Kind);
        }

        return Created("/api/auth/login", new { mensaje = "Registro completado. Ya puedes iniciar sesión con tu correo y contraseña.", usuarioId = user.Id, rol = "Cliente" });
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsActive || !user.ProvisioningCompleted)
            return Unauthorized(new { mensaje = "Credenciales inválidas o cuenta no disponible." });

        var result = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!result.Succeeded)
            return Unauthorized(new { mensaje = "Credenciales inválidas o cuenta no disponible." });

        return Ok(await tokenService.CreateAsync(user));
    }

    [AllowAnonymous]
    [HttpGet("google")]
    public IActionResult GoogleLogin()
    {
        if (string.IsNullOrWhiteSpace(configuration["Google:ClientId"]) ||
            string.IsNullOrWhiteSpace(configuration["Google:ClientSecret"]))
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { mensaje = "Google OpenID Connect no está configurado. Agrega las credenciales OAuth en User Secrets." });

        var callbackUrl = Url.Action(nameof(GoogleCallback), "Auth") ?? "/api/auth/google/callback";
        var properties = signInManager.ConfigureExternalAuthenticationProperties("Google", callbackUrl);
        return Challenge(properties, "Google");
    }

    [AllowAnonymous]
    [HttpGet("google/callback")]
    public async Task<IActionResult> GoogleCallback(CancellationToken cancellationToken)
    {
        var info = await signInManager.GetExternalLoginInfoAsync();
        if (info is null)
            return Unauthorized(new { mensaje = "No se pudo validar la respuesta de Google." });

        var email = info.Principal.FindFirstValue(ClaimTypes.Email)
                    ?? info.Principal.FindFirstValue("email");
        var subject = info.ProviderKey;
        var verified = info.Principal.FindFirstValue("email_verified");
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(subject) ||
            !string.Equals(verified, "true", StringComparison.OrdinalIgnoreCase))
            return Unauthorized(new { mensaje = "Google no entregó una identidad con correo verificado." });

        var user = await userManager.FindByLoginAsync(info.LoginProvider, subject);
        if (user is null)
        {
            if (await userManager.FindByEmailAsync(email) is not null)
                return Conflict(new { mensaje = "Ya existe una cuenta local con ese correo. Por seguridad, no se vinculan identidades externas automáticamente." });

            user = new AppUser
            {
                Id = Guid.NewGuid(),
                UserName = email.Trim().ToLowerInvariant(),
                Email = email.Trim().ToLowerInvariant(),
                FullName = info.Principal.FindFirstValue(ClaimTypes.Name) ?? email,
                EmailConfirmed = true,
                IsActive = false,
                ProvisioningCompleted = false
            };

            var createResult = await userManager.CreateAsync(user);
            if (!createResult.Succeeded)
                return BadRequest(new { mensaje = "No se pudo crear la identidad local.", errores = createResult.Errors.Select(x => x.Description) });

            var roleResult = await userManager.AddToRoleAsync(user, "Cliente");
            if (!roleResult.Succeeded)
            {
                await userManager.DeleteAsync(user);
                return StatusCode(500, new { mensaje = "No se pudo asignar el rol inicial." });
            }

            var loginResult = await userManager.AddLoginAsync(user, info);
            if (!loginResult.Succeeded)
            {
                await userManager.DeleteAsync(user);
                return Conflict(new { mensaje = "No se pudo vincular la identidad externa." });
            }
        }

        if (!user.ProvisioningCompleted)
        {
            try
            {
                await CompleteProvisioningAsync(user, cancellationToken);
            }
            catch (RemoteApiException ex)
            {
                logger.LogError("Provisionamiento Google pendiente para usuario {UserId}. Servicio {Service}; tipo {Kind}.", user.Id, ex.Service, ex.Kind);
                return StatusCode(503, new { mensaje = "La identidad fue validada, pero el perfil sigue pendiente. No se emitió JWT.", servicio = ex.Service, tipo = ex.Kind });
            }
        }

        if (!user.IsActive)
            return Unauthorized(new { mensaje = "La cuenta está deshabilitada." });

        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        var token = await tokenService.CreateAsync(user);
        return Ok(new { autenticacion = "Google/OpenID Connect", usuarioId = user.Id, token.AccessToken, token.TokenType, token.ExpiresAtUtc, token.Roles });
    }

    [AllowAnonymous]
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        const string genericMessage = "Si el correo está registrado y la cuenta está habilitada, recibirás instrucciones para restablecer la contraseña.";
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsActive || !user.ProvisioningCompleted)
            return Ok(new { mensaje = genericMessage });

        var recoveryToken = await userManager.GeneratePasswordResetTokenAsync(user);
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(recoveryToken));
        var baseUrl = configuration["PublicBaseUrl"]?.TrimEnd('/') ?? "https://localhost:7101";
        var link = $"{baseUrl}/reset-password.html#email={Uri.EscapeDataString(user.Email!)}&token={Uri.EscapeDataString(encodedToken)}";
        var safeLink = HtmlEncoder.Default.Encode(link);
        var safeName = HtmlEncoder.Default.Encode(user.FullName);
        var attempt = new RecoveryAttempt
        {
            UserId = user.Id,
            Status = "Pendiente",
            RequestedAtUtc = DateTime.UtcNow
        };
        db.RecoveryAttempts.Add(attempt);
        await db.SaveChangesAsync(cancellationToken);

        try
        {
            await notificacionesClient.SendAsync(user.Email!, "Restablecimiento de contraseña",
                $"<p>Hola {safeName}.</p><p>Solicitaste restablecer tu contraseña. El enlace es de un solo uso y expira.</p><p><a href=\"{safeLink}\">Restablecer contraseña</a></p><p>Si no solicitaste este cambio, ignora este mensaje.</p>",
                $"Hola {user.FullName}. Restablece tu contraseña mediante este enlace (un solo uso): {link}", cancellationToken);
            attempt.Status = "Enviado";
            attempt.CompletedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (RemoteApiException ex)
        {
            attempt.Status = "Fallido";
            attempt.ErrorCode = ex.Kind;
            attempt.CompletedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
            logger.LogWarning("Falló el envío de recuperación para usuario {UserId}. Servicio {Service}; tipo {Kind}; intento {AttemptId}.", user.Id, ex.Service, ex.Kind, attempt.Id);
        }

        return Ok(new { mensaje = genericMessage });
    }

    [AllowAnonymous]
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
    {
        byte[] tokenBytes;
        try
        {
            tokenBytes = WebEncoders.Base64UrlDecode(request.Token);
        }
        catch (FormatException)
        {
            return BadRequest(new { mensaje = "El token de recuperación no es válido." });
        }

        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsActive)
            return BadRequest(new { mensaje = "No se pudo restablecer la contraseña. Solicita un nuevo enlace." });

        var decodedToken = Encoding.UTF8.GetString(tokenBytes);
        var result = await userManager.ResetPasswordAsync(user, decodedToken, request.NewPassword);
        if (!result.Succeeded)
            return BadRequest(new { mensaje = "El token venció, fue alterado o ya se utilizó; solicita uno nuevo.", errores = result.Errors.Select(x => x.Description) });

        return Ok(new { mensaje = "Contraseña restablecida. Ya puedes iniciar sesión." });
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        var user = await GetCurrentUserAsync();
        if (user is null) return Unauthorized();

        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
            return BadRequest(new { mensaje = "No se pudo cambiar la contraseña. Verifica la contraseña actual y las nuevas reglas.", errores = result.Errors.Select(x => x.Description) });

        return Ok(new { mensaje = "Contraseña actualizada correctamente." });
    }

    [Authorize(Roles = "Administrador")]
    [HttpGet("admin/users")]
    public async Task<IActionResult> ListUsers()
    {
        var users = await userManager.Users.OrderBy(x => x.Email).ToListAsync();
        var result = new List<object>();
        foreach (var user in users)
        {
            result.Add(new
            {
                user.Id,
                user.FullName,
                user.Email,
                user.IsActive,
                user.ProvisioningCompleted,
                Roles = await userManager.GetRolesAsync(user)
            });
        }
        return Ok(result);
    }

    [Authorize(Roles = "Administrador")]
    [HttpPut("admin/users/{id:guid}/role")]
    public async Task<IActionResult> ChangeRole(Guid id, ChangeRoleRequest request)
    {
        var role = request.Role.Trim();
        if (role is not ("Cliente" or "Administrador"))
            return BadRequest(new { mensaje = "Los roles permitidos son Cliente y Administrador." });

        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null) return NotFound();

        if (user.IsActive && await userManager.IsInRoleAsync(user, "Administrador") && role != "Administrador" && await IsLastActiveAdministratorAsync())
            return Conflict(new { mensaje = "No se puede retirar el rol al último Administrador activo." });

        var existingRoles = await userManager.GetRolesAsync(user);
        var remove = await userManager.RemoveFromRolesAsync(user, existingRoles);
        if (!remove.Succeeded) return StatusCode(500, new { mensaje = "No se pudieron actualizar los roles." });
        var add = await userManager.AddToRoleAsync(user, role);
        if (!add.Succeeded) return StatusCode(500, new { mensaje = "No se pudo asignar el nuevo rol." });

        await userManager.UpdateSecurityStampAsync(user);
        return Ok(new { mensaje = "Rol actualizado. Los tokens anteriores dejan de ser válidos; el usuario debe iniciar sesión nuevamente.", usuarioId = user.Id, rol = role });
    }

    [Authorize(Roles = "Administrador")]
    [HttpPut("admin/users/{id:guid}/status")]
    public async Task<IActionResult> ChangeStatus(Guid id, ChangeStatusRequest request)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null) return NotFound();
        if (request.IsActive && !user.ProvisioningCompleted)
            return Conflict(new { mensaje = "No se puede activar una cuenta cuyo perfil no está provisionado." });
        if (!request.IsActive && user.IsActive && await userManager.IsInRoleAsync(user, "Administrador") && await IsLastActiveAdministratorAsync())
            return Conflict(new { mensaje = "No se puede deshabilitar al último Administrador activo." });

        user.IsActive = request.IsActive;
        await userManager.UpdateAsync(user);
        await userManager.UpdateSecurityStampAsync(user);
        return Ok(new { mensaje = "Estado actualizado. Los tokens de una cuenta deshabilitada o con roles modificados se rechazan.", usuarioId = user.Id, user.IsActive });
    }

    [Authorize(Roles = "Administrador")]
    [HttpPost("admin/users/{id:guid}/retry-provisioning")]
    public async Task<IActionResult> RetryProvisioning(Guid id, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null) return NotFound();
        if (user.ProvisioningCompleted) return Conflict(new { mensaje = "El perfil ya fue provisionado." });
        try
        {
            await CompleteProvisioningAsync(user, cancellationToken);
            return Ok(new { mensaje = "Perfil creado y cuenta activada.", usuarioId = user.Id });
        }
        catch (RemoteApiException ex)
        {
            return StatusCode(503, new { mensaje = "El perfil sigue pendiente; la cuenta continúa deshabilitada.", servicio = ex.Service, tipo = ex.Kind });
        }
    }

    [Authorize(AuthenticationSchemes = "InternalKey")]
    [HttpPost("internal/validate-access")]
    public async Task<ActionResult<ValidateAccessResponse>> ValidateAccess(ValidateAccessRequest request)
    {
        if (!Guid.TryParse(request.UserId, out var id)) return Ok(new ValidateAccessResponse(false));
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null || !user.IsActive || !user.ProvisioningCompleted)
            return Ok(new ValidateAccessResponse(false));

        var currentRoles = (await userManager.GetRolesAsync(user)).OrderBy(x => x).ToArray();
        var tokenRoles = (request.Roles ?? []).OrderBy(x => x).ToArray();
        return Ok(new ValidateAccessResponse(currentRoles.SequenceEqual(tokenRoles, StringComparer.Ordinal)));
    }

    private async Task CompleteProvisioningAsync(AppUser user, CancellationToken cancellationToken)
    {
        if (user.ProvisioningCompleted) return;
        await usuariosClient.CreateProfileAsync(user.Id, user.FullName, cancellationToken);
        user.ProvisioningCompleted = true;
        user.IsActive = true;
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
            throw new InvalidOperationException("El perfil se creó, pero no se pudo activar la identidad local.");
    }

    private async Task<bool> IsLastActiveAdministratorAsync()
    {
        var admins = await userManager.GetUsersInRoleAsync("Administrador");
        return admins.Count(x => x.IsActive && x.ProvisioningCompleted) <= 1;
    }

    private async Task<AppUser?> GetCurrentUserAsync()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return id is null ? null : await userManager.FindByIdAsync(id);
    }
}
