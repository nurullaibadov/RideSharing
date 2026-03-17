using RideSharing.Application.DTOs.Auth;
using RideSharing.Application.DTOs.User;
using RideSharing.Application.DTOs.Driver;
using RideSharing.Application.DTOs.Ride;
using RideSharing.Application.DTOs.Vehicle;
using RideSharing.Application.DTOs.Admin;

namespace RideSharing.Application.Interfaces;

public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(RegisterDto dto);
    Task<AuthResponseDto> LoginAsync(LoginDto dto);
    Task<AuthResponseDto> RefreshTokenAsync(string refreshToken);
    Task<bool> LogoutAsync(Guid userId);
    Task<bool> ForgotPasswordAsync(ForgotPasswordDto dto);
    Task<bool> ResetPasswordAsync(ResetPasswordDto dto);
    Task<bool> VerifyEmailAsync(VerifyEmailDto dto);
    Task<bool> ResendVerificationEmailAsync(Guid userId);
    Task<bool> ChangePasswordAsync(Guid userId, ChangePasswordDto dto);
}

public interface IUserService
{
    Task<UserProfileDto> GetProfileAsync(Guid userId);
    Task<UserProfileDto> UpdateProfileAsync(Guid userId, UpdateProfileDto dto);
    Task<string> UploadProfilePhotoAsync(Guid userId, Stream fileStream, string fileName);
    Task<WalletDto> GetWalletAsync(Guid userId);
    Task<bool> TopUpWalletAsync(Guid userId, TopUpWalletDto dto);
}

public interface IDriverService
{
    Task<DriverProfileDto> GetDriverProfileAsync(Guid userId);
    Task<DriverProfileDto> RegisterDriverAsync(Guid userId, DriverRegisterDto dto);
    Task<bool> UpdateLocationAsync(Guid userId, UpdateDriverLocationDto dto);
    Task<bool> UpdateStatusAsync(Guid userId, UpdateDriverStatusDto dto);
    Task<List<NearbyDriverDto>> GetNearbyDriversAsync(double lat, double lng, VehicleTypeFilter? vehicleType);
    Task<DriverEarningsDto> GetEarningsAsync(Guid userId);
    Task<string> UploadDocumentAsync(Guid userId, string documentType, Stream stream, string fileName);
}

public interface IVehicleService
{
    Task<VehicleDto> AddVehicleAsync(Guid userId, AddVehicleDto dto);
    Task<VehicleDto> UpdateVehicleAsync(Guid userId, Guid vehicleId, UpdateVehicleDto dto);
    Task<bool> DeleteVehicleAsync(Guid userId, Guid vehicleId);
    Task<List<VehicleDto>> GetMyVehiclesAsync(Guid userId);
    Task<string> UploadVehicleDocumentAsync(Guid userId, Guid vehicleId, string docType, Stream stream, string fileName);
}

public interface IRideService
{
    Task<RideDetailDto> RequestRideAsync(Guid passengerId, RequestRideDto dto);
    Task<FareEstimateResponseDto> EstimateFareAsync(EstimateFareDto dto);
    Task<RideDetailDto> AcceptRideAsync(Guid userId, Guid rideId);
    Task<RideDetailDto> RejectRideAsync(Guid userId, Guid rideId);
    Task<RideDetailDto> DriverArrivedAsync(Guid userId, Guid rideId);
    Task<RideDetailDto> StartRideAsync(Guid userId, Guid rideId);
    Task<RideDetailDto> CompleteRideAsync(Guid userId, Guid rideId, double? actualDistance);
    Task<RideDetailDto> CancelRideAsync(Guid userId, Guid rideId, CancelRideDto dto);
    Task<RideDetailDto> GetRideAsync(Guid rideId);
    Task<RideDetailDto?> GetActiveRideAsync(Guid userId);
    Task<PagedResultDto<RideListDto>> GetRideHistoryAsync(Guid userId, QueryParams queryParams);
    Task<bool> SubmitReviewAsync(Guid userId, SubmitReviewDto dto);
}

public interface IAdminService
{
    Task<AdminDashboardDto> GetDashboardAsync();
    Task<PagedResultDto<AdminUserListDto>> GetUsersAsync(QueryParams queryParams, string? role, string? status);
    Task<bool> UpdateUserStatusAsync(Guid userId, UpdateUserStatusDto dto);
    Task<PagedResultDto<AdminRideListDto>> GetRidesAsync(QueryParams queryParams, string? status);
    Task<List<DriverProfileDto>> GetPendingDriverApprovalsAsync();
    Task<bool> ApproveDriverAsync(Guid driverId, ApproveDriverDto dto);
    Task<bool> ApproveVehicleAsync(Guid vehicleId, ApproveVehicleDto dto);
    Task<List<PricingRuleDto>> GetPricingRulesAsync();
    Task<PricingRuleDto> UpdatePricingRuleAsync(UpdatePricingDto dto);
}

public interface IEmailService
{
    Task SendEmailVerificationAsync(string email, string name, string token, Guid userId);
    Task SendPasswordResetAsync(string email, string name, string token);
    Task SendWelcomeEmailAsync(string email, string name);
    Task SendRideConfirmationAsync(string email, string name, string trackingCode, string pickup, string dropoff);
    Task SendRideCompletedAsync(string email, string name, decimal fare, string trackingCode);
    Task SendDriverApprovedAsync(string email, string name);
    Task SendDriverRejectedAsync(string email, string name, string reason);
    Task SendGenericEmailAsync(string to, string subject, string body);
}

public interface IJwtService
{
    string GenerateAccessToken(Guid userId, string email, string role);
    string GenerateRefreshToken();
    bool ValidateToken(string token);
    Guid GetUserIdFromToken(string token);
}

public interface IFileStorageService
{
    Task<string> UploadAsync(Stream stream, string fileName, string folder);
    Task<bool> DeleteAsync(string filePath);
    string GetPublicUrl(string filePath);
}


