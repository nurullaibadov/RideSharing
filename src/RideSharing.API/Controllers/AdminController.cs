using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RideSharing.Application.DTOs.Admin;
using RideSharing.Application.Interfaces;

namespace RideSharing.API.Controllers;

/// <summary>Admin Panel - Dashboard, Users, Drivers, Rides, Pricing</summary>
[Authorize(Roles = "Admin")]
[Route("api/admin")]
[Tags("Admin")]
[ApiController]
[Produces("application/json")]
public class AdminController : BaseController
{
    private readonly IAdminService _adminService;

    public AdminController(IAdminService adminService) => _adminService = adminService;

    // ─── Dashboard ───────────────────────────────────────────

    /// <summary>Get admin dashboard statistics and charts</summary>
    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard()
    {
        var dashboard = await _adminService.GetDashboardAsync();
        return Success(dashboard);
    }

    // ─── Users ───────────────────────────────────────────────

    /// <summary>Get paginated user list with filters</summary>
    [HttpGet("users")]
    public async Task<IActionResult> GetUsers([FromQuery] QueryParams q, [FromQuery] string? role, [FromQuery] string? status)
    {
        var users = await _adminService.GetUsersAsync(q, role, status);
        return Success(users);
    }

    /// <summary>Update user status (Active/Inactive/Banned)</summary>
    [HttpPut("users/{userId}/status")]
    public async Task<IActionResult> UpdateUserStatus(Guid userId, [FromBody] UpdateUserStatusDto dto)
    {
        await _adminService.UpdateUserStatusAsync(userId, dto);
        return Success<object?>(null, "User status updated.");
    }

    // ─── Drivers ─────────────────────────────────────────────

    /// <summary>Get all pending driver approvals</summary>
    [HttpGet("drivers/pending")]
    public async Task<IActionResult> GetPendingDrivers()
    {
        var drivers = await _adminService.GetPendingDriverApprovalsAsync();
        return Success(drivers);
    }

    /// <summary>Approve or reject a driver application</summary>
    [HttpPut("drivers/{driverId}/approve")]
    public async Task<IActionResult> ApproveDriver(Guid driverId, [FromBody] ApproveDriverDto dto)
    {
        await _adminService.ApproveDriverAsync(driverId, dto);
        return Success<object?>(null, dto.IsApproved ? "Driver approved." : "Driver rejected.");
    }

    // ─── Vehicles ────────────────────────────────────────────

    /// <summary>Approve or reject a vehicle</summary>
    [HttpPut("vehicles/{vehicleId}/approve")]
    public async Task<IActionResult> ApproveVehicle(Guid vehicleId, [FromBody] ApproveVehicleDto dto)
    {
        await _adminService.ApproveVehicleAsync(vehicleId, dto);
        return Success<object?>(null, dto.IsApproved ? "Vehicle approved." : "Vehicle rejected.");
    }

    // ─── Rides ───────────────────────────────────────────────

    /// <summary>Get all rides with filters and pagination</summary>
    [HttpGet("rides")]
    public async Task<IActionResult> GetRides([FromQuery] QueryParams q, [FromQuery] string? status)
    {
        var rides = await _adminService.GetRidesAsync(q, status);
        return Success(rides);
    }

    // ─── Pricing ─────────────────────────────────────────────

    /// <summary>Get all pricing rules</summary>
    [HttpGet("pricing")]
    public async Task<IActionResult> GetPricing()
    {
        var rules = await _adminService.GetPricingRulesAsync();
        return Success(rules);
    }

    /// <summary>Create or update a pricing rule for a vehicle type</summary>
    [HttpPut("pricing")]
    public async Task<IActionResult> UpdatePricing([FromBody] UpdatePricingDto dto)
    {
        var rule = await _adminService.UpdatePricingRuleAsync(dto);
        return Success(rule, "Pricing updated successfully.");
    }
}
