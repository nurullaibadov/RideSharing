using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RideSharing.Application.DTOs.Driver;
using RideSharing.Application.Interfaces;
using RideSharing.Domain.Enums;

namespace RideSharing.API.Controllers;

/// <summary>Driver profile, location, status, earnings</summary>
[Authorize]
[Tags("Drivers")]
public class DriversController : BaseController
{
    private readonly IDriverService _driverService;

    public DriversController(IDriverService driverService) => _driverService = driverService;

    /// <summary>Register as a driver</summary>
    [HttpPost("register")]
    public async Task<IActionResult> RegisterDriver([FromBody] DriverRegisterDto dto)
    {
        var driver = await _driverService.RegisterDriverAsync(CurrentUserId, dto);
        return Created(driver, "Driver profile created. Awaiting admin approval.");
    }

    /// <summary>Get my driver profile</summary>
    [HttpGet("me")]
    [Authorize(Roles = "Driver,Admin")]
    public async Task<IActionResult> GetMyProfile()
    {
        var driver = await _driverService.GetDriverProfileAsync(CurrentUserId);
        return Success(driver);
    }

    /// <summary>Update driver's current location</summary>
    [HttpPut("me/location")]
    [Authorize(Roles = "Driver")]
    public async Task<IActionResult> UpdateLocation([FromBody] UpdateDriverLocationDto dto)
    {
        await _driverService.UpdateLocationAsync(CurrentUserId, dto);
        return Success<object?>(null, "Location updated.");
    }

    /// <summary>Update driver status (Online/Offline/Available)</summary>
    [HttpPut("me/status")]
    [Authorize(Roles = "Driver")]
    public async Task<IActionResult> UpdateStatus([FromBody] UpdateDriverStatusDto dto)
    {
        await _driverService.UpdateStatusAsync(CurrentUserId, dto);
        return Success<object?>(null, "Status updated.");
    }

    /// <summary>Get nearby available drivers</summary>
    [HttpGet("nearby")]
    public async Task<IActionResult> GetNearbyDrivers([FromQuery] double lat, [FromQuery] double lng, [FromQuery] string? vehicleType)
    {
        VehicleTypeFilter? filter = null;
        if (!string.IsNullOrEmpty(vehicleType) && Enum.TryParse<VehicleType>(vehicleType, true, out var vt))
            filter = new VehicleTypeFilter { Type = vt };

        var drivers = await _driverService.GetNearbyDriversAsync(lat, lng, filter);
        return Success(drivers);
    }

    /// <summary>Get driver earnings summary</summary>
    [HttpGet("me/earnings")]
    [Authorize(Roles = "Driver")]
    public async Task<IActionResult> GetEarnings()
    {
        var earnings = await _driverService.GetEarningsAsync(CurrentUserId);
        return Success(earnings);
    }

    /// <summary>Upload driver document (license, nationalid)</summary>
    [HttpPost("me/documents/{documentType}")]
    [Authorize(Roles = "Driver")]
    public async Task<IActionResult> UploadDocument(string documentType, IFormFile file)
    {
        if (file == null || file.Length == 0) return BadRequest("No file provided.");
        if (file.Length > 10 * 1024 * 1024) return BadRequest("File size must be less than 10MB.");

        using var stream = file.OpenReadStream();
        var url = await _driverService.UploadDocumentAsync(CurrentUserId, documentType, stream, file.FileName);
        return Success(new { url }, "Document uploaded successfully.");
    }
}
