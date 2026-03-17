using System.ComponentModel.DataAnnotations;
using RideSharing.Application.DTOs.Vehicle;
using RideSharing.Domain.Enums;

namespace RideSharing.Application.DTOs.Driver;

public class DriverRegisterDto
{
    [Required] public string LicenseNumber { get; set; } = string.Empty;
    [Required] public string NationalId { get; set; } = string.Empty;
}

public class DriverProfileDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? ProfilePhotoUrl { get; set; }
    public string LicenseNumber { get; set; } = string.Empty;
    public string NationalId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public bool IsVerified { get; set; }
    public bool IsApproved { get; set; }
    public double Rating { get; set; }
    public int TotalRides { get; set; }
    public decimal TotalEarnings { get; set; }
    public double? CurrentLatitude { get; set; }
    public double? CurrentLongitude { get; set; }
    public List<VehicleDto> Vehicles { get; set; } = new();
}

public class UpdateDriverLocationDto
{
    [Required] public double Latitude { get; set; }
    [Required] public double Longitude { get; set; }
}

public class UpdateDriverStatusDto
{
    [Required] public DriverStatus Status { get; set; }
}

public class NearbyDriverDto
{
    public Guid DriverId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public double Rating { get; set; }
    public double DistanceKm { get; set; }
    public int EstimatedArrivalMinutes { get; set; }
    public string VehicleInfo { get; set; } = string.Empty;
    public string PlateNumber { get; set; } = string.Empty;
    public string? ProfilePhotoUrl { get; set; }
}

public class DriverEarningsDto
{
    public decimal TodayEarnings { get; set; }
    public decimal WeekEarnings { get; set; }
    public decimal MonthEarnings { get; set; }
    public decimal TotalEarnings { get; set; }
    public int TodayRides { get; set; }
    public int WeekRides { get; set; }
    public int MonthRides { get; set; }
    public int TotalRides { get; set; }
}

public class VehicleTypeFilter
{
    public VehicleType? Type { get; set; }
}
