using Microsoft.EntityFrameworkCore;
using RideSharing.Application.DTOs.Admin;
using RideSharing.Application.DTOs.Driver;
using RideSharing.Application.DTOs.Vehicle;
using RideSharing.Application.Interfaces;
using RideSharing.Domain.Entities;
using RideSharing.Domain.Enums;
using RideSharing.Domain.Interfaces;

namespace RideSharing.Application.Services;

public class AdminService : IAdminService
{
    private readonly IUnitOfWork _uow;
    private readonly IEmailService _emailService;

    public AdminService(IUnitOfWork uow, IEmailService emailService)
    {
        _uow = uow;
        _emailService = emailService;
    }

    public async Task<AdminDashboardDto> GetDashboardAsync()
    {
        var now = DateTime.UtcNow;
        var todayStart = now.Date;
        var monthStart = new DateTime(now.Year, now.Month, 1);

        var totalUsers = await _uow.Repository<User>().CountAsync(u => !u.IsDeleted && u.Role == UserRole.Passenger);
        var totalDrivers = await _uow.Repository<Driver>().CountAsync(d => !d.IsDeleted);
        var activeDrivers = await _uow.Repository<Driver>().CountAsync(d => d.Status != DriverStatus.Offline && !d.IsDeleted);
        var totalRides = await _uow.Repository<Ride>().CountAsync();
        var todayRides = await _uow.Repository<Ride>().CountAsync(r => r.CreatedAt >= todayStart);
        var activeRides = await _uow.Repository<Ride>().CountAsync(r =>
            r.Status == RideStatus.Requested || r.Status == RideStatus.Accepted ||
            r.Status == RideStatus.DriverArrived || r.Status == RideStatus.InProgress);
        var pendingDriverApprovals = await _uow.Repository<Driver>().CountAsync(d => !d.IsApproved && !d.IsDeleted);
        var pendingVehicleApprovals = await _uow.Repository<Vehicle>().CountAsync(v => !v.IsApproved && !v.IsDeleted);

        var completedRides = await _uow.Repository<Ride>().FindAsync(r => r.Status == RideStatus.Completed);
        var todayRevenue = completedRides.Where(r => r.CompletedAt >= todayStart).Sum(r => (r.ActualFare ?? 0) * 0.2m);
        var monthRevenue = completedRides.Where(r => r.CompletedAt >= monthStart).Sum(r => (r.ActualFare ?? 0) * 0.2m);
        var totalRevenue = completedRides.Sum(r => (r.ActualFare ?? 0) * 0.2m);

        // Last 7 days chart
        var revenueChart = Enumerable.Range(0, 7).Select(i =>
        {
            var date = now.Date.AddDays(-6 + i);
            var dayRevenue = completedRides
                .Where(r => r.CompletedAt.HasValue && r.CompletedAt.Value.Date == date)
                .Sum(r => (r.ActualFare ?? 0) * 0.2m);
            return new RevenueChartDto { Date = date.ToString("MMM dd"), Revenue = Math.Round(dayRevenue, 2) };
        }).ToList();

        var rideChart = Enumerable.Range(0, 7).Select(i =>
        {
            var date = now.Date.AddDays(-6 + i);
            var count = completedRides.Count(r => r.CompletedAt.HasValue && r.CompletedAt.Value.Date == date);
            return new RideChartDto { Date = date.ToString("MMM dd"), Count = count };
        }).ToList();

        return new AdminDashboardDto
        {
            TotalUsers = totalUsers,
            TotalDrivers = totalDrivers,
            ActiveDrivers = activeDrivers,
            TotalRides = totalRides,
            TodayRides = todayRides,
            ActiveRides = activeRides,
            TodayRevenue = Math.Round(todayRevenue, 2),
            MonthRevenue = Math.Round(monthRevenue, 2),
            TotalRevenue = Math.Round(totalRevenue, 2),
            PendingDriverApprovals = pendingDriverApprovals,
            PendingVehicleApprovals = pendingVehicleApprovals,
            RevenueChart = revenueChart,
            RideChart = rideChart
        };
    }

