namespace Auth.Api.Models;

public sealed class RecoveryAttempt
{
    public long Id { get; set; }
    public Guid UserId { get; set; }
    public string Status { get; set; } = "Pendiente";
    public string? ErrorCode { get; set; }
    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }
}
