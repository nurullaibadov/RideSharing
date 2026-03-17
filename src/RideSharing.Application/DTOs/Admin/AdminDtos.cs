using System.ComponentModel.DataAnnotations;
using RideSharing.Domain.Enums;

namespace RideSharing.Application.DTOs.Admin;

public class AdminDashboardDto
{
    public int TotalUsers { get; set; }
    public int TotalDrivers { get; set; }
    public int ActiveDrivers { get; set; }
    public int TotalRides { get; set; }
    public int TodayRides { get; set; }
    public int ActiveRides { get; set; }
    public decimal TodayRevenue { get; set; }
    public decimal MonthRevenue { get; set; }
    public decimal TotalRevenue { get; set; }
    public int PendingDriverApprovals { get; set; }
    public int PendingVehicleApprovals { get; set; }
    public List<RevenueChartDto> RevenueChart { get; set; } = new();
    public List<RideChartDto> RideChart { get; set; } = new();
}

public class RevenueChartDto
{
    public string Date { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
}

public class RideChartDto
{
    public string Date { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class AdminUserListDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public bool IsEmailVerified { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
}

public class UpdateUserStatusDto
{
    [Required] public UserStatus Status { get; set; }
    public string? Reason { get; set; }
}

public class ApproveDriverDto
{
    [Required] public bool IsApproved { get; set; }
    public string? RejectionReason { get; set; }
}

public class ApproveVehicleDto
{
    [Required] public bool IsApproved { get; set; }
    public string? RejectionReason { get; set; }
}

public class AdminRideListDto
{
    public Guid Id { get; set; }
    public string TrackingCode { get; set; } = string.Empty;
    public string PassengerName { get; set; } = string.Empty;
    public string? DriverName { get; set; }
    public string Status { get; set; } = string.Empty;
    public string PickupAddress { get; set; } = string.Empty;
    public string DropoffAddress { get; set; } = string.Empty;
    public decimal EstimatedFare { get; set; }
    public decimal? ActualFare { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UpdatePricingDto
{
    [Required] public VehicleType VehicleType { get; set; }
    [Required, Range(0.1, 1000)] public decimal BaseFare { get; set; }
    [Required, Range(0.01, 100)] public decimal PerKmRate { get; set; }
    [Required, Range(0.01, 10)] public decimal PerMinuteRate { get; set; }
    [Required, Range(0.1, 1000)] public decimal MinimumFare { get; set; }
    [Range(1, 5)] public decimal SurgePricing { get; set; } = 1.0m;
}

public class PagedResultDto<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasNextPage => PageNumber < TotalPages;
    public bool HasPreviousPage => PageNumber > 1;
}

public class QueryParams
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? Search { get; set; }
    public string? SortBy { get; set; }
    public string SortOrder { get; set; } = "desc";
}

public class PricingRuleDto
{
    public Guid Id { get; set; }
    public string VehicleType { get; set; } = string.Empty;
    public decimal BaseFare { get; set; }
    public decimal PerKmRate { get; set; }
    public decimal PerMinuteRate { get; set; }
    public decimal MinimumFare { get; set; }
    public decimal SurgePricing { get; set; }
    public bool IsActive { get; set; }
}