    public async Task<PagedResultDto<AdminUserListDto>> GetUsersAsync(QueryParams q, string? role, string? status)
    {
        var query = _uow.Repository<User>().Query().Where(u => !u.IsDeleted);
        if (!string.IsNullOrEmpty(role) && Enum.TryParse<UserRole>(role, true, out var r)) query = query.Where(u => u.Role == r);
        if (!string.IsNullOrEmpty(status) && Enum.TryParse<UserStatus>(status, true, out var s)) query = query.Where(u => u.Status == s);
        if (!string.IsNullOrEmpty(q.Search))
            query = query.Where(u => u.Email.Contains(q.Search) || u.FirstName.Contains(q.Search) || u.LastName.Contains(q.Search) || u.PhoneNumber.Contains(q.Search));

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(u => u.CreatedAt)
            .Skip((q.PageNumber - 1) * q.PageSize).Take(q.PageSize)
            .Select(u => new AdminUserListDto
            {
                Id = u.Id, FullName = u.FirstName + " " + u.LastName,
                Email = u.Email, PhoneNumber = u.PhoneNumber,
                Role = u.Role.ToString(), Status = u.Status.ToString(),
                IsEmailVerified = u.IsEmailVerified, CreatedAt = u.CreatedAt, LastLoginAt = u.LastLoginAt
            }).ToListAsync();

        return new PagedResultDto<AdminUserListDto> { Items = items, TotalCount = total, PageNumber = q.PageNumber, PageSize = q.PageSize };
    }

    public async Task<bool> UpdateUserStatusAsync(Guid userId, UpdateUserStatusDto dto)
    {
        var user = await _uow.Repository<User>().GetByIdAsync(userId);
        if (user == null) throw new KeyNotFoundException("User not found.");
        user.Status = dto.Status;
        user.UpdatedAt = DateTime.UtcNow;
        _uow.Repository<User>().Update(user);
        await _uow.SaveChangesAsync();
        return true;
    }

    public async Task<PagedResultDto<AdminRideListDto>> GetRidesAsync(QueryParams q, string? status)
    {
        var query = _uow.Repository<Ride>().Query()
            .Include(r => r.Passenger)
            .Include(r => r.Driver).ThenInclude(d => d!.User)
            .AsQueryable();

        if (!string.IsNullOrEmpty(status) && Enum.TryParse<RideStatus>(status, true, out var s))
            query = query.Where(r => r.Status == s);

        if (!string.IsNullOrEmpty(q.Search))
            query = query.Where(r => r.TrackingCode!.Contains(q.Search) ||
                r.PickupAddress.Contains(q.Search) || r.DropoffAddress.Contains(q.Search));

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(r => r.CreatedAt)
            .Skip((q.PageNumber - 1) * q.PageSize).Take(q.PageSize)
            .Select(r => new AdminRideListDto
            {
                Id = r.Id, TrackingCode = r.TrackingCode!,
                PassengerName = r.Passenger.FirstName + " " + r.Passenger.LastName,
                DriverName = r.Driver != null ? r.Driver.User.FirstName + " " + r.Driver.User.LastName : null,
                Status = r.Status.ToString(), PickupAddress = r.PickupAddress,
                DropoffAddress = r.DropoffAddress, EstimatedFare = r.EstimatedFare,
                ActualFare = r.ActualFare, CreatedAt = r.CreatedAt
            }).ToListAsync();

        return new PagedResultDto<AdminRideListDto> { Items = items, TotalCount = total, PageNumber = q.PageNumber, PageSize = q.PageSize };
    }

    public async Task<List<DriverProfileDto>> GetPendingDriverApprovalsAsync()
    {
        var drivers = await _uow.Repository<Driver>().Query()
            .Include(d => d.User)
            .Include(d => d.Vehicles.Where(v => !v.IsDeleted))
            .Where(d => !d.IsApproved && !d.IsDeleted)
            .ToListAsync();

        return drivers.Select(d => new DriverProfileDto
        {
            Id = d.Id, UserId = d.UserId,
            FullName = $"{d.User.FirstName} {d.User.LastName}",
            Email = d.User.Email, PhoneNumber = d.User.PhoneNumber,
            LicenseNumber = d.LicenseNumber, NationalId = d.NationalId,
            Status = d.Status.ToString(), IsVerified = d.IsVerified, IsApproved = d.IsApproved,
            Rating = d.Rating, TotalRides = d.TotalRides, TotalEarnings = d.TotalEarnings,
            Vehicles = d.Vehicles.Select(v => new VehicleDto
            {
                Id = v.Id, Make = v.Make, Model = v.Model, Color = v.Color,
                PlateNumber = v.PlateNumber, Year = v.Year, Type = v.Type.ToString(),
                Capacity = v.Capacity, IsActive = v.IsActive, IsApproved = v.IsApproved, PhotoUrl = v.PhotoUrl
            }).ToList()
        }).ToList();
    }

