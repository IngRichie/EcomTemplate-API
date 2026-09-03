using Microsoft.AspNetCore.Mvc;
using EcomTemplate.Application.DTOs;
using EcomTemplate.Infrastructure.Exceptions;
using Microsoft.AspNetCore.Authorization;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _service;

    public AuthController(IAuthService service)
    {
        _service = service;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(
        [FromBody] CustomerDTO dto,
        [FromQuery] string password)
    {
        var result = await _service.Register(dto, password);
        return Ok(result);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        try
        {
            var result = await _service.Login(dto);
            return Ok(result);
        }
        catch (UnauthorizedException ex)
        {
            return Unauthorized(new
            {
                success = false,
                message = ex.Message
            });
        }
    }

    [HttpPost("request-email-verification")]
    [AllowAnonymous]
    public async Task<IActionResult> RequestEmailVerification([FromBody] EmailRequestDto dto)
    {
        await _service.RequestEmailVerification(dto.Email);
        return Ok(new
        {
            message = "If that email exists and is not verified, a verification link has been sent."
        });
    }

    [HttpPost("verify-email")]
    [AllowAnonymous]
    public async Task<IActionResult> VerifyEmail([FromBody] VerifyEmailDto dto)
    {
        try
        {
            await _service.VerifyEmail(dto.Token);
            return Ok(new
            {
                message = "Email verified successfully. You can now log in."
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword([FromBody] EmailRequestDto dto)
    {
        await _service.ForgotPassword(dto.Email);
        return Ok(new
        {
            message = "If that email exists, a password reset link has been sent."
        });
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
    {
        try
        {
            await _service.ResetPassword(dto.Token, dto.NewPassword);
            return Ok(new
            {
                message = "Password reset successfully. You can now log in."
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh([FromQuery] string refreshToken)
    {
        try
        {
            var result = await _service.RefreshToken(refreshToken);
            return Ok(result);
        }
        catch (UnauthorizedException ex)
        {
            return Unauthorized(new
            {
                success = false,
                message = ex.Message
            });
        }
    }
}
