using RideSharing.Domain.Common;
using RideSharing.Domain.Enums;

namespace RideSharing.Domain.Entities;

public class Driver : BaseEntity
{
    public Guid UserId { get; set; }
    public string LicenseNumber { get; set; } = string.Empty;
    public string NationalId { get; set; } = string.Empty;
    public string? LicensePhotoUrl { get; set; }
    public string? NationalIdPhotoUrl { get; set; }
    public DriverStatus Status { get; set; } = DriverStatus.Offline;
    public bool IsVerified { get; set; } = false;
    public bool IsApproved { get; set; } = false;
    public double CurrentLatitude { get; set; }
    public double CurrentLongitude { get; set; }
    public DateTime? LastLocationUpdate { get; set; }
    public double Rating { get; set; } = 0;
    public int TotalRides { get; set; } = 0;
    public int TotalReviews { get; set; } = 0;
    public decimal TotalEarnings { get; set; } = 0;
    public string? RejectionReason { get; set; }
    public DateTime? ApprovedAt { get; set; }

    // Navigation
    public User User { get; set; } = null!;
    public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
    public ICollection<Ride> Rides { get; set; } = new List<Ride>();
}