    public async Task<bool> ApproveDriverAsync(Guid driverId, ApproveDriverDto dto)
    {
        var driver = await _uow.Repository<Driver>().Query()
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.Id == driverId);
        if (driver == null) throw new KeyNotFoundException("Driver not found.");

        driver.IsApproved = dto.IsApproved;
        driver.IsVerified = dto.IsApproved;
        driver.RejectionReason = dto.IsApproved ? null : dto.RejectionReason;
        driver.ApprovedAt = dto.IsApproved ? DateTime.UtcNow : null;
        driver.UpdatedAt = DateTime.UtcNow;

        _uow.Repository<Driver>().Update(driver);
        await _uow.SaveChangesAsync();

        if (dto.IsApproved)
            _ = _emailService.SendDriverApprovedAsync(driver.User.Email, driver.User.FirstName);
        else
            _ = _emailService.SendDriverRejectedAsync(driver.User.Email, driver.User.FirstName, dto.RejectionReason ?? "");

        return true;
    }

    public async Task<bool> ApproveVehicleAsync(Guid vehicleId, ApproveVehicleDto dto)
    {
        var vehicle = await _uow.Repository<Vehicle>().GetByIdAsync(vehicleId);
        if (vehicle == null) throw new KeyNotFoundException("Vehicle not found.");
        vehicle.IsApproved = dto.IsApproved;
        vehicle.UpdatedAt = DateTime.UtcNow;
        _uow.Repository<Vehicle>().Update(vehicle);
        await _uow.SaveChangesAsync();
        return true;
    }

    public async Task<List<PricingRuleDto>> GetPricingRulesAsync()
    {
        var rules = await _uow.Repository<PricingRule>().FindAsync(r => !r.IsDeleted);
        return rules.Select(r => new PricingRuleDto
        {
            Id = r.Id, VehicleType = r.VehicleType.ToString(),
            BaseFare = r.BaseFare, PerKmRate = r.PerKmRate,
            PerMinuteRate = r.PerMinuteRate, MinimumFare = r.MinimumFare,
            SurgePricing = r.SurgePricing, IsActive = r.IsActive
        }).ToList();
    }

    public async Task<PricingRuleDto> UpdatePricingRuleAsync(UpdatePricingDto dto)
    {
        var rule = await _uow.Repository<PricingRule>().FirstOrDefaultAsync(r => r.VehicleType == dto.VehicleType);
        if (rule == null)
        {
            rule = new PricingRule { VehicleType = dto.VehicleType };
            await _uow.Repository<PricingRule>().AddAsync(rule);
        }
        rule.BaseFare = dto.BaseFare;
        rule.PerKmRate = dto.PerKmRate;
        rule.PerMinuteRate = dto.PerMinuteRate;
        rule.MinimumFare = dto.MinimumFare;
        rule.SurgePricing = dto.SurgePricing;
        rule.IsActive = true;
        rule.UpdatedAt = DateTime.UtcNow;
        if (rule.Id != Guid.Empty) _uow.Repository<PricingRule>().Update(rule);
        await _uow.SaveChangesAsync();
        return new PricingRuleDto
        {
            Id = rule.Id, VehicleType = rule.VehicleType.ToString(),
            BaseFare = rule.BaseFare, PerKmRate = rule.PerKmRate,
            PerMinuteRate = rule.PerMinuteRate, MinimumFare = rule.MinimumFare,
            SurgePricing = rule.SurgePricing, IsActive = rule.IsActive
        };
    }
}
