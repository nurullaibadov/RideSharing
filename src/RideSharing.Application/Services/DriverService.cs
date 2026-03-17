using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RideSharing.Application.DTOs.Driver;
using RideSharing.Application.DTOs.Vehicle;
using RideSharing.Application.Interfaces;
using RideSharing.Domain.Entities;
using RideSharing.Domain.Enums;
using RideSharing.Domain.Interfaces;

namespace RideSharing.Application.Services;

public class DriverService : IDriverService
{
    private readonly IUnitOfWork _uow;
    private readonly IFileStorageService _fileStorage;
    private readonly ILogger<DriverService> _logger;

    public DriverService(IUnitOfWork uow, IFileStorageService fileStorage, ILogger<DriverService> logger)
    {
        _uow = uow;
        _fileStorage = fileStorage;
        _logger = logger;
    }

    public async Task<DriverProfileDto> GetDriverProfileAsync(Guid userId)
    {
        var driver = await _uow.Repository<Driver>().Query()
            .Include(d => d.User)
            .Include(d => d.Vehicles.Where(v => !v.IsDeleted))
            .FirstOrDefaultAsync(d => d.UserId == userId);

        if (driver == null) throw new KeyNotFoundException("Driver not found.");
        return MapDriverProfile(driver);
    }

    public async Task<DriverProfileDto> RegisterDriverAsync(Guid userId, DriverRegisterDto dto)
    {
        var user = await _uow.Repository<User>().GetByIdAsync(userId);
        if (user == null) throw new KeyNotFoundException("User not found.");

        var existing = await _uow.Repository<Driver>().FirstOrDefaultAsync(d => d.UserId == userId);
        if (existing != null) throw new InvalidOperationException("Driver profile already exists.");

        var driver = new Driver
        {
            UserId = userId,
            LicenseNumber = dto.LicenseNumber,
            NationalId = dto.NationalId,
            Status = DriverStatus.Offline
        };
        await _uow.Repository<Driver>().AddAsync(driver);

        if (user.Role != UserRole.Driver)
        {
            user.Role = UserRole.Driver;
            _uow.Repository<User>().Update(user);
        }

        await _uow.SaveChangesAsync();

        driver.User = user;
        return MapDriverProfile(driver);
    }

