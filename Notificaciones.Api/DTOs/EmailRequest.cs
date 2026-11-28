using System.ComponentModel.DataAnnotations;

namespace Notificaciones.Api.DTOs;

public sealed class EmailRequest
{
    [Required, EmailAddress, StringLength(256)] public string To { get; init; } = string.Empty;
    [Required, StringLength(200)] public string Subject { get; init; } = string.Empty;
    [Required, StringLength(20000)] public string HtmlBody { get; init; } = string.Empty;
    [StringLength(20000)] public string? TextBody { get; init; }
}
