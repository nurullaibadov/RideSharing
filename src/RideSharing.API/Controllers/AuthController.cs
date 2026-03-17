using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RideSharing.Application.DTOs.Auth;
using RideSharing.Application.Interfaces;

namespace RideSharing.API.Controllers;

/// <summary>Authentication - Register, Login, Token Refresh, Password Reset, Email Verify</summary>
[Tags("Auth")]
public class AuthController : BaseController
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth) => _auth = auth;

    /// <summary>Register a new user (Passenger or Driver)</summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        var result = await _auth.RegisterAsync(dto);
        return Created(result, "Registration successful. Please verify your email.");
    }

    /// <summary>Login with email and password</summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var result = await _auth.LoginAsync(dto);
        return Success(result, "Login successful.");
    }

    /// <summary>Refresh access token using refresh token</summary>
    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenDto dto)
    {
        var result = await _auth.RefreshTokenAsync(dto.RefreshToken);
        return Success(result);
    }

    /// <summary>Logout (invalidates refresh token)</summary>
    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await _auth.LogoutAsync(CurrentUserId);
        return Success<object?>(null, "Logged out successfully.");
    }

    /// <summary>Send password reset email</summary>
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto dto)
    {
        await _auth.ForgotPasswordAsync(dto);
        return Success<object?>(null, "If an account with that email exists, a reset link has been sent.");
    }

    /// <summary>Reset password using token from email</summary>
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
    {
        await _auth.ResetPasswordAsync(dto);
        return Success<object?>(null, "Password reset successfully.");
    }

    /// <summary>Verify email address</summary>
    [HttpPost("verify-email")]
    public async Task<IActionResult> VerifyEmail([FromBody] VerifyEmailDto dto)
    {
        await _auth.VerifyEmailAsync(dto);
        return Success<object?>(null, "Email verified successfully.");
    }

    /// <summary>Resend verification email</summary>
    [Authorize]
    [HttpPost("resend-verification")]
    public async Task<IActionResult> ResendVerification()
    {
        await _auth.ResendVerificationEmailAsync(CurrentUserId);
        return Success<object?>(null, "Verification email sent.");
    }

    /// <summary>Change password (requires current password)</summary>
    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        await _auth.ChangePasswordAsync(CurrentUserId, dto);
        return Success<object?>(null, "Password changed successfully.");
    }
}