    public async Task<bool> UpdateLocationAsync(Guid userId, UpdateDriverLocationDto dto)
    {
        var driver = await _uow.Repository<Driver>().FirstOrDefaultAsync(d => d.UserId == userId);
        if (driver == null) throw new KeyNotFoundException("Driver profile not found.");

        driver.CurrentLatitude = dto.Latitude;
        driver.CurrentLongitude = dto.Longitude;
        driver.LastLocationUpdate = DateTime.UtcNow;
        _uow.Repository<Driver>().Update(driver);
        await _uow.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UpdateStatusAsync(Guid userId, UpdateDriverStatusDto dto)
    {
        var driver = await _uow.Repository<Driver>().FirstOrDefaultAsync(d => d.UserId == userId);
        if (driver == null) throw new KeyNotFoundException("Driver profile not found.");
        if (!driver.IsApproved) throw new InvalidOperationException("Driver account not approved yet.");

        driver.Status = dto.Status;
        _uow.Repository<Driver>().Update(driver);
        await _uow.SaveChangesAsync();
        return true;
    }

    public async Task<List<NearbyDriverDto>> GetNearbyDriversAsync(double lat, double lng, VehicleTypeFilter? filter)
    {
        var drivers = await _uow.Repository<Driver>().Query()
            .Include(d => d.User)
            .Include(d => d.Vehicles.Where(v => v.IsActive && v.IsApproved && !v.IsDeleted))
            .Where(d => d.Status == DriverStatus.Available && d.IsApproved && !d.IsDeleted)
            .ToListAsync();

        var nearby = new List<NearbyDriverDto>();
        foreach (var driver in drivers)
        {
            if (!driver.Vehicles.Any()) continue;
            var vehicle = filter?.Type != null
                ? driver.Vehicles.FirstOrDefault(v => v.Type == filter.Type)
                : driver.Vehicles.FirstOrDefault();
            if (vehicle == null) continue;

            var dist = CalculateDistance(lat, lng, driver.CurrentLatitude, driver.CurrentLongitude);
            if (dist > 15) continue; // 15 km radius

            nearby.Add(new NearbyDriverDto
            {
                DriverId = driver.Id,
                FullName = $"{driver.User.FirstName} {driver.User.LastName}",
                Rating = Math.Round(driver.Rating, 1),
                DistanceKm = Math.Round(dist, 2),
                EstimatedArrivalMinutes = (int)Math.Ceiling(dist / 0.5), // ~30km/h avg
                VehicleInfo = $"{vehicle.Year} {vehicle.Make} {vehicle.Model}",
                PlateNumber = vehicle.PlateNumber,
                ProfilePhotoUrl = driver.User.ProfilePhotoUrl
            });
        }

        return nearby.OrderBy(n => n.DistanceKm).Take(10).ToList();
    }

    public async Task<DriverEarningsDto> GetEarningsAsync(Guid userId)
    {
        var driver = await _uow.Repository<Driver>().FirstOrDefaultAsync(d => d.UserId == userId);
        if (driver == null) throw new KeyNotFoundException("Driver profile not found.");

        var rides = await _uow.Repository<Ride>().FindAsync(r =>
            r.DriverId == driver.Id && r.Status == RideStatus.Completed);

        var now = DateTime.UtcNow;
        var todayStart = now.Date;
        var weekStart = now.Date.AddDays(-(int)now.DayOfWeek);
        var monthStart = new DateTime(now.Year, now.Month, 1);

        return new DriverEarningsDto
        {
            TotalEarnings = driver.TotalEarnings,
            TotalRides = driver.TotalRides,
            TodayEarnings = rides.Where(r => r.CompletedAt >= todayStart).Sum(r => r.ActualFare ?? 0) * 0.8m,
            WeekEarnings = rides.Where(r => r.CompletedAt >= weekStart).Sum(r => r.ActualFare ?? 0) * 0.8m,
            MonthEarnings = rides.Where(r => r.CompletedAt >= monthStart).Sum(r => r.ActualFare ?? 0) * 0.8m,
            TodayRides = rides.Count(r => r.CompletedAt >= todayStart),
            WeekRides = rides.Count(r => r.CompletedAt >= weekStart),
            MonthRides = rides.Count(r => r.CompletedAt >= monthStart)
        };
    }

    public async Task<string> UploadDocumentAsync(Guid userId, string documentType, Stream stream, string fileName)
    {
        var driver = await _uow.Repository<Driver>().FirstOrDefaultAsync(d => d.UserId == userId);
        if (driver == null) throw new KeyNotFoundException("Driver profile not found.");

        var url = await _fileStorage.UploadAsync(stream, fileName, $"driver-docs/{documentType}");
        switch (documentType.ToLower())
        {
            case "license": driver.LicensePhotoUrl = url; break;
            case "nationalid": driver.NationalIdPhotoUrl = url; break;
        }
        _uow.Repository<Driver>().Update(driver);
        await _uow.SaveChangesAsync();
        return url;
    }

    private static double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371;
        var dLat = ToRad(lat2 - lat1);
        var dLon = ToRad(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    private static double ToRad(double deg) => deg * (Math.PI / 180);

    private static DriverProfileDto MapDriverProfile(Driver driver) => new()
    {
        Id = driver.Id,
        UserId = driver.UserId,
        FullName = $"{driver.User.FirstName} {driver.User.LastName}",
        Email = driver.User.Email,
        PhoneNumber = driver.User.PhoneNumber,
        ProfilePhotoUrl = driver.User.ProfilePhotoUrl,
        LicenseNumber = driver.LicenseNumber,
        NationalId = driver.NationalId,
        Status = driver.Status.ToString(),
        IsVerified = driver.IsVerified,
        IsApproved = driver.IsApproved,
        Rating = Math.Round(driver.Rating, 1),
        TotalRides = driver.TotalRides,
        TotalEarnings = driver.TotalEarnings,
        CurrentLatitude = driver.CurrentLatitude,
        CurrentLongitude = driver.CurrentLongitude,
        Vehicles = driver.Vehicles.Select(v => new VehicleDto
        {
            Id = v.Id,
            Make = v.Make,
            Model = v.Model,
            Color = v.Color,
            PlateNumber = v.PlateNumber,
            Year = v.Year,
            Type = v.Type.ToString(),
            Capacity = v.Capacity,
            IsActive = v.IsActive,
            IsApproved = v.IsApproved,
            PhotoUrl = v.PhotoUrl
        }).ToList()
    };
}
