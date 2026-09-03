using System.ComponentModel.DataAnnotations;

namespace EcomTemplate.Application.DTOs;

public class EmailRequestDto
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
}

public class VerifyEmailDto
{
    [Required]
    public string Token { get; set; } = string.Empty;
}

public class ResetPasswordDto
{
    [Required]
    public string Token { get; set; } = string.Empty;

    [Required, MinLength(8)]
    public string NewPassword { get; set; } = string.Empty;
}
