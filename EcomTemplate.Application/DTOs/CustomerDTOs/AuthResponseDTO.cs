namespace EcomTemplate.Application.DTOs;

public class AuthResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;

    public int ExpiresIn { get; set; } // seconds

    public string? Message { get; set; }
    public bool RequiresEmailVerification { get; set; }
    public string? VerificationLink { get; set; }

    public CustomerDTO Customer { get; set; } = null!;
}
