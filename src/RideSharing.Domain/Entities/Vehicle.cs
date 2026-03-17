using RideSharing.Domain.Common;
using RideSharing.Domain.Enums;

namespace RideSharing.Domain.Entities;

public class Vehicle : BaseEntity
{
    public Guid DriverId { get; set; }
    public string Make { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public string PlateNumber { get; set; } = string.Empty;
    public int Year { get; set; }
    public VehicleType Type { get; set; }
    public int Capacity { get; set; } = 4;
    public bool IsActive { get; set; } = true;
    public bool IsApproved { get; set; } = false;
    public string? PhotoUrl { get; set; }
    public string? InsuranceDocUrl { get; set; }
    public DateTime? InsuranceExpiry { get; set; }
    public string? RegistrationDocUrl { get; set; }
    public DateTime? RegistrationExpiry { get; set; }

    // Navigation
    public Driver Driver { get; set; } = null!;
    public ICollection<Ride> Rides { get; set; } = new List<Ride>();
}
