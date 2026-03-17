using BCrypt.Net;
using Microsoft.EntityFrameworkCore;
using RideSharing.Domain.Entities;

namespace RideSharing.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Ride> Rides => Set<Ride>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<VerificationToken> VerificationTokens => Set<VerificationToken>();
    public DbSet<WalletTransaction> WalletTransactions => Set<WalletTransaction>();
    public DbSet<PricingRule> PricingRules => Set<PricingRule>();
    public DbSet<AdminSetting> AdminSettings => Set<AdminSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Global soft delete filter
        modelBuilder.Entity<User>().HasQueryFilter(e => !e.IsDeleted);
        modelBuilder.Entity<Driver>().HasQueryFilter(e => !e.IsDeleted);
        modelBuilder.Entity<Vehicle>().HasQueryFilter(e => !e.IsDeleted);
        modelBuilder.Entity<Ride>().HasQueryFilter(e => !e.IsDeleted);
        modelBuilder.Entity<Payment>().HasQueryFilter(e => !e.IsDeleted);

        // User
        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
            e.HasIndex(u => u.PhoneNumber);
            e.Property(u => u.WalletBalance).HasColumnType("decimal(18,2)");
            e.Property(u => u.Email).HasMaxLength(256);
            e.Property(u => u.FirstName).HasMaxLength(100);
            e.Property(u => u.LastName).HasMaxLength(100);
        });

        // Driver
        modelBuilder.Entity<Driver>(e =>
        {
            // NoAction: soft-delete is used, physical delete is rare
            e.HasOne(d => d.User).WithOne(u => u.Driver)
                .HasForeignKey<Driver>(d => d.UserId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(d => d.LicenseNumber).IsUnique();
            e.Property(d => d.TotalEarnings).HasColumnType("decimal(18,2)");
            e.Property(d => d.Rating).HasColumnType("float");
        });

        // Vehicle
        modelBuilder.Entity<Vehicle>(e =>
        {
            // NoAction instead of Cascade — SQL Server doesn't allow multiple cascade paths
            // (User->Driver->Vehicle and User->Driver->Ride->Vehicle would be two paths)
            e.HasOne(v => v.Driver).WithMany(d => d.Vehicles)
                .HasForeignKey(v => v.DriverId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(v => v.PlateNumber).IsUnique();
        });

        // Ride
        modelBuilder.Entity<Ride>(e =>
        {
            e.HasOne(r => r.Passenger).WithMany(u => u.PassengerRides)
                .HasForeignKey(r => r.PassengerId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(r => r.Driver).WithMany(d => d.Rides)
                .HasForeignKey(r => r.DriverId).OnDelete(DeleteBehavior.NoAction).IsRequired(false);
            e.HasOne(r => r.Vehicle).WithMany(v => v.Rides)
                .HasForeignKey(r => r.VehicleId).OnDelete(DeleteBehavior.NoAction).IsRequired(false);
            e.Property(r => r.EstimatedFare).HasColumnType("decimal(18,2)");
            e.Property(r => r.ActualFare).HasColumnType("decimal(18,2)");
            e.HasIndex(r => r.TrackingCode).IsUnique();
            e.HasIndex(r => r.Status);
            e.HasIndex(r => r.PassengerId);
        });

        // Payment
        modelBuilder.Entity<Payment>(e =>
        {
            e.HasOne(p => p.Ride).WithOne(r => r.Payment)
                .HasForeignKey<Payment>(p => p.RideId).OnDelete(DeleteBehavior.NoAction);
            e.Property(p => p.Amount).HasColumnType("decimal(18,2)");
            e.Property(p => p.DriverShare).HasColumnType("decimal(18,2)");
            e.Property(p => p.PlatformShare).HasColumnType("decimal(18,2)");
        });

        // Review
        modelBuilder.Entity<Review>(e =>
        {
            e.HasOne(rv => rv.Ride).WithOne(r => r.Review)
                .HasForeignKey<Review>(rv => rv.RideId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(rv => rv.Reviewer).WithMany(u => u.ReviewsGiven)
                .HasForeignKey(rv => rv.ReviewerId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(rv => rv.Reviewee).WithMany(u => u.ReviewsReceived)
                .HasForeignKey(rv => rv.RevieweeId).OnDelete(DeleteBehavior.NoAction);
        });

        // VerificationToken
        modelBuilder.Entity<VerificationToken>(e =>
        {
            e.HasOne(vt => vt.User).WithMany(u => u.VerificationTokens)
                .HasForeignKey(vt => vt.UserId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(vt => vt.Token);
        });

        // WalletTransaction
        modelBuilder.Entity<WalletTransaction>(e =>
        {
            e.HasOne(wt => wt.User).WithMany(u => u.WalletTransactions)
                .HasForeignKey(wt => wt.UserId).OnDelete(DeleteBehavior.NoAction);
            e.Property(wt => wt.Amount).HasColumnType("decimal(18,2)");
            e.Property(wt => wt.BalanceAfter).HasColumnType("decimal(18,2)");
        });

        // PricingRule
        modelBuilder.Entity<PricingRule>(e =>
        {
            e.HasIndex(pr => pr.VehicleType).IsUnique();
            e.Property(pr => pr.BaseFare).HasColumnType("decimal(18,2)");
            e.Property(pr => pr.PerKmRate).HasColumnType("decimal(18,4)");
            e.Property(pr => pr.PerMinuteRate).HasColumnType("decimal(18,4)");
            e.Property(pr => pr.MinimumFare).HasColumnType("decimal(18,2)");
            e.Property(pr => pr.SurgePricing).HasColumnType("decimal(5,2)");
        });

        // AdminSetting
        modelBuilder.Entity<AdminSetting>(e =>
        {
            e.HasIndex(a => a.Key).IsUnique();
        });

        // Seed pricing rules
        modelBuilder.Entity<PricingRule>().HasData(
            new PricingRule { Id = Guid.Parse("11111111-1111-1111-1111-111111111111"), VehicleType = Domain.Enums.VehicleType.Economy, BaseFare = 1.50m, PerKmRate = 0.50m, PerMinuteRate = 0.10m, MinimumFare = 3.00m, SurgePricing = 1.0m, IsActive = true },
            new PricingRule { Id = Guid.Parse("22222222-2222-2222-2222-222222222222"), VehicleType = Domain.Enums.VehicleType.Comfort, BaseFare = 2.00m, PerKmRate = 0.75m, PerMinuteRate = 0.15m, MinimumFare = 4.00m, SurgePricing = 1.0m, IsActive = true },
            new PricingRule { Id = Guid.Parse("33333333-3333-3333-3333-333333333333"), VehicleType = Domain.Enums.VehicleType.Business, BaseFare = 3.00m, PerKmRate = 1.00m, PerMinuteRate = 0.20m, MinimumFare = 6.00m, SurgePricing = 1.0m, IsActive = true },
            new PricingRule { Id = Guid.Parse("44444444-4444-4444-4444-444444444444"), VehicleType = Domain.Enums.VehicleType.SUV, BaseFare = 2.50m, PerKmRate = 0.90m, PerMinuteRate = 0.18m, MinimumFare = 5.00m, SurgePricing = 1.0m, IsActive = true },
            new PricingRule { Id = Guid.Parse("55555555-5555-5555-5555-555555555555"), VehicleType = Domain.Enums.VehicleType.Van, BaseFare = 3.50m, PerKmRate = 1.20m, PerMinuteRate = 0.25m, MinimumFare = 7.00m, SurgePricing = 1.0m, IsActive = true }
        );

        // Seed admin user
        modelBuilder.Entity<User>().HasData(new User
        {
            Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            FirstName = "Super",
            LastName = "Admin",
            Email = "admin@ridesharing.com",
            PhoneNumber = "+994501234567",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123456"),
            Role = Domain.Enums.UserRole.Admin,
            Status = Domain.Enums.UserStatus.Active,
            IsEmailVerified = true
        });
    }
}
