using System.ComponentModel.DataAnnotations;

namespace Usuarios.Api.DTOs;

public sealed class CreateProfileRequest
{
    [Required] public Guid UserId { get; init; }
    [Required, StringLength(150, MinimumLength = 3)] public string FullName { get; init; } = string.Empty;
}

public sealed class UpdateProfileRequest
{
    [Required, StringLength(150, MinimumLength = 3)] public string FullName { get; init; } = string.Empty;
    [StringLength(30)] public string? Phone { get; init; }
    [StringLength(250)] public string? Address { get; init; }
}

public sealed record ProfileResponse(Guid UserId, string FullName, string? Phone, string? Address, DateTime CreatedAtUtc, DateTime UpdatedAtUtc);
public sealed record ValidateAccessRequest(string UserId, string[] Roles);
public sealed record ValidateAccessResponse(bool IsValid);
