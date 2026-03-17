using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RideSharing.Application.DTOs.Admin;
using RideSharing.Application.DTOs.Ride;
using RideSharing.Application.Interfaces;
using RideSharing.Domain.Entities;
using RideSharing.Domain.Enums;
using RideSharing.Domain.Interfaces;

namespace RideSharing.Application.Services;

public class RideService : IRideService
{
    private readonly IUnitOfWork _uow;
    private readonly IEmailService _emailService;
    private readonly ILogger<RideService> _logger;

    public RideService(IUnitOfWork uow, IEmailService emailService, ILogger<RideService> logger)
    {
        _uow = uow;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task<FareEstimateResponseDto> EstimateFareAsync(EstimateFareDto dto)
    {
        var rule = await _uow.Repository<PricingRule>().FirstOrDefaultAsync(r =>
            r.VehicleType == dto.VehicleType && r.IsActive);

        if (rule == null) throw new InvalidOperationException("No pricing rule configured for this vehicle type.");

        var distKm = CalculateDistance(dto.PickupLatitude, dto.PickupLongitude, dto.DropoffLatitude, dto.DropoffLongitude);
        var durationMin = (int)Math.Ceiling(distKm / 0.5); // ~30km/h
        var distKmDecimal = (decimal)distKm;
        var durationMinDecimal = (decimal)durationMin;
        var fare = Math.Max(rule.MinimumFare,
            (rule.BaseFare + distKmDecimal * rule.PerKmRate + durationMinDecimal * rule.PerMinuteRate) * rule.SurgePricing);

        return new FareEstimateResponseDto
        {
            VehicleType = dto.VehicleType,
            EstimatedFare = Math.Round(fare, 2),
            EstimatedDistanceKm = Math.Round(distKm, 2),
            EstimatedDurationMinutes = durationMin,
            BaseFare = rule.BaseFare,
            PerKmRate = rule.PerKmRate,
            SurgePricing = rule.SurgePricing
        };
    }

    public async Task<RideDetailDto> RequestRideAsync(Guid passengerId, RequestRideDto dto)
    {
        var passenger = await _uow.Repository<User>().GetByIdAsync(passengerId);
        if (passenger == null) throw new KeyNotFoundException("Passenger not found.");

        // Check no active ride
        var activeRide = await _uow.Repository<Ride>().FirstOrDefaultAsync(r =>
            r.PassengerId == passengerId &&
            (r.Status == RideStatus.Requested || r.Status == RideStatus.Accepted ||
             r.Status == RideStatus.DriverArrived || r.Status == RideStatus.InProgress));
        if (activeRide != null) throw new InvalidOperationException("You already have an active ride.");

        // Check wallet if payment is wallet
        if (dto.PaymentMethod == PaymentMethod.Wallet)
        {
            var estimate = await EstimateFareAsync(new EstimateFareDto
            {
                PickupLatitude = dto.PickupLatitude,
                PickupLongitude = dto.PickupLongitude,
                DropoffLatitude = dto.DropoffLatitude,
                DropoffLongitude = dto.DropoffLongitude,
                VehicleType = dto.VehicleType
            });
            if (passenger.WalletBalance < estimate.EstimatedFare)
                throw new InvalidOperationException("Insufficient wallet balance.");
        }

        var rule = await _uow.Repository<PricingRule>().FirstOrDefaultAsync(r =>
            r.VehicleType == dto.VehicleType && r.IsActive);
        if (rule == null) throw new InvalidOperationException("No pricing configured for this vehicle type.");

        var distKm = CalculateDistance(dto.PickupLatitude, dto.PickupLongitude, dto.DropoffLatitude, dto.DropoffLongitude);
        var durationMin = (int)Math.Ceiling(distKm / 0.5);
        var distKmDec = (decimal)distKm;
        var durationMinDec = (decimal)durationMin;
        var fare = Math.Max(rule.MinimumFare,
            (rule.BaseFare + distKmDec * rule.PerKmRate + durationMinDec * rule.PerMinuteRate) * rule.SurgePricing);

        var ride = new Ride
        {
            PassengerId = passengerId,
            PickupAddress = dto.PickupAddress,
            PickupLatitude = dto.PickupLatitude,
            PickupLongitude = dto.PickupLongitude,
            DropoffAddress = dto.DropoffAddress,
            DropoffLatitude = dto.DropoffLatitude,
            DropoffLongitude = dto.DropoffLongitude,
            RequestedVehicleType = dto.VehicleType,
            PaymentMethod = dto.PaymentMethod,
            Status = RideStatus.Requested,
            EstimatedFare = Math.Round(fare, 2),
            EstimatedDistanceKm = Math.Round(distKm, 2),
            EstimatedDurationMinutes = durationMin,
            SpecialNotes = dto.SpecialNotes,
            PassengerCount = dto.PassengerCount
        };

        await _uow.Repository<Ride>().AddAsync(ride);
        await _uow.SaveChangesAsync();

        _ = _emailService.SendRideConfirmationAsync(
            passenger.Email, passenger.FirstName, ride.TrackingCode!,
            ride.PickupAddress, ride.DropoffAddress);

        ride.Passenger = passenger;
        return MapRideDetail(ride);
    }

    public async Task<RideDetailDto> AcceptRideAsync(Guid userId, Guid rideId)
    {
        var driver = await _uow.Repository<Driver>().Query()
            .Include(d => d.User)
            .Include(d => d.Vehicles.Where(v => v.IsActive && v.IsApproved))
            .FirstOrDefaultAsync(d => d.UserId == userId);

        if (driver == null) throw new KeyNotFoundException("Driver profile not found.");
        if (driver.Status != DriverStatus.Available) throw new InvalidOperationException("Driver is not available.");

        var ride = await _uow.Repository<Ride>().Query()
            .Include(r => r.Passenger)
            .FirstOrDefaultAsync(r => r.Id == rideId && r.Status == RideStatus.Requested);

        if (ride == null) throw new KeyNotFoundException("Ride not found or no longer available.");

        var vehicle = driver.Vehicles.FirstOrDefault(v => v.Type == ride.RequestedVehicleType)
                      ?? driver.Vehicles.FirstOrDefault();

        if (vehicle == null) throw new InvalidOperationException("No suitable vehicle available.");

        ride.DriverId = driver.Id;
        ride.VehicleId = vehicle.Id;
        ride.Status = RideStatus.Accepted;
        ride.AcceptedAt = DateTime.UtcNow;

        driver.Status = DriverStatus.Busy;

        _uow.Repository<Ride>().Update(ride);
        _uow.Repository<Driver>().Update(driver);
        await _uow.SaveChangesAsync();

        ride.Driver = driver;
        ride.Vehicle = vehicle;
        return MapRideDetail(ride);
    }

    public async Task<RideDetailDto> RejectRideAsync(Guid userId, Guid rideId)
    {
        var driver = await _uow.Repository<Driver>().FirstOrDefaultAsync(d => d.UserId == userId);
        if (driver == null) throw new KeyNotFoundException("Driver profile not found.");

        var ride = await _uow.Repository<Ride>().Query()
            .Include(r => r.Passenger)
            .FirstOrDefaultAsync(r => r.Id == rideId && r.DriverId == driver.Id);

        if (ride == null) throw new KeyNotFoundException("Ride not found.");

        ride.DriverId = null;
        ride.VehicleId = null;
        ride.Status = RideStatus.Requested;
        ride.AcceptedAt = null;

        driver.Status = DriverStatus.Available;
        _uow.Repository<Driver>().Update(driver);
        _uow.Repository<Ride>().Update(ride);
        await _uow.SaveChangesAsync();
        return MapRideDetail(ride);
    }

    public async Task<RideDetailDto> DriverArrivedAsync(Guid userId, Guid rideId)
    {
        var ride = await GetRideForDriverAsync(userId, rideId, RideStatus.Accepted);
        ride.Status = RideStatus.DriverArrived;
        ride.DriverArrivedAt = DateTime.UtcNow;
        _uow.Repository<Ride>().Update(ride);
        await _uow.SaveChangesAsync();
        return MapRideDetail(ride);
    }

    public async Task<RideDetailDto> StartRideAsync(Guid userId, Guid rideId)
    {
        var ride = await GetRideForDriverAsync(userId, rideId, RideStatus.DriverArrived);
        ride.Status = RideStatus.InProgress;
        ride.StartedAt = DateTime.UtcNow;
        _uow.Repository<Ride>().Update(ride);

        var driver = await _uow.Repository<Driver>().FirstOrDefaultAsync(d => d.UserId == userId);
        if (driver != null) { driver.Status = DriverStatus.OnRide; _uow.Repository<Driver>().Update(driver); }

        await _uow.SaveChangesAsync();
        return MapRideDetail(ride);
    }

    public async Task<RideDetailDto> CompleteRideAsync(Guid userId, Guid rideId, double? actualDistance)
    {
        var driver = await _uow.Repository<Driver>().FirstOrDefaultAsync(d => d.UserId == userId);
        if (driver == null) throw new KeyNotFoundException("Driver profile not found.");

        var ride = await _uow.Repository<Ride>().Query()
            .Include(r => r.Passenger)
            .Include(r => r.Driver).ThenInclude(d => d!.User)
            .Include(r => r.Vehicle)
            .FirstOrDefaultAsync(r => r.Id == rideId && r.DriverId == driver.Id && r.Status == RideStatus.InProgress);

        if (ride == null) throw new KeyNotFoundException("Ride not found.");

        var now = DateTime.UtcNow;
        var durationMin = ride.StartedAt.HasValue ? (int)(now - ride.StartedAt.Value).TotalMinutes : ride.EstimatedDurationMinutes ?? 0;

        var rule = await _uow.Repository<PricingRule>().FirstOrDefaultAsync(r =>
            r.VehicleType == ride.RequestedVehicleType && r.IsActive);

        double distKm = actualDistance ?? ride.EstimatedDistanceKm ?? 0;
        decimal actualFare = ride.EstimatedFare;
        if (rule != null)
        {
            var distKmDec = (decimal)distKm;
            var durationMinDec = (decimal)durationMin;
            actualFare = Math.Max(rule.MinimumFare,
                (rule.BaseFare + distKmDec * rule.PerKmRate + durationMinDec * rule.PerMinuteRate) * rule.SurgePricing);
            actualFare = Math.Round(actualFare, 2);
        }

        ride.Status = RideStatus.Completed;
        ride.CompletedAt = now;
        ride.ActualFare = actualFare;
        ride.ActualDistanceKm = distKm;
        ride.ActualDurationMinutes = durationMin;
        ride.PaymentStatus = ride.PaymentMethod == PaymentMethod.Cash ? PaymentStatus.Completed : PaymentStatus.Pending;

        driver.Status = DriverStatus.Available;
        driver.TotalRides++;
        driver.TotalEarnings += actualFare * 0.8m;
        _uow.Repository<Driver>().Update(driver);

        // Wallet payment
        if (ride.PaymentMethod == PaymentMethod.Wallet)
        {
            var passenger = await _uow.Repository<User>().GetByIdAsync(ride.PassengerId);
            if (passenger != null)
            {
                passenger.WalletBalance -= actualFare;
                var tx = new WalletTransaction
                {
                    UserId = passenger.Id,
                    Amount = -actualFare,
                    Type = "Debit",
                    Description = $"Ride #{ride.TrackingCode}",
                    BalanceAfter = passenger.WalletBalance
                };
                await _uow.Repository<WalletTransaction>().AddAsync(tx);
                _uow.Repository<User>().Update(passenger);
            }
            ride.PaymentStatus = PaymentStatus.Completed;
        }

        var payment = new Payment
        {
            RideId = ride.Id,
            PassengerId = ride.PassengerId,
            DriverId = driver.Id,
            Amount = actualFare,
            Method = ride.PaymentMethod,
            Status = ride.PaymentStatus,
            ProcessedAt = now,
            DriverShare = actualFare * 0.8m,
            PlatformShare = actualFare * 0.2m
        };
        await _uow.Repository<Payment>().AddAsync(payment);

        _uow.Repository<Ride>().Update(ride);
        await _uow.SaveChangesAsync();

        _ = _emailService.SendRideCompletedAsync(ride.Passenger.Email, ride.Passenger.FirstName, actualFare, ride.TrackingCode!);

        return MapRideDetail(ride);
    }

    public async Task<RideDetailDto> CancelRideAsync(Guid userId, Guid rideId, CancelRideDto dto)
    {
        var ride = await _uow.Repository<Ride>().Query()
            .Include(r => r.Passenger)
            .Include(r => r.Driver).ThenInclude(d => d!.User)
            .Include(r => r.Vehicle)
            .FirstOrDefaultAsync(r => r.Id == rideId &&
                (r.PassengerId == userId || (r.Driver != null && r.Driver.UserId == userId)));

        if (ride == null) throw new KeyNotFoundException("Ride not found.");

        var cancellableStatuses = new[] { RideStatus.Requested, RideStatus.Accepted, RideStatus.DriverArrived };
        if (!cancellableStatuses.Contains(ride.Status))
            throw new InvalidOperationException($"Cannot cancel a ride in {ride.Status} status.");

        ride.Status = RideStatus.Cancelled;
        ride.CancelledAt = DateTime.UtcNow;
        ride.CancellationReason = dto.Reason;
        ride.CancellationNote = dto.Note;

        if (ride.DriverId.HasValue)
        {
            var driver = await _uow.Repository<Driver>().GetByIdAsync(ride.DriverId.Value);
            if (driver != null) { driver.Status = DriverStatus.Available; _uow.Repository<Driver>().Update(driver); }
        }

        _uow.Repository<Ride>().Update(ride);
        await _uow.SaveChangesAsync();
        return MapRideDetail(ride);
    }

    public async Task<RideDetailDto> GetRideAsync(Guid rideId)
    {
        var ride = await _uow.Repository<Ride>().Query()
            .Include(r => r.Passenger)
            .Include(r => r.Driver).ThenInclude(d => d!.User)
            .Include(r => r.Vehicle)
            .Include(r => r.Review)
            .FirstOrDefaultAsync(r => r.Id == rideId);

        if (ride == null) throw new KeyNotFoundException("Ride not found.");
        return MapRideDetail(ride);
    }

    public async Task<RideDetailDto?> GetActiveRideAsync(Guid userId)
    {
        var user = await _uow.Repository<User>().GetByIdAsync(userId);
        if (user == null) return null;

        Ride? ride = null;
        if (user.Role == UserRole.Passenger)
        {
            ride = await _uow.Repository<Ride>().Query()
                .Include(r => r.Passenger)
                .Include(r => r.Driver).ThenInclude(d => d!.User)
                .Include(r => r.Vehicle)
                .FirstOrDefaultAsync(r => r.PassengerId == userId &&
                    (r.Status == RideStatus.Requested || r.Status == RideStatus.Accepted ||
                     r.Status == RideStatus.DriverArrived || r.Status == RideStatus.InProgress));
        }
        else if (user.Role == UserRole.Driver)
        {
            var driver = await _uow.Repository<Driver>().FirstOrDefaultAsync(d => d.UserId == userId);
            if (driver != null)
            {
                ride = await _uow.Repository<Ride>().Query()
                    .Include(r => r.Passenger)
                    .Include(r => r.Driver).ThenInclude(d => d!.User)
                    .Include(r => r.Vehicle)
                    .FirstOrDefaultAsync(r => r.DriverId == driver.Id &&
                        (r.Status == RideStatus.Accepted || r.Status == RideStatus.DriverArrived || r.Status == RideStatus.InProgress));
            }
        }

        return ride == null ? null : MapRideDetail(ride);
    }

    public async Task<PagedResultDto<RideListDto>> GetRideHistoryAsync(Guid userId, QueryParams q)
    {
        var user = await _uow.Repository<User>().GetByIdAsync(userId);
        if (user == null) throw new KeyNotFoundException("User not found.");

        IQueryable<Ride> query;
        if (user.Role == UserRole.Driver)
        {
            var driver = await _uow.Repository<Driver>().FirstOrDefaultAsync(d => d.UserId == userId);
            query = _uow.Repository<Ride>().Query().Where(r => r.DriverId == driver!.Id);
        }
        else
        {
            query = _uow.Repository<Ride>().Query().Where(r => r.PassengerId == userId);
        }

        query = query.Where(r => r.Status == RideStatus.Completed || r.Status == RideStatus.Cancelled);

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(r => r.CreatedAt)
            .Skip((q.PageNumber - 1) * q.PageSize)
            .Take(q.PageSize)
            .Select(r => new RideListDto
            {
                Id = r.Id,
                TrackingCode = r.TrackingCode!,
                Status = r.Status.ToString(),
                PickupAddress = r.PickupAddress,
                DropoffAddress = r.DropoffAddress,
                ActualFare = r.ActualFare,
                EstimatedFare = r.EstimatedFare,
                CreatedAt = r.CreatedAt,
                CompletedAt = r.CompletedAt
            }).ToListAsync();

        return new PagedResultDto<RideListDto>
        {
            Items = items,
            TotalCount = total,
            PageNumber = q.PageNumber,
            PageSize = q.PageSize
        };
    }

    public async Task<bool> SubmitReviewAsync(Guid userId, SubmitReviewDto dto)
    {
        var ride = await _uow.Repository<Ride>().Query()
            .Include(r => r.Driver)
            .FirstOrDefaultAsync(r => r.Id == dto.RideId && r.Status == RideStatus.Completed);

        if (ride == null) throw new KeyNotFoundException("Completed ride not found.");

        var alreadyReviewed = await _uow.Repository<Review>().AnyAsync(rv =>
            rv.RideId == dto.RideId && rv.ReviewerId == userId);
        if (alreadyReviewed) throw new InvalidOperationException("You have already reviewed this ride.");

        bool isPassenger = ride.PassengerId == userId;
        Guid revieweeId = isPassenger ? (ride.Driver?.UserId ?? Guid.Empty) : ride.PassengerId;

        if (revieweeId == Guid.Empty) throw new InvalidOperationException("Cannot determine reviewee.");

        var review = new Review
        {
            RideId = ride.Id,
            ReviewerId = userId,
            RevieweeId = revieweeId,
            Rating = dto.Rating,
            Comment = dto.Comment,
            IsDriverReview = isPassenger
        };

        await _uow.Repository<Review>().AddAsync(review);

        // Update driver rating
        if (isPassenger && ride.Driver != null)
        {
            var driver = await _uow.Repository<Driver>().GetByIdAsync(ride.Driver.Id);
            if (driver != null)
            {
                driver.TotalReviews++;
                driver.Rating = ((driver.Rating * (driver.TotalReviews - 1)) + (double)dto.Rating) / driver.TotalReviews;
                _uow.Repository<Driver>().Update(driver);
            }
        }

        await _uow.SaveChangesAsync();
        return true;
    }

    private async Task<Ride> GetRideForDriverAsync(Guid userId, Guid rideId, RideStatus expectedStatus)
    {
        var driver = await _uow.Repository<Driver>().FirstOrDefaultAsync(d => d.UserId == userId);
        if (driver == null) throw new KeyNotFoundException("Driver profile not found.");

        var ride = await _uow.Repository<Ride>().Query()
            .Include(r => r.Passenger)
            .Include(r => r.Driver).ThenInclude(d => d!.User)
            .Include(r => r.Vehicle)
            .FirstOrDefaultAsync(r => r.Id == rideId && r.DriverId == driver.Id && r.Status == expectedStatus);

        if (ride == null) throw new KeyNotFoundException($"Ride not found or not in {expectedStatus} status.");
        return ride;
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

    private static RideDetailDto MapRideDetail(Ride r) => new()
    {
        Id = r.Id,
        TrackingCode = r.TrackingCode ?? string.Empty,
        Status = r.Status.ToString(),
        PickupAddress = r.PickupAddress,
        PickupLatitude = r.PickupLatitude,
        PickupLongitude = r.PickupLongitude,
        DropoffAddress = r.DropoffAddress,
        DropoffLatitude = r.DropoffLatitude,
        DropoffLongitude = r.DropoffLongitude,
        EstimatedFare = r.EstimatedFare,
        ActualFare = r.ActualFare,
        EstimatedDistanceKm = r.EstimatedDistanceKm,
        ActualDistanceKm = r.ActualDistanceKm,
        EstimatedDurationMinutes = r.EstimatedDurationMinutes,
        ActualDurationMinutes = r.ActualDurationMinutes,
        PaymentMethod = r.PaymentMethod.ToString(),
        PaymentStatus = r.PaymentStatus.ToString(),
        VehicleType = r.RequestedVehicleType.ToString(),
        Passenger = r.Passenger == null ? null : new PassengerSummaryDto
        {
            Id = r.Passenger.Id,
            FullName = $"{r.Passenger.FirstName} {r.Passenger.LastName}",
            ProfilePhotoUrl = r.Passenger.ProfilePhotoUrl,
            PhoneNumber = r.Passenger.PhoneNumber
        },
        Driver = r.Driver == null ? null : new DriverSummaryDto
        {
            Id = r.Driver.Id,
            FullName = $"{r.Driver.User.FirstName} {r.Driver.User.LastName}",
            ProfilePhotoUrl = r.Driver.User.ProfilePhotoUrl,
            PhoneNumber = r.Driver.User.PhoneNumber,
            Rating = r.Driver.Rating,
            CurrentLatitude = r.Driver.CurrentLatitude,
            CurrentLongitude = r.Driver.CurrentLongitude
        },
        Vehicle = r.Vehicle == null ? null : new VehicleSummaryDto
        {
            Make = r.Vehicle.Make,
            Model = r.Vehicle.Model,
            Color = r.Vehicle.Color,
            PlateNumber = r.Vehicle.PlateNumber,
            PhotoUrl = r.Vehicle.PhotoUrl
        },
        CreatedAt = r.CreatedAt,
        AcceptedAt = r.AcceptedAt,
        StartedAt = r.StartedAt,
        CompletedAt = r.CompletedAt,
        CancelledAt = r.CancelledAt,
        CancellationNote = r.CancellationNote,
        SpecialNotes = r.SpecialNotes,
        Review = r.Review == null ? null : new ReviewDto
        {
            Id = r.Review.Id,
            Rating = r.Review.Rating,
            Comment = r.Review.Comment,
            CreatedAt = r.Review.CreatedAt
        }
    };
}
