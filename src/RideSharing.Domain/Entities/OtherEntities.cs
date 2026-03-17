using RideSharing.Domain.Common;
using RideSharing.Domain.Enums;

namespace RideSharing.Domain.Entities;

public class Payment : BaseEntity
{
    public Guid RideId { get; set; }
    public Guid PassengerId { get; set; }
    public Guid? DriverId { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public string? TransactionId { get; set; }
    public string? GatewayResponse { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public decimal? DriverShare { get; set; }
    public decimal? PlatformShare { get; set; }

    // Navigation
    public Ride Ride { get; set; } = null!;
    public User Passenger { get; set; } = null!;
}

public class Review : BaseEntity
{
    public Guid RideId { get; set; }
    public Guid ReviewerId { get; set; }
    public Guid RevieweeId { get; set; }
    public int Rating { get; set; } // 1-5
    public string? Comment { get; set; }
    public bool IsDriverReview { get; set; } // true = passenger reviewing driver

    // Navigation
    public Ride Ride { get; set; } = null!;
    public User Reviewer { get; set; } = null!;
    public User Reviewee { get; set; } = null!;
}

public class VerificationToken : BaseEntity
{
    public Guid UserId { get; set; }
    public string Token { get; set; } = string.Empty;
    public VerificationType Type { get; set; }
    public DateTime ExpiresAt { get; set; }
    public bool IsUsed { get; set; } = false;
    public DateTime? UsedAt { get; set; }

    // Navigation
    public User User { get; set; } = null!;
}

public class WalletTransaction : BaseEntity
{
    public Guid UserId { get; set; }
    public decimal Amount { get; set; }
    public string Type { get; set; } = string.Empty; // Credit / Debit
    public string Description { get; set; } = string.Empty;
    public decimal BalanceAfter { get; set; }
    public Guid? ReferenceId { get; set; }

    // Navigation
    public User User { get; set; } = null!;
}

public class PricingRule : BaseEntity
{
    public VehicleType VehicleType { get; set; }
    public decimal BaseFare { get; set; }
    public decimal PerKmRate { get; set; }
    public decimal PerMinuteRate { get; set; }
    public decimal MinimumFare { get; set; }
    public decimal SurgePricing { get; set; } = 1.0m;
    public bool IsActive { get; set; } = true;
}

public class AdminSetting : BaseEntity
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Description { get; set; }
}
