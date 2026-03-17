# 🚗 RideSharing System Backend API

A production-ready Ride-Sharing backend built with **ASP.NET Core 8**, **SQL Server**, **Onion Architecture**, **JWT Auth**, **SMTP Email**, and a full **Admin Panel API**.

---

## 📐 Architecture

```
RideSharing/
├── src/
│   ├── RideSharing.Domain/          ← Core business entities & interfaces (no dependencies)
│   │   ├── Common/BaseEntity.cs
│   │   ├── Entities/                ← User, Driver, Vehicle, Ride, Payment, Review...
│   │   ├── Enums/                   ← UserRole, RideStatus, VehicleType...
│   │   └── Interfaces/              ← IRepository<T>, IUnitOfWork
│   │
│   ├── RideSharing.Application/     ← Business logic, DTOs, Service interfaces
│   │   ├── DTOs/                    ← Auth, User, Driver, Vehicle, Ride, Admin DTOs
│   │   ├── Interfaces/              ← IAuthService, IRideService, IEmailService...
│   │   └── Services/                ← AuthService, RideService, DriverService...
│   │
│   ├── RideSharing.Infrastructure/  ← EF Core, JWT, SMTP, File Storage
│   │   ├── Data/AppDbContext.cs     ← EF Core + Fluent API + Seed Data
│   │   ├── Repositories/           ← Repository<T>, UnitOfWork
│   │   ├── Identity/JwtService.cs
│   │   └── Services/               ← EmailService (SMTP), LocalFileStorageService
│   │
│   └── RideSharing.API/            ← Controllers, Middleware, Program.cs
│       ├── Controllers/            ← Auth, Users, Drivers, Vehicles, Rides, Admin
│       ├── Middleware/             ← Global exception handling
│       └── Program.cs             ← Startup, DI, Swagger, JWT config
└── RideSharing.sln
```

---

## 📦 NuGet Packages

### RideSharing.Application
| Package | Version | Purpose |
|---------|---------|---------|
| `BCrypt.Net-Next` | 4.0.3 | Password hashing |
| `Microsoft.EntityFrameworkCore` | 8.0.0 | EF Core abstractions |
| `Microsoft.Extensions.Logging.Abstractions` | 8.0.0 | Logging interfaces |

### RideSharing.Infrastructure
| Package | Version | Purpose |
|---------|---------|---------|
| `Microsoft.EntityFrameworkCore.SqlServer` | 8.0.0 | SQL Server provider |
| `Microsoft.EntityFrameworkCore.Tools` | 8.0.0 | Migrations CLI |
| `Microsoft.EntityFrameworkCore.Design` | 8.0.0 | Design-time tools |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | 8.0.0 | JWT authentication |
| `System.IdentityModel.Tokens.Jwt` | 7.3.1 | JWT token generation |
| `Microsoft.IdentityModel.Tokens` | 7.3.1 | Token validation |
| `BCrypt.Net-Next` | 4.0.3 | Password hashing |

### RideSharing.API
| Package | Version | Purpose |
|---------|---------|---------|
| `Swashbuckle.AspNetCore` | 6.6.2 | Swagger/OpenAPI |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | 8.0.0 | JWT middleware |
| `AspNetCore.HealthChecks.SqlServer` | 8.0.1 | SQL Server health check |
| `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore` | 8.0.0 | EF health check |

---

