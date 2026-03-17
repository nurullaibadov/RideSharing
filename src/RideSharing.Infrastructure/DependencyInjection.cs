using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RideSharing.Application.Interfaces;
using RideSharing.Application.Services;
using RideSharing.Domain.Interfaces;
using RideSharing.Infrastructure.Data;
using RideSharing.Infrastructure.Identity;
using RideSharing.Infrastructure.Repositories;
using RideSharing.Infrastructure.Services;
using RideSharing.Infrastructure.Services.Email;

namespace RideSharing.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        // Database
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(config.GetConnectionString("DefaultConnection"),
                b => b.MigrationsAssembly("RideSharing.Infrastructure")
                       .EnableRetryOnFailure(3)));

        // Repositories & UoW
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Infrastructure services
        services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<IFileStorageService, LocalFileStorageService>();

        // Application services
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IDriverService, DriverService>();
        services.AddScoped<IVehicleService, VehicleService>();
        services.AddScoped<IRideService, RideService>();
        services.AddScoped<IAdminService, AdminService>();

        return services;
    }
}
