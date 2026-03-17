using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RideSharing.Application.DTOs.Admin;
using RideSharing.Application.DTOs.Ride;
using RideSharing.Application.Interfaces;

namespace RideSharing.API.Controllers;

/// <summary>Ride lifecycle: Request, Accept, Start, Complete, Cancel, Review</summary>
[Authorize]
[Tags("Rides")]
public class RidesController : BaseController
{
    private readonly IRideService _rideService;

    public RidesController(IRideService rideService) => _rideService = rideService;

    /// <summary>Estimate fare before requesting a ride</summary>
    [HttpPost("estimate")]
    public async Task<IActionResult> EstimateFare([FromBody] EstimateFareDto dto)
    {
        var estimate = await _rideService.EstimateFareAsync(dto);
        return Success(estimate);
    }

    /// <summary>Request a new ride</summary>
    [HttpPost]
    [Authorize(Roles = "Passenger")]
    public async Task<IActionResult> RequestRide([FromBody] RequestRideDto dto)
    {
        var ride = await _rideService.RequestRideAsync(CurrentUserId, dto);
        return Created(ride, "Ride requested. Finding nearby drivers...");
    }

    /// <summary>Get ride by ID</summary>
    [HttpGet("{rideId}")]
    public async Task<IActionResult> GetRide(Guid rideId)
    {
        var ride = await _rideService.GetRideAsync(rideId);
        return Success(ride);
    }

    /// <summary>Get current active ride</summary>
    [HttpGet("active")]
    public async Task<IActionResult> GetActiveRide()
    {
        var ride = await _rideService.GetActiveRideAsync(CurrentUserId);
        return Success(ride);
    }

    /// <summary>Get ride history (paginated)</summary>
    [HttpGet("history")]
    public async Task<IActionResult> GetHistory([FromQuery] QueryParams queryParams)
    {
        var history = await _rideService.GetRideHistoryAsync(CurrentUserId, queryParams);
        return Success(history);
    }

    /// <summary>Driver: Accept a ride request</summary>
    [HttpPost("{rideId}/accept")]
    [Authorize(Roles = "Driver")]
    public async Task<IActionResult> AcceptRide(Guid rideId)
    {
        var ride = await _rideService.AcceptRideAsync(CurrentUserId, rideId);
        return Success(ride, "Ride accepted.");
    }

    /// <summary>Driver: Reject a ride request</summary>
    [HttpPost("{rideId}/reject")]
    [Authorize(Roles = "Driver")]
    public async Task<IActionResult> RejectRide(Guid rideId)
    {
        var ride = await _rideService.RejectRideAsync(CurrentUserId, rideId);
        return Success(ride, "Ride rejected.");
    }

    /// <summary>Driver: Mark as arrived at pickup</summary>
    [HttpPost("{rideId}/arrived")]
    [Authorize(Roles = "Driver")]
    public async Task<IActionResult> DriverArrived(Guid rideId)
    {
        var ride = await _rideService.DriverArrivedAsync(CurrentUserId, rideId);
        return Success(ride, "Arrival marked.");
    }

    /// <summary>Driver: Start the ride</summary>
    [HttpPost("{rideId}/start")]
    [Authorize(Roles = "Driver")]
    public async Task<IActionResult> StartRide(Guid rideId)
    {
        var ride = await _rideService.StartRideAsync(CurrentUserId, rideId);
        return Success(ride, "Ride started.");
    }

    /// <summary>Driver: Complete the ride</summary>
    [HttpPost("{rideId}/complete")]
    [Authorize(Roles = "Driver")]
    public async Task<IActionResult> CompleteRide(Guid rideId, [FromQuery] double? actualDistanceKm)
    {
        var ride = await _rideService.CompleteRideAsync(CurrentUserId, rideId, actualDistanceKm);
        return Success(ride, "Ride completed.");
    }

    /// <summary>Cancel a ride (passenger or driver)</summary>
    [HttpPost("{rideId}/cancel")]
    public async Task<IActionResult> CancelRide(Guid rideId, [FromBody] CancelRideDto dto)
    {
        var ride = await _rideService.CancelRideAsync(CurrentUserId, rideId, dto);
        return Success(ride, "Ride cancelled.");
    }

    /// <summary>Submit a review for a completed ride</summary>
    [HttpPost("review")]
    public async Task<IActionResult> SubmitReview([FromBody] SubmitReviewDto dto)
    {
        await _rideService.SubmitReviewAsync(CurrentUserId, dto);
        return Success<object?>(null, "Review submitted. Thank you!");
    }
}
