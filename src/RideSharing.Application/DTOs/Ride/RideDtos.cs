using System.ComponentModel.DataAnnotations;
using RideSharing.Domain.Enums;

namespace RideSharing.Application.DTOs.Ride;

public class RequestRideDto
{
    [Required] public string PickupAddress { get; set; } = string.Empty;
    [Required] public double PickupLatitude { get; set; }
    [Required] public double PickupLongitude { get; set; }
    [Required] public string DropoffAddress { get; set; } = string.Empty;
    [Required] public double DropoffLatitude { get; set; }
    [Required] public double DropoffLongitude { get; set; }
    public VehicleType VehicleType { get; set; } = VehicleType.Economy;
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
    public string? SpecialNotes { get; set; }
    [Range(1, 6)] public int PassengerCount { get; set; } = 1;
}

public class EstimateFareDto
{
    [Required] public double PickupLatitude { get; set; }
    [Required] public double PickupLongitude { get; set; }
    [Required] public double DropoffLatitude { get; set; }
    [Required] public double DropoffLongitude { get; set; }
    public VehicleType VehicleType { get; set; } = VehicleType.Economy;
}

public class FareEstimateResponseDto
{
    public VehicleType VehicleType { get; set; }
    public decimal EstimatedFare { get; set; }
    public double EstimatedDistanceKm { get; set; }
    public int EstimatedDurationMinutes { get; set; }
    public decimal BaseFare { get; set; }
    public decimal PerKmRate { get; set; }
    public decimal SurgePricing { get; set; }
}

public class RideDetailDto
{
    public Guid Id { get; set; }
    public string TrackingCode { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;

    public string PickupAddress { get; set; } = string.Empty;
    public double PickupLatitude { get; set; }
    public double PickupLongitude { get; set; }
    public string DropoffAddress { get; set; } = string.Empty;
    public double DropoffLatitude { get; set; }
    public double DropoffLongitude { get; set; }

    public decimal EstimatedFare { get; set; }
    public decimal? ActualFare { get; set; }
    public double? EstimatedDistanceKm { get; set; }
    public double? ActualDistanceKm { get; set; }
    public int? EstimatedDurationMinutes { get; set; }
    public int? ActualDurationMinutes { get; set; }

    public string PaymentMethod { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public string VehicleType { get; set; } = string.Empty;

    public PassengerSummaryDto? Passenger { get; set; }
    public DriverSummaryDto? Driver { get; set; }
    public VehicleSummaryDto? Vehicle { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? AcceptedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancellationNote { get; set; }
    public string? SpecialNotes { get; set; }

    public ReviewDto? Review { get; set; }
}

public class PassengerSummaryDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? ProfilePhotoUrl { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
}

public class DriverSummaryDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? ProfilePhotoUrl { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public double Rating { get; set; }
    public double? CurrentLatitude { get; set; }
    public double? CurrentLongitude { get; set; }
}

public class VehicleSummaryDto
{
    public string Make { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public string PlateNumber { get; set; } = string.Empty;
    public string? PhotoUrl { get; set; }
}

public class ReviewDto
{
    public Guid Id { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CancelRideDto
{
    [Required] public CancellationReason Reason { get; set; }
    public string? Note { get; set; }
}

public class SubmitReviewDto
{
    [Required] public Guid RideId { get; set; }
    [Required, Range(1, 5)] public int Rating { get; set; }
    public string? Comment { get; set; }
}

public class RideListDto
{
    public Guid Id { get; set; }
    public string TrackingCode { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string PickupAddress { get; set; } = string.Empty;
    public string DropoffAddress { get; set; } = string.Empty;
    public decimal? ActualFare { get; set; }
    public decimal EstimatedFare { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