## 🚀 Getting Started

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [SQL Server](https://www.microsoft.com/en-us/sql-server) (LocalDB, Express, or Full)
- Gmail account (for SMTP) or any SMTP provider

### Step 1: Clone & Configure

```bash
cd RideSharing
```

Edit `src/RideSharing.API/appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=RideSharingDb;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "Jwt": {
    "Secret": "YOUR_SECRET_KEY_MINIMUM_32_CHARACTERS_HERE",
    "Issuer": "RideSharingAPI",
    "Audience": "RideSharingClients",
    "ExpiryHours": "24"
  },
  "Smtp": {
    "Host": "smtp.gmail.com",
    "Port": "587",
    "Username": "your-email@gmail.com",
    "Password": "your-16-char-app-password",
    "FromEmail": "noreply@rideshare.com",
    "FromName": "RideShare",
    "EnableSsl": "true"
  }
}
```

> **Gmail Setup**: Go to Google Account → Security → 2-Step Verification → App Passwords → Generate a 16-char password.

### Step 2: Install Packages

```bash
dotnet restore
```

### Step 3: Run Database Migrations

```bash
# Create migration (first time only)
dotnet ef migrations add InitialCreate \
  --project src/RideSharing.Infrastructure \
  --startup-project src/RideSharing.API

# Apply migration (creates DB + seeds data)
dotnet ef database update \
  --project src/RideSharing.Infrastructure \
  --startup-project src/RideSharing.API
```

> The migration will also create the default **Admin** account:
> - Email: `admin@ridesharing.com`  
> - Password: `Admin@123456`

### Step 4: Run the API

```bash
cd src/RideSharing.API
dotnet run
```

Open Swagger UI: **http://localhost:5000** (or https://localhost:7000)

---

## 📡 API Endpoints

### 🔐 Auth (`/api/auth`)
| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| POST | `/register` | ❌ | Register passenger or driver |
| POST | `/login` | ❌ | Login, get JWT + refresh token |
| POST | `/refresh-token` | ❌ | Get new access token |
| POST | `/logout` | ✅ | Invalidate refresh token |
| POST | `/forgot-password` | ❌ | Send reset email |
| POST | `/reset-password` | ❌ | Reset with token |
| POST | `/verify-email` | ❌ | Verify email address |
| POST | `/resend-verification` | ✅ | Resend verification email |
| POST | `/change-password` | ✅ | Change password |

### 👤 Users (`/api/users`)
| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| GET | `/me` | ✅ | Get my profile |
| PUT | `/me` | ✅ | Update profile |
| POST | `/me/photo` | ✅ | Upload profile photo |
| GET | `/me/wallet` | ✅ | Get wallet + transactions |
| POST | `/me/wallet/topup` | ✅ | Top up wallet balance |

### 🚗 Drivers (`/api/drivers`)
| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| POST | `/register` | ✅ | Register as driver |
| GET | `/me` | ✅ Driver | Get driver profile |
| PUT | `/me/location` | ✅ Driver | Update GPS location |
| PUT | `/me/status` | ✅ Driver | Go online/offline |
| GET | `/nearby` | ✅ | Find nearby drivers |
| GET | `/me/earnings` | ✅ Driver | Earnings summary |
| POST | `/me/documents/{type}` | ✅ Driver | Upload license/ID |

### 🚙 Vehicles (`/api/vehicles`)
| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| GET | `/` | ✅ Driver | List my vehicles |
| POST | `/` | ✅ Driver | Add vehicle |
| PUT | `/{vehicleId}` | ✅ Driver | Update vehicle |
| DELETE | `/{vehicleId}` | ✅ Driver | Remove vehicle |
| POST | `/{vehicleId}/documents/{type}` | ✅ Driver | Upload vehicle doc |

### 🛣️ Rides (`/api/rides`)
| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| POST | `/estimate` | ✅ | Estimate fare |
| POST | `/` | ✅ Passenger | Request a ride |
| GET | `/{rideId}` | ✅ | Get ride details |
| GET | `/active` | ✅ | Get active ride |
| GET | `/history` | ✅ | Ride history (paginated) |
| POST | `/{rideId}/accept` | ✅ Driver | Accept ride |
| POST | `/{rideId}/reject` | ✅ Driver | Reject ride |
| POST | `/{rideId}/arrived` | ✅ Driver | Mark driver arrived |
| POST | `/{rideId}/start` | ✅ Driver | Start ride |
| POST | `/{rideId}/complete` | ✅ Driver | Complete ride |
| POST | `/{rideId}/cancel` | ✅ | Cancel ride |
| POST | `/review` | ✅ | Submit review |

### 🛡️ Admin (`/api/admin`)
| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| GET | `/dashboard` | ✅ Admin | Stats + charts |
| GET | `/users` | ✅ Admin | All users (paged + filtered) |
| PUT | `/users/{id}/status` | ✅ Admin | Ban/activate user |
| GET | `/drivers/pending` | ✅ Admin | Pending approvals |
| PUT | `/drivers/{id}/approve` | ✅ Admin | Approve/reject driver |
| PUT | `/vehicles/{id}/approve` | ✅ Admin | Approve/reject vehicle |
| GET | `/rides` | ✅ Admin | All rides (paged + filtered) |
| GET | `/pricing` | ✅ Admin | Get pricing rules |
| PUT | `/pricing` | ✅ Admin | Update pricing |

---

## 🔄 Ride Lifecycle

```
REQUESTED → ACCEPTED → DRIVER_ARRIVED → IN_PROGRESS → COMPLETED
                                                     ↘ CANCELLED (at any stage)
```

---

## 💳 Payment Flow

- **Cash**: Marked as Completed after ride ends
- **Wallet**: Deducted automatically on ride completion
- **Card**: Pending (integrate Stripe/PayPal for full card support)
- Driver receives **80%**, platform keeps **20%**

---

## 📧 Email Templates (SMTP)

All emails use a branded HTML template with:
- Email Verification (24h link)
- Password Reset (2h link)
- Welcome Email
- Ride Confirmation
- Ride Completed + Fare
- Driver Approved / Rejected

---

## 🗃️ Database Entities

| Entity | Description |
|--------|-------------|
| `Users` | Passengers, Drivers, Admins |
| `Drivers` | Driver profiles linked to Users |
| `Vehicles` | Driver vehicles |
| `Rides` | All ride requests and history |
| `Payments` | Payment records per ride |
| `Reviews` | Driver/Passenger ratings |
| `VerificationTokens` | Email/password reset tokens |
| `WalletTransactions` | Wallet debit/credit history |
| `PricingRules` | Per vehicle-type fare config |
| `AdminSettings` | Key-value config store |

---

## 🏥 Health Check

```
GET /health
```

---

## 🔒 Security Features

- JWT access tokens (1h expiry) + refresh tokens (30 days)
- BCrypt password hashing (cost factor 11)
- Soft delete everywhere (no data loss)
- Global exception middleware (no stack traces in production)
- Role-based authorization: `Passenger`, `Driver`, `Admin`
- Rate limiting: 10 req/min on auth, 100 req/min on API
- Email verification flow
- Token invalidation on logout/password change

---

## 📌 Default Admin Account

> **Email:** admin@ridesharing.com  
> **Password:** Admin@123456  
> ⚠️ Change this immediately after first login!

---

## 🧩 Future Enhancements

- [ ] SignalR real-time ride tracking
- [ ] Stripe payment integration
- [ ] Push notifications (Firebase FCM)
- [ ] Redis caching for nearby drivers
- [ ] Google Maps Distance Matrix API
- [ ] Driver surge pricing automation
- [ ] Scheduled ride booking
- [ ] Multi-language support

---

## 📋 Tech Stack

| Layer | Technology |
|-------|-----------|
| Framework | ASP.NET Core 8 |
| ORM | Entity Framework Core 8 |
| Database | SQL Server |
| Authentication | JWT Bearer |
| Email | SMTP (System.Net.Mail) |
| Password | BCrypt.Net |
| API Docs | Swagger/OpenAPI |
| Architecture | Onion (Clean) Architecture |
