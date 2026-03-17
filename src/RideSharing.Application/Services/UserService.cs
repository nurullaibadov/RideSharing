using RideSharing.Application.DTOs.User;
using RideSharing.Application.Interfaces;
using RideSharing.Domain.Entities;
using RideSharing.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace RideSharing.Application.Services;

public class UserService : IUserService
{
    private readonly IUnitOfWork _uow;
    private readonly IFileStorageService _fileStorage;
    private readonly ILogger<UserService> _logger;

    public UserService(IUnitOfWork uow, IFileStorageService fileStorage, ILogger<UserService> logger)
    {
        _uow = uow;
        _fileStorage = fileStorage;
        _logger = logger;
    }

    public async Task<UserProfileDto> GetProfileAsync(Guid userId)
    {
        var user = await _uow.Repository<User>().GetByIdAsync(userId);
        if (user == null) throw new KeyNotFoundException("User not found.");
        return MapProfile(user);
    }

    public async Task<UserProfileDto> UpdateProfileAsync(Guid userId, UpdateProfileDto dto)
    {
        var user = await _uow.Repository<User>().GetByIdAsync(userId);
        if (user == null) throw new KeyNotFoundException("User not found.");

        user.FirstName = dto.FirstName.Trim();
        user.LastName = dto.LastName.Trim();
        if (!string.IsNullOrEmpty(dto.PhoneNumber))
            user.PhoneNumber = dto.PhoneNumber.Trim();
        user.UpdatedAt = DateTime.UtcNow;

        _uow.Repository<User>().Update(user);
        await _uow.SaveChangesAsync();
        return MapProfile(user);
    }

    public async Task<string> UploadProfilePhotoAsync(Guid userId, Stream fileStream, string fileName)
    {
        var user = await _uow.Repository<User>().GetByIdAsync(userId);
        if (user == null) throw new KeyNotFoundException("User not found.");

        var url = await _fileStorage.UploadAsync(fileStream, fileName, "profile-photos");
        user.ProfilePhotoUrl = url;
        user.UpdatedAt = DateTime.UtcNow;
        _uow.Repository<User>().Update(user);
        await _uow.SaveChangesAsync();
        return url;
    }

    public async Task<WalletDto> GetWalletAsync(Guid userId)
    {
        var user = await _uow.Repository<User>().GetByIdAsync(userId);
        if (user == null) throw new KeyNotFoundException("User not found.");

        var transactions = (await _uow.Repository<WalletTransaction>()
            .FindAsync(t => t.UserId == userId))
            .OrderByDescending(t => t.CreatedAt)
            .Take(20)
            .Select(t => new WalletTransactionDto
            {
                Id = t.Id,
                Amount = t.Amount,
                Type = t.Type,
                Description = t.Description,
                BalanceAfter = t.BalanceAfter,
                CreatedAt = t.CreatedAt
            }).ToList();

        return new WalletDto { Balance = user.WalletBalance, RecentTransactions = transactions };
    }

    public async Task<bool> TopUpWalletAsync(Guid userId, TopUpWalletDto dto)
    {
        var user = await _uow.Repository<User>().GetByIdAsync(userId);
        if (user == null) throw new KeyNotFoundException("User not found.");

        user.WalletBalance += dto.Amount;
        var tx = new WalletTransaction
        {
            UserId = userId,
            Amount = dto.Amount,
            Type = "Credit",
            Description = $"Wallet top-up via {dto.PaymentMethod}",
            BalanceAfter = user.WalletBalance
        };
        await _uow.Repository<WalletTransaction>().AddAsync(tx);
        _uow.Repository<User>().Update(user);
        await _uow.SaveChangesAsync();
        return true;
    }

    private static UserProfileDto MapProfile(User user) => new()
    {
        Id = user.Id,
        FirstName = user.FirstName,
        LastName = user.LastName,
        FullName = $"{user.FirstName} {user.LastName}",
        Email = user.Email,
        PhoneNumber = user.PhoneNumber,
        ProfilePhotoUrl = user.ProfilePhotoUrl,
        Role = user.Role.ToString(),
        Status = user.Status.ToString(),
        IsEmailVerified = user.IsEmailVerified,
        IsPhoneVerified = user.IsPhoneVerified,
        WalletBalance = user.WalletBalance,
        CreatedAt = user.CreatedAt,
        LastLoginAt = user.LastLoginAt
    };
}
