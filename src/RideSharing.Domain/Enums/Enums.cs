namespace RideSharing.Domain.Enums;

public enum UserRole
{
    Passenger = 1,
    Driver = 2,
    Admin = 3
}

public enum UserStatus
{
    Active = 1,
    Inactive = 2,
    Banned = 3,
    PendingVerification = 4
}

public enum DriverStatus
{
    Offline = 1,
    Available = 2,
    Busy = 3,
    OnRide = 4
}

public enum RideStatus
{
    Requested = 1,
    Accepted = 2,
    DriverArrived = 3,
    InProgress = 4,
    Completed = 5,
    Cancelled = 6,
    NoDriverFound = 7
}

public enum VehicleType
{
    Economy = 1,
    Comfort = 2,
    Business = 3,
    SUV = 4,
    Van = 5
}

public enum PaymentMethod
{
    Cash = 1,
    Card = 2,
    Wallet = 3
}

public enum PaymentStatus
{
    Pending = 1,
    Completed = 2,
    Failed = 3,
    Refunded = 4
}

public enum CancellationReason
{
    DriverNotFound = 1,
    PassengerCancelled = 2,
    DriverCancelled = 3,
    EmergencyCancel = 4,
    Other = 5
}

public enum VerificationType
{
    Email = 1,
    Phone = 2,
    PasswordReset = 3
}
