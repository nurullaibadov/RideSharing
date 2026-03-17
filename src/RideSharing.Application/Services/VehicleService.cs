using RideSharing.Application.DTOs.Vehicle;
using RideSharing.Application.Interfaces;
using RideSharing.Domain.Entities;
using RideSharing.Domain.Interfaces;

namespace RideSharing.Application.Services;

public class VehicleService : IVehicleService
{
    private readonly IUnitOfWork _uow;
    private readonly IFileStorageService _fileStorage;

    public VehicleService(IUnitOfWork uow, IFileStorageService fileStorage)
    {
        _uow = uow;
        _fileStorage = fileStorage;
    }

    public async Task<VehicleDto> AddVehicleAsync(Guid userId, AddVehicleDto dto)
    {
        var driver = await _uow.Repository<Driver>().FirstOrDefaultAsync(d => d.UserId == userId);
        if (driver == null) throw new KeyNotFoundException("Driver profile not found.");

        var plateExists = await _uow.Repository<Vehicle>().AnyAsync(v => v.PlateNumber == dto.PlateNumber && !v.IsDeleted);
        if (plateExists) throw new InvalidOperationException("Plate number already registered.");

        var vehicle = new Vehicle
        {
            DriverId = driver.Id,
            Make = dto.Make.Trim(),
            Model = dto.Model.Trim(),
            Color = dto.Color.Trim(),
            PlateNumber = dto.PlateNumber.ToUpper().Trim(),
            Year = dto.Year,
            Type = dto.Type,
            Capacity = dto.Capacity,
            IsActive = true,
            IsApproved = false
        };

        await _uow.Repository<Vehicle>().AddAsync(vehicle);
        await _uow.SaveChangesAsync();
        return MapVehicle(vehicle);
    }

    public async Task<VehicleDto> UpdateVehicleAsync(Guid userId, Guid vehicleId, UpdateVehicleDto dto)
    {
        var driver = await _uow.Repository<Driver>().FirstOrDefaultAsync(d => d.UserId == userId);
        if (driver == null) throw new KeyNotFoundException("Driver not found.");

        var vehicle = await _uow.Repository<Vehicle>().FirstOrDefaultAsync(v => v.Id == vehicleId && v.DriverId == driver.Id && !v.IsDeleted);
        if (vehicle == null) throw new KeyNotFoundException("Vehicle not found.");

        if (dto.Color != null) vehicle.Color = dto.Color;
        if (dto.IsActive.HasValue) vehicle.IsActive = dto.IsActive.Value;
        vehicle.UpdatedAt = DateTime.UtcNow;

        _uow.Repository<Vehicle>().Update(vehicle);
        await _uow.SaveChangesAsync();
        return MapVehicle(vehicle);
    }

    public async Task<bool> DeleteVehicleAsync(Guid userId, Guid vehicleId)
    {
        var driver = await _uow.Repository<Driver>().FirstOrDefaultAsync(d => d.UserId == userId);
        if (driver == null) throw new KeyNotFoundException("Driver not found.");

        var vehicle = await _uow.Repository<Vehicle>().FirstOrDefaultAsync(v => v.Id == vehicleId && v.DriverId == driver.Id && !v.IsDeleted);
        if (vehicle == null) throw new KeyNotFoundException("Vehicle not found.");

        _uow.Repository<Vehicle>().SoftDelete(vehicle);
        await _uow.SaveChangesAsync();
        return true;
    }

    public async Task<List<VehicleDto>> GetMyVehiclesAsync(Guid userId)
    {
        var driver = await _uow.Repository<Driver>().FirstOrDefaultAsync(d => d.UserId == userId);
        if (driver == null) throw new KeyNotFoundException("Driver not found.");

        var vehicles = await _uow.Repository<Vehicle>().FindAsync(v => v.DriverId == driver.Id && !v.IsDeleted);
        return vehicles.Select(MapVehicle).ToList();
    }

    public async Task<string> UploadVehicleDocumentAsync(Guid userId, Guid vehicleId, string docType, Stream stream, string fileName)
    {
        var driver = await _uow.Repository<Driver>().FirstOrDefaultAsync(d => d.UserId == userId);
        if (driver == null) throw new KeyNotFoundException("Driver not found.");

        var vehicle = await _uow.Repository<Vehicle>().FirstOrDefaultAsync(v => v.Id == vehicleId && v.DriverId == driver.Id);
        if (vehicle == null) throw new KeyNotFoundException("Vehicle not found.");

        var url = await _fileStorage.UploadAsync(stream, fileName, $"vehicle-docs/{docType}");
        switch (docType.ToLower())
        {
            case "photo": vehicle.PhotoUrl = url; break;
            case "insurance": vehicle.InsuranceDocUrl = url; break;
            case "registration": vehicle.RegistrationDocUrl = url; break;
        }
        vehicle.UpdatedAt = DateTime.UtcNow;
        _uow.Repository<Vehicle>().Update(vehicle);
        await _uow.SaveChangesAsync();
        return url;
    }

    private static VehicleDto MapVehicle(Vehicle v) => new()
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
    };
}
