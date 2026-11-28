using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Notificaciones.Api.Data;
using Notificaciones.Api.DTOs;
using Notificaciones.Api.Models;
using Notificaciones.Api.Services;

namespace Notificaciones.Api.Controllers;

[ApiController]
[Route("api/notificaciones")]
[Authorize(AuthenticationSchemes = "InternalKey")]
public sealed class NotificacionesController(
    NotificacionesDbContext db,
    IEmailSender emailSender,
    ILogger<NotificacionesController> logger) : ControllerBase
{
    [HttpPost("email")]
    public async Task<IActionResult> SendEmail(EmailRequest request)
    {
        var result = await emailSender.SendAsync(request.To, request.Subject, request.HtmlBody, request.TextBody);
        var delivery = new EmailDelivery
        {
            ToEmail = request.To,
            Subject = request.Subject,
            Status = result.Succeeded ? "Enviado" : "Fallido",
            ErrorCode = result.ErrorCode,
            CreatedAtUtc = DateTime.UtcNow,
            SentAtUtc = result.Succeeded ? DateTime.UtcNow : null
        };
        db.EmailDeliveries.Add(delivery);
        await db.SaveChangesAsync();

        if (!result.Succeeded)
        {
            logger.LogWarning("Envío de correo fallido. Registro {DeliveryId}; código {ErrorCode}.", delivery.Id, result.ErrorCode);
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { enviado = false, mensaje = "No fue posible enviar el correo. El intento quedó registrado.", codigo = result.ErrorCode });
        }

        return Ok(new { enviado = true, id = delivery.Id, estado = delivery.Status });
    }

    [HttpGet("health-db")]
    public async Task<IActionResult> DatabaseHealth()
    {
        var canConnect = await db.Database.CanConnectAsync();
        return canConnect ? Ok(new { baseDatos = "disponible" }) : StatusCode(503, new { baseDatos = "no disponible" });
    }
}
