using EcomTemplate.Application.DTOs;
using EcomTemplate.Application.Interfaces;
using EcomTemplate.Domain.Entities;
using EcomTemplate.Infrastructure.Data;
using EcomTemplate.Infrastructure.Exceptions;
using EcomTemplate.Infrastructure.Options;
using EcomTemplate.Infrastructure.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;

namespace EcomTemplate.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly TokenService _tokenService;
    private readonly IEmailSender _emailSender;
    private readonly EmailOptions _emailOptions;
    private readonly PasswordHasher<CustomerAuth> _passwordHasher;

    public AuthService(
        AppDbContext db,
        TokenService tokenService,
        IEmailSender emailSender,
        IOptions<EmailOptions> emailOptions)
    {
        _db = db;
        _tokenService = tokenService;
        _emailSender = emailSender;
        _emailOptions = emailOptions.Value;
        _passwordHasher = new PasswordHasher<CustomerAuth>();
    }

    // =======================
    // REGISTER (EMAIL/PASSWORD)
    // =======================
   public async Task<AuthResponseDto> Register(CustomerDTO dto, string password)
{
    var existingProfile = await _db.CustomerProfiles
        .AsNoTracking()
        .FirstOrDefaultAsync(x => x.Email == dto.Email);

if (existingProfile != null)
{
    throw new InvalidOperationException("Email already registered.");
}

    var profile = new CustomerProfile
    {
        FirstName = dto.FirstName,
        LastName = dto.LastName,
        Email = dto.Email,
        Phone = dto.Phone,
        Role = "Customer",
        CreatedAt = DateTime.UtcNow
    };

    _db.CustomerProfiles.Add(profile);
    await _db.SaveChangesAsync();

    var auth = new CustomerAuth
    {
        CustomerProfileId = profile.CustomerProfileId
    };

    auth.PasswordHash = _passwordHasher.HashPassword(auth, password);
    auth.EmailVerificationToken = CreateToken();
    auth.EmailVerificationTokenExpiresAt = DateTime.UtcNow.AddHours(24);

    _db.CustomerAuths.Add(auth);
    await _db.SaveChangesAsync();

    var verificationLink = BuildFrontendLink("/verify-email", auth.EmailVerificationToken);
    await SendVerificationEmail(profile.Email!, verificationLink);

    return new AuthResponseDto
    {
        Message = "Account created. Check your email to verify your account before logging in.",
        RequiresEmailVerification = true,
        VerificationLink = verificationLink,
        Customer = new CustomerDTO
        {
            FirstName = profile.FirstName ?? string.Empty,
            LastName = profile.LastName ?? string.Empty,
            Email = profile.Email ?? string.Empty,
            Phone = profile.Phone ?? string.Empty,
            Role = profile.Role,
            CreatedAt = profile.CreatedAt
        }
    };
}

    // =======================
    // LOGIN (EMAIL/PASSWORD)
    // =======================
    public async Task<AuthResponseDto> Login(LoginDto dto)
    {
        var profile = await _db.CustomerProfiles
            .FirstOrDefaultAsync(x => x.Email == dto.Email) ?? throw new UnauthorizedException("Invalid email or password.");
            
        var auth = await _db.CustomerAuths
            .FirstOrDefaultAsync(x => x.CustomerProfileId == profile.CustomerProfileId) ?? throw new UnauthorizedException("Invalid email or password.");
            
        var verificationResult = _passwordHasher.VerifyHashedPassword(
            auth,
            auth.PasswordHash,
            dto.Password
        );

        if (verificationResult == PasswordVerificationResult.Failed)
            throw new UnauthorizedException("Invalid email or password.");

        if (auth.EmailVerifiedAt == null && string.IsNullOrWhiteSpace(auth.EmailVerificationToken))
        {
            auth.EmailVerifiedAt = auth.CreatedAt;
            await _db.SaveChangesAsync();
        }

        if (auth.EmailVerifiedAt == null)
            throw new UnauthorizedException("Please verify your email before logging in.");

        return await GenerateAuthResponse(profile, dto.RememberMe);
    }

    // =======================
    // SOCIAL LOGIN (GOOGLE / APPLE)
    // =======================
    public async Task<AuthResponseDto> SocialLogin(SocialLoginDto dto)
    {
        var socialUser = await _tokenService.VerifySocialToken(dto);

        var profile = await _db.CustomerProfiles
            .FirstOrDefaultAsync(x => x.Email == socialUser.Email);

        if (profile == null)
        {
            profile = new CustomerProfile
            {
                Email = socialUser.Email,
                FirstName = socialUser.FirstName,
                LastName = socialUser.LastName,
                Role = "Customer",
                CreatedAt = DateTime.UtcNow
            };

            _db.CustomerProfiles.Add(profile);
            await _db.SaveChangesAsync();
        }

        return await GenerateAuthResponse(profile, dto.RememberMe);
    }

    // =======================
    // REFRESH TOKEN
    // =======================
    public async Task<AuthResponseDto> RefreshToken(string refreshToken)
    {
        var token = await _db.RefreshTokens
            .Include(x => x.CustomerProfile)
            .FirstOrDefaultAsync(x => x.Token == refreshToken);

        if (token == null || token.CustomerProfile == null || token.IsRevoked || token.ExpiresAt < DateTime.UtcNow)
            throw new Exception("Invalid refresh token.");

        token.IsRevoked = true;
        await _db.SaveChangesAsync();

        return await GenerateAuthResponse(token.CustomerProfile, rememberMe: false);
    }

    public async Task RequestEmailVerification(string email)
    {
        var profile = await _db.CustomerProfiles
            .Include(x => x.Auth)
            .FirstOrDefaultAsync(x => x.Email == email);

        if (profile?.Auth == null || profile.Email == null || profile.Auth.EmailVerifiedAt != null)
            return;

        profile.Auth.EmailVerificationToken = CreateToken();
        profile.Auth.EmailVerificationTokenExpiresAt = DateTime.UtcNow.AddHours(24);

        await _db.SaveChangesAsync();
        await SendVerificationEmail(profile.Email, BuildFrontendLink("/verify-email", profile.Auth.EmailVerificationToken));
    }

    public async Task VerifyEmail(string token)
    {
        var auth = await _db.CustomerAuths
            .FirstOrDefaultAsync(x =>
                x.EmailVerificationToken == token &&
                x.EmailVerificationTokenExpiresAt != null &&
                x.EmailVerificationTokenExpiresAt > DateTime.UtcNow);

        if (auth == null)
            throw new InvalidOperationException("Invalid or expired verification token.");

        auth.EmailVerifiedAt = DateTime.UtcNow;
        auth.EmailVerificationToken = null;
        auth.EmailVerificationTokenExpiresAt = null;

        await _db.SaveChangesAsync();
    }

    public async Task ForgotPassword(string email)
    {
        var profile = await _db.CustomerProfiles
            .Include(x => x.Auth)
            .FirstOrDefaultAsync(x => x.Email == email);

        if (profile?.Auth == null || profile.Email == null)
            return;

        profile.Auth.PasswordResetToken = CreateToken();
        profile.Auth.PasswordResetTokenExpiresAt = DateTime.UtcNow.AddHours(1);

        await _db.SaveChangesAsync();

        var resetLink = BuildFrontendLink("/reset-password", profile.Auth.PasswordResetToken);
        await _emailSender.SendEmailAsync(
            profile.Email,
            "Reset your password",
            $"<div style=\"font-family:Arial,sans-serif;max-width:600px;margin:auto;color:#171717\"><h1 style=\"color:#e33b78\">Reset your Luxe password</h1><p>We received a request to reset the password for your Luxe by Kes account.</p><p><a href=\"{resetLink}\" style=\"display:inline-block;background:#e33b78;color:#fff;padding:12px 20px;border-radius:6px;text-decoration:none\">Reset my password</a></p><p>This link expires in 1 hour and can only be used once.</p><p>If you did not request a password reset, you can safely ignore this email.</p></div>");
    }

    public async Task ResetPassword(string token, string newPassword)
    {
        var auth = await _db.CustomerAuths
            .FirstOrDefaultAsync(x =>
                x.PasswordResetToken == token &&
                x.PasswordResetTokenExpiresAt != null &&
                x.PasswordResetTokenExpiresAt > DateTime.UtcNow);

        if (auth == null)
            throw new InvalidOperationException("Invalid or expired reset token.");

        auth.PasswordHash = _passwordHasher.HashPassword(auth, newPassword);
        auth.PasswordResetToken = null;
        auth.PasswordResetTokenExpiresAt = null;

        await _db.SaveChangesAsync();
    }

    // =======================
    // INTERNAL HELPERS
    // =======================
    private async Task<AuthResponseDto> GenerateAuthResponse(
        CustomerProfile profile,
        bool rememberMe)
    {
        var accessToken = _tokenService.CreateAccessToken(profile);
        var refreshToken = _tokenService.CreateRefreshToken(profile.CustomerProfileId, rememberMe);

        _db.RefreshTokens.Add(refreshToken);
        await _db.SaveChangesAsync();

        return new AuthResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken.Token,
            ExpiresIn = 3600, 
            Customer = new CustomerDTO
            {
                
                FirstName = profile.FirstName ?? string.Empty,
                LastName = profile.LastName ?? string.Empty,
                Email = profile.Email ?? string.Empty,
                Phone = profile.Phone ?? string.Empty,
                Role = profile.Role,
                CreatedAt = profile.CreatedAt
            }
        };
    }

    private static string CreateToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace("+", "-")
            .Replace("/", "_")
            .TrimEnd('=');
    }

    private string BuildFrontendLink(string path, string? token)
    {
        var baseUrl = _emailOptions.FrontendBaseUrl.TrimEnd('/');
        return $"{baseUrl}{path}?token={Uri.EscapeDataString(token ?? string.Empty)}";
    }

    private Task SendVerificationEmail(string email, string verificationLink)
    {
        return _emailSender.SendEmailAsync(
            email,
            "Verify your email",
            $"<div style=\"font-family:Arial,sans-serif;max-width:600px;margin:auto;color:#171717\"><h1 style=\"color:#e33b78\">Welcome to Luxe by Kes</h1><p>Thanks for creating your Luxe account.</p><p>Please verify your email address to activate your account and start shopping dresses, outfits, bags, and accessories.</p><p><a href=\"{verificationLink}\" style=\"display:inline-block;background:#e33b78;color:#fff;padding:12px 20px;border-radius:6px;text-decoration:none\">Verify my email</a></p><p>This verification link expires in 24 hours.</p><p>If you did not create this account, you can safely ignore this email.</p></div>");
    }
}
