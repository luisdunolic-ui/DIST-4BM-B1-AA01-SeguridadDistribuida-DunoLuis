using System.ComponentModel.DataAnnotations;

namespace Auth.Api.DTOs;

public sealed class RegisterRequest
{
    [Required, StringLength(150, MinimumLength = 3)] public string FullName { get; init; } = string.Empty;
    [Required, EmailAddress, StringLength(256)] public string Email { get; init; } = string.Empty;
    [Required, MinLength(12), StringLength(100)] public string Password { get; init; } = string.Empty;
    [Required, Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")] public string ConfirmPassword { get; init; } = string.Empty;
}

public sealed class LoginRequest
{
    [Required, EmailAddress] public string Email { get; init; } = string.Empty;
    [Required] public string Password { get; init; } = string.Empty;
}

public sealed class ForgotPasswordRequest
{
    [Required, EmailAddress] public string Email { get; init; } = string.Empty;
}

public sealed class ResetPasswordRequest
{
    [Required, EmailAddress] public string Email { get; init; } = string.Empty;
    [Required] public string Token { get; init; } = string.Empty;
    [Required, MinLength(12)] public string NewPassword { get; init; } = string.Empty;
    [Required, Compare(nameof(NewPassword))] public string ConfirmPassword { get; init; } = string.Empty;
}

public sealed class ChangePasswordRequest
{
    [Required] public string CurrentPassword { get; init; } = string.Empty;
    [Required, MinLength(12)] public string NewPassword { get; init; } = string.Empty;
    [Required, Compare(nameof(NewPassword))] public string ConfirmPassword { get; init; } = string.Empty;
}

public sealed class ChangeRoleRequest
{
    [Required] public string Role { get; init; } = string.Empty;
}

public sealed class ChangeStatusRequest
{
    public bool IsActive { get; init; }
}

public sealed record CreateProfileRequest(Guid UserId, string FullName);
public sealed record SendEmailRequest(string To, string Subject, string HtmlBody, string TextBody);
public sealed record ValidateAccessRequest(string UserId, string[] Roles);
public sealed record ValidateAccessResponse(bool IsValid);
public sealed record TokenResponse(string AccessToken, DateTime ExpiresAtUtc, string TokenType, string[] Roles);
