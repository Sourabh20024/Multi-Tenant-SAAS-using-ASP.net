using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using PGMS.Application.Common.Interfaces;
using PGMS.Infrastructure.Authentication;
using PGMS.Infrastructure.Configuration;
using PGMS.Infrastructure.Identity;
using PGMS.Infrastructure.Persistence;
using PGMS.Infrastructure.Repositories;
using PGMS.Infrastructure.Services;
using Serilog;
using System.Text;

namespace PGMS.Infrastructure;

/// <summary>
/// Central registration of all Infrastructure layer services.
/// Called from Program.cs via builder.Services.AddInfrastructure(configuration).
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // ── Database ────────────────────────────────────────────────────────
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is not configured. " +
                "Add it to appsettings.json or environment variables.");

        // Automatically convert postgresql:// URI scheme to Npgsql connection string format if needed
        if (connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase) ||
            connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                var uri = new Uri(connectionString);
                var host = uri.Host;
                var port = uri.Port > 0 ? uri.Port : 5432;
                var database = uri.AbsolutePath.TrimStart('/');
                
                var userInfo = uri.UserInfo.Split(':');
                var username = Uri.UnescapeDataString(userInfo[0]);
                var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : "";

                connectionString = $"Host={host};Port={port};Database={database};Username={username};Password={password};SSL Mode=Require;Trust Server Certificate=true;Maximum Pool Size=80;Timeout=15;";
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to parse PostgreSQL connection string URI: {URI}. Using raw connection string.", connectionString);
            }
        }

        services.AddDbContext<PGMSDbContext>(options =>
        {
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(PGMSDbContext).Assembly.FullName);
                npgsql.EnableRetryOnFailure(maxRetryCount: 3);
            });

            // Only enable sensitive data logging in Development — never in Production
            if (configuration.GetValue<bool>("Infrastructure:EnableSensitiveDataLogging"))
                options.EnableSensitiveDataLogging();
        });

        services.AddScoped<IApplicationDbContext>(sp =>
            sp.GetRequiredService<PGMSDbContext>());

        // ── HTTP Context (for user/tenant resolution) ──────────────────────
        services.AddHttpContextAccessor();

        // ── Application Services ────────────────────────────────────────────
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<ICurrentTenantService, CurrentTenantService>();
        services.AddSingleton<IDateTimeProvider, DateTimeProvider>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<ISmsService, SmsService>();
        services.AddScoped<IFileStorageService, FileStorageService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<Repositories.UnitOfWork>();
        services.AddScoped<PGMS.Application.Common.Interfaces.IUnitOfWork>(sp =>
            sp.GetRequiredService<Repositories.UnitOfWork>());

        // ── Identity Services ────────────────────────────────────────────────
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<ITokenService, TokenService>();

        // ── Tenant Services ──────────────────────────────────────────────────────
        services.AddScoped<ITenantRepository, TenantRepository>();
        services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();

        // ── Property Module Services ─────────────────────────────────────────────
        services.AddScoped<IPropertyRepository, PropertyRepository>();
        services.AddScoped<IFloorRepository, FloorRepository>();
        services.AddScoped<IRoomRepository, RoomRepository>();
        services.AddScoped<IBedRepository, BedRepository>();

        // ── Resident Module Services ─────────────────────────────────────────────
        services.AddScoped<IResidentRepository, ResidentRepository>();

        // ── Booking Module Services ─────────────────────────────────────────────
        services.AddScoped<IBookingRepository, BookingRepository>();

        // ── Billing & Payment Module Services ────────────────────────────────────
        services.AddScoped<IInvoiceRepository, InvoiceRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();

        // ── Complaint Module Services ───────────────────────────────────────────
        services.AddScoped<IComplaintRepository, ComplaintRepository>();

        // ── Visitor Module Services ─────────────────────────────────────────────
        services.AddScoped<IVisitorRepository, VisitorRepository>();

        // ── Staff Module Services ───────────────────────────────────────────────
        services.AddScoped<IStaffRepository, StaffRepository>();

        // ── Configuration Binding ────────────────────────────────────────────
        services.Configure<EmailSettings>(configuration.GetSection(EmailSettings.Section));

        // ── Distributed Cache (Redis) ─────────────────────────────────────
        var redisConnectionString = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrWhiteSpace(redisConnectionString))
        {
            services.AddStackExchangeRedisCache(options =>
                options.Configuration = redisConnectionString);
        }
        else
        {
            // Fallback to in-memory cache for local development without Redis
            services.AddDistributedMemoryCache();
        }

        services.AddScoped<ICacheService, CacheService>();

        // ── JWT Authentication ───────────────────────────────────────────────
        var jwtSection = configuration.GetSection("Jwt");
        var secretKey = jwtSection["SecretKey"]
            ?? throw new InvalidOperationException("JWT SecretKey is not configured.");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtSection["Issuer"],
                    ValidAudience = jwtSection["Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
                    ClockSkew = TimeSpan.Zero  // No tolerance — tokens expire exactly on time
                };
            });

        // ── Authorization ────────────────────────────────────────────────────
        services.AddAuthorizationBuilder()
            .AddPolicy(Application.Common.Security.Policies.RequireSuperAdmin, p =>
                p.RequireRole(Application.Common.Security.Roles.SuperAdmin))
            .AddPolicy(Application.Common.Security.Policies.RequirePgOwner, p =>
                p.RequireRole(Application.Common.Security.Roles.PgOwner))
            .AddPolicy(Application.Common.Security.Policies.RequireManagement, p =>
                p.RequireRole(Application.Common.Security.Roles.ManagementRoles))
            .AddPolicy(Application.Common.Security.Policies.RequireFinanceAccess, p =>
                p.RequireRole(Application.Common.Security.Roles.FinanceRoles))
            .AddPolicy(Application.Common.Security.Policies.RequireStaffOrAbove, p =>
                p.RequireRole(
                    Application.Common.Security.Roles.SuperAdmin,
                    Application.Common.Security.Roles.PgOwner,
                    Application.Common.Security.Roles.PropertyManager,
                    Application.Common.Security.Roles.Warden,
                    Application.Common.Security.Roles.Staff))
            .AddPolicy(Application.Common.Security.Policies.RequireTenantUser, p =>
                p.RequireRole(Application.Common.Security.Roles.Tenant));

        // ── Health Checks ────────────────────────────────────────────────────
        var hcBuilder = services.AddHealthChecks();

        if (!string.IsNullOrWhiteSpace(connectionString))
            hcBuilder.AddNpgSql(connectionString, name: "postgres", tags: ["db"]);

        return services;
    }
}
