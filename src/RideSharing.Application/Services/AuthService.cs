using Microsoft.Extensions.Logging;
using RideSharing.Application.DTOs.Auth;
using RideSharing.Application.Interfaces;
using RideSharing.Domain.Entities;
using RideSharing.Domain.Enums;
using RideSharing.Domain.Interfaces;

namespace RideSharing.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUnitOfWork _uow;
    private readonly IJwtService _jwtService;
    private readonly IEmailService _emailService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(IUnitOfWork uow, IJwtService jwtService, IEmailService emailService, ILogger<AuthService> logger)
    {
        _uow = uow;
        _jwtService = jwtService;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
    {
        var exists = await _uow.Repository<User>().AnyAsync(u => u.Email == dto.Email.ToLower());
        if (exists) throw new InvalidOperationException("Email already registered.");

        var user = new User
        {
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            Email = dto.Email.ToLower().Trim(),
            PhoneNumber = dto.PhoneNumber.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Role = dto.Role,
            Status = UserStatus.PendingVerification
        };

        await _uow.Repository<User>().AddAsync(user);

        if (dto.Role == UserRole.Driver)
        {
            var driver = new Driver { UserId = user.Id };
            await _uow.Repository<Driver>().AddAsync(driver);
        }

        await _uow.SaveChangesAsync();

        var verifyToken = new VerificationToken
        {
            UserId = user.Id,
            Token = Guid.NewGuid().ToString("N"),
            Type = VerificationType.Email,
            ExpiresAt = DateTime.UtcNow.AddHours(24)
        };
        await _uow.Repository<VerificationToken>().AddAsync(verifyToken);
        await _uow.SaveChangesAsync();

        _ = _emailService.SendEmailVerificationAsync(user.Email, user.FirstName, verifyToken.Token, user.Id);
        _ = _emailService.SendWelcomeEmailAsync(user.Email, user.FirstName);

        var accessToken = _jwtService.GenerateAccessToken(user.Id, user.Email, user.Role.ToString());
        var refreshToken = _jwtService.GenerateRefreshToken();
        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(30);
        _uow.Repository<User>().Update(user);
        await _uow.SaveChangesAsync();

        return new AuthResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = DateTime.UtcNow.AddHours(1),
            User = MapUserInfo(user)
        };
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var user = await _uow.Repository<User>().FirstOrDefaultAsync(u => u.Email == dto.Email.ToLower());
        if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid email or password.");

        if (user.Status == UserStatus.Banned)
            throw new UnauthorizedAccessException("Your account has been banned.");

        if (user.Status == UserStatus.Inactive)
            throw new UnauthorizedAccessException("Your account is inactive.");

        var accessToken = _jwtService.GenerateAccessToken(user.Id, user.Email, user.Role.ToString());
        var refreshToken = _jwtService.GenerateRefreshToken();
        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(30);
        user.LastLoginAt = DateTime.UtcNow;
        if (!string.IsNullOrEmpty(dto.DeviceToken)) user.DeviceToken = dto.DeviceToken;
        _uow.Repository<User>().Update(user);
        await _uow.SaveChangesAsync();

        return new AuthResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = DateTime.UtcNow.AddHours(1),
            User = MapUserInfo(user)
        };
    }

    public async Task<AuthResponseDto> RefreshTokenAsync(string refreshToken)
    {
        var user = await _uow.Repository<User>().FirstOrDefaultAsync(u =>
            u.RefreshToken == refreshToken && u.RefreshTokenExpiry > DateTime.UtcNow);

        if (user == null) throw new UnauthorizedAccessException("Invalid or expired refresh token.");

        var accessToken = _jwtService.GenerateAccessToken(user.Id, user.Email, user.Role.ToString());
        var newRefreshToken = _jwtService.GenerateRefreshToken();
        user.RefreshToken = newRefreshToken;
        user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(30);
        _uow.Repository<User>().Update(user);
        await _uow.SaveChangesAsync();

        return new AuthResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = newRefreshToken,
            ExpiresAt = DateTime.UtcNow.AddHours(1),
            User = MapUserInfo(user)
        };
    }

    public async Task<bool> LogoutAsync(Guid userId)
    {
        var user = await _uow.Repository<User>().GetByIdAsync(userId);
        if (user == null) return false;
        user.RefreshToken = null;
        user.RefreshTokenExpiry = null;
        _uow.Repository<User>().Update(user);
        await _uow.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ForgotPasswordAsync(ForgotPasswordDto dto)
    {
        var user = await _uow.Repository<User>().FirstOrDefaultAsync(u => u.Email == dto.Email.ToLower());
        if (user == null) return true; // Don't reveal if email exists

        var token = new VerificationToken
        {
            UserId = user.Id,
            Token = Guid.NewGuid().ToString("N"),
            Type = VerificationType.PasswordReset,
            ExpiresAt = DateTime.UtcNow.AddHours(2)
        };
        await _uow.Repository<VerificationToken>().AddAsync(token);
        await _uow.SaveChangesAsync();

        _ = _emailService.SendPasswordResetAsync(user.Email, user.FirstName, token.Token);
        return true;
    }

    public async Task<bool> ResetPasswordAsync(ResetPasswordDto dto)
    {
        var user = await _uow.Repository<User>().FirstOrDefaultAsync(u => u.Email == dto.Email.ToLower());
        if (user == null) throw new InvalidOperationException("User not found.");

        var token = await _uow.Repository<VerificationToken>().FirstOrDefaultAsync(t =>
            t.UserId == user.Id &&
            t.Token == dto.Token &&
            t.Type == VerificationType.PasswordReset &&
            t.ExpiresAt > DateTime.UtcNow &&
            !t.IsUsed);

        if (token == null) throw new InvalidOperationException("Invalid or expired token.");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
        user.RefreshToken = null;
        token.IsUsed = true;
        token.UsedAt = DateTime.UtcNow;

        _uow.Repository<User>().Update(user);
        _uow.Repository<VerificationToken>().Update(token);
        await _uow.SaveChangesAsync();
        return true;
    }

    public async Task<bool> VerifyEmailAsync(VerifyEmailDto dto)
    {
        var token = await _uow.Repository<VerificationToken>().FirstOrDefaultAsync(t =>
            t.UserId == dto.UserId &&
            t.Token == dto.Token &&
            t.Type == VerificationType.Email &&
            t.ExpiresAt > DateTime.UtcNow &&
            !t.IsUsed);

        if (token == null) throw new InvalidOperationException("Invalid or expired token.");

        var user = await _uow.Repository<User>().GetByIdAsync(dto.UserId);
        if (user == null) throw new InvalidOperationException("User not found.");

        user.IsEmailVerified = true;
        if (user.Status == UserStatus.PendingVerification)
            user.Status = UserStatus.Active;

        token.IsUsed = true;
        token.UsedAt = DateTime.UtcNow;

        _uow.Repository<User>().Update(user);
        _uow.Repository<VerificationToken>().Update(token);
        await _uow.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ResendVerificationEmailAsync(Guid userId)
    {
        var user = await _uow.Repository<User>().GetByIdAsync(userId);
        if (user == null || user.IsEmailVerified) return false;

        var token = new VerificationToken
        {
            UserId = user.Id,
            Token = Guid.NewGuid().ToString("N"),
            Type = VerificationType.Email,
            ExpiresAt = DateTime.UtcNow.AddHours(24)
        };
        await _uow.Repository<VerificationToken>().AddAsync(token);
        await _uow.SaveChangesAsync();

        _ = _emailService.SendEmailVerificationAsync(user.Email, user.FirstName, token.Token, user.Id);
        return true;
    }

    public async Task<bool> ChangePasswordAsync(Guid userId, ChangePasswordDto dto)
    {
        var user = await _uow.Repository<User>().GetByIdAsync(userId);
        if (user == null) throw new InvalidOperationException("User not found.");

        if (!BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, user.PasswordHash))
            throw new UnauthorizedAccessException("Current password is incorrect.");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
        user.RefreshToken = null;
        _uow.Repository<User>().Update(user);
        await _uow.SaveChangesAsync();
        return true;
    }

    private static UserInfoDto MapUserInfo(User user) => new()
    {
        Id = user.Id,
        FullName = $"{user.FirstName} {user.LastName}",
        Email = user.Email,
        PhoneNumber = user.PhoneNumber,
        ProfilePhotoUrl = user.ProfilePhotoUrl,
        Role = user.Role,
        Status = user.Status,
        IsEmailVerified = user.IsEmailVerified,
        WalletBalance = user.WalletBalance
    };
}
