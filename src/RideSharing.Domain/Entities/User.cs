using RideSharing.Domain.Common;
using RideSharing.Domain.Enums;

namespace RideSharing.Domain.Entities;

public class User : BaseEntity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? ProfilePhotoUrl { get; set; }
    public UserRole Role { get; set; } = UserRole.Passenger;
    public UserStatus Status { get; set; } = UserStatus.PendingVerification;
    public bool IsEmailVerified { get; set; } = false;
    public bool IsPhoneVerified { get; set; } = false;
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiry { get; set; }
    public decimal WalletBalance { get; set; } = 0;
    public string? DeviceToken { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public string? FullName => $"{FirstName} {LastName}";

    // Navigation
    public Driver? Driver { get; set; }
    public ICollection<Ride> PassengerRides { get; set; } = new List<Ride>();
    public ICollection<Review> ReviewsGiven { get; set; } = new List<Review>();
    public ICollection<Review> ReviewsReceived { get; set; } = new List<Review>();
    public ICollection<VerificationToken> VerificationTokens { get; set; } = new List<VerificationToken>();
    public ICollection<WalletTransaction> WalletTransactions { get; set; } = new List<WalletTransaction>();
}
