using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RideSharing.Application.DTOs.Vehicle;
using RideSharing.Application.Interfaces;

namespace RideSharing.API.Controllers;

/// <summary>Vehicle management for drivers</summary>
[Authorize(Roles = "Driver,Admin")]
[Tags("Vehicles")]
public class VehiclesController : BaseController
{
    private readonly IVehicleService _vehicleService;

    public VehiclesController(IVehicleService vehicleService) => _vehicleService = vehicleService;

    /// <summary>Get my vehicles</summary>
    [HttpGet]
    public async Task<IActionResult> GetMyVehicles()
    {
        var vehicles = await _vehicleService.GetMyVehiclesAsync(CurrentUserId);
        return Success(vehicles);
    }

    /// <summary>Add a new vehicle</summary>
    [HttpPost]
    public async Task<IActionResult> AddVehicle([FromBody] AddVehicleDto dto)
    {
        var vehicle = await _vehicleService.AddVehicleAsync(CurrentUserId, dto);
        return Created(vehicle, "Vehicle added. Awaiting admin approval.");
    }

    /// <summary>Update vehicle</summary>
    [HttpPut("{vehicleId}")]
    public async Task<IActionResult> UpdateVehicle(Guid vehicleId, [FromBody] UpdateVehicleDto dto)
    {
        var vehicle = await _vehicleService.UpdateVehicleAsync(CurrentUserId, vehicleId, dto);
        return Success(vehicle, "Vehicle updated.");
    }

    /// <summary>Delete vehicle</summary>
    [HttpDelete("{vehicleId}")]
    public async Task<IActionResult> DeleteVehicle(Guid vehicleId)
    {
        await _vehicleService.DeleteVehicleAsync(CurrentUserId, vehicleId);
        return Success<object?>(null, "Vehicle removed.");
    }

    /// <summary>Upload vehicle document (photo, insurance, registration)</summary>
    [HttpPost("{vehicleId}/documents/{docType}")]
    public async Task<IActionResult> UploadDocument(Guid vehicleId, string docType, IFormFile file)
    {
        if (file == null || file.Length == 0) return BadRequest("No file provided.");
        if (file.Length > 10 * 1024 * 1024) return BadRequest("File size must be less than 10MB.");

        using var stream = file.OpenReadStream();
        var url = await _vehicleService.UploadVehicleDocumentAsync(CurrentUserId, vehicleId, docType, stream, file.FileName);
        return Success(new { url }, "Document uploaded.");
    }
}
