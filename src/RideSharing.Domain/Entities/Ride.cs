using RideSharing.Domain.Common;
using RideSharing.Domain.Enums;

namespace RideSharing.Domain.Entities;

public class Ride : BaseEntity
{
    public Guid PassengerId { get; set; }
    public Guid? DriverId { get; set; }
    public Guid? VehicleId { get; set; }

    // Pickup
    public string PickupAddress { get; set; } = string.Empty;
    public double PickupLatitude { get; set; }
    public double PickupLongitude { get; set; }

    // Dropoff
    public string DropoffAddress { get; set; } = string.Empty;
    public double DropoffLatitude { get; set; }
    public double DropoffLongitude { get; set; }

    public RideStatus Status { get; set; } = RideStatus.Requested;
    public VehicleType RequestedVehicleType { get; set; } = VehicleType.Economy;
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;

    public decimal EstimatedFare { get; set; }
    public decimal? ActualFare { get; set; }
    public double? EstimatedDistanceKm { get; set; }
    public double? ActualDistanceKm { get; set; }
    public int? EstimatedDurationMinutes { get; set; }
    public int? ActualDurationMinutes { get; set; }

    public DateTime? AcceptedAt { get; set; }
    public DateTime? DriverArrivedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? CancelledAt { get; set; }

    public CancellationReason? CancellationReason { get; set; }
    public string? CancellationNote { get; set; }
    public string? TrackingCode { get; set; } = Guid.NewGuid().ToString("N")[..8].ToUpper();
    public string? SpecialNotes { get; set; }
    public int PassengerCount { get; set; } = 1;

    // Navigation
    public User Passenger { get; set; } = null!;
    public Driver? Driver { get; set; }
    public Vehicle? Vehicle { get; set; }
    public Payment? Payment { get; set; }
    public Review? Review { get; set; }
}
