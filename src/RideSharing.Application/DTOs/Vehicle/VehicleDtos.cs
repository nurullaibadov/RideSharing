using System.ComponentModel.DataAnnotations;
using RideSharing.Domain.Enums;

namespace RideSharing.Application.DTOs.Vehicle;

public class AddVehicleDto
{
    [Required] public string Make { get; set; } = string.Empty;
    [Required] public string Model { get; set; } = string.Empty;
    [Required] public string Color { get; set; } = string.Empty;
    [Required] public string PlateNumber { get; set; } = string.Empty;
    [Required, Range(2000, 2030)] public int Year { get; set; }
    [Required] public VehicleType Type { get; set; }
    [Range(1, 10)] public int Capacity { get; set; } = 4;
}

public class UpdateVehicleDto
{
    public string? Color { get; set; }
    public bool? IsActive { get; set; }
}

public class VehicleDto
{
    public Guid Id { get; set; }
    public string Make { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public string PlateNumber { get; set; } = string.Empty;
    public int Year { get; set; }
    public string Type { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public bool IsActive { get; set; }
    public bool IsApproved { get; set; }
    public string? PhotoUrl { get; set; }
}
