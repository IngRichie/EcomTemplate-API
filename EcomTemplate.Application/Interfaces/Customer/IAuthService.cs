using EcomTemplate.Application.DTOs;

public interface IAuthService
{
    // Email/password
    Task<AuthResponseDto> Register(CustomerDTO dto, string password);
    Task<AuthResponseDto> Login(LoginDto dto);
    Task RequestEmailVerification(string email);
    Task VerifyEmail(string token);
    Task ForgotPassword(string email);
    Task ResetPassword(string token, string newPassword);

    // Social login
    Task<AuthResponseDto> SocialLogin(SocialLoginDto dto);

    // Tokens
    Task<AuthResponseDto> RefreshToken(string refreshToken);
}
