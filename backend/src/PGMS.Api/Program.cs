using Microsoft.EntityFrameworkCore;
using PGMS.Api.Middleware;
using PGMS.Application;
using PGMS.Infrastructure;
using Serilog;

// ── Serilog early initialization ─────────────────────────────────────────
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

Log.Information("Starting PG Management SaaS API...");

try
{
    var builder = WebApplication.CreateBuilder(args);

    // ── Serilog ————————————————————————————————————————————
    builder.Host.UseSerilog((context, services, config) =>
        config.ReadFrom.Configuration(context.Configuration)
              .ReadFrom.Services(services)
              .Enrich.FromLogContext()
              .WriteTo.Console());

    // ── Application Layer ────────────────────────────────────────────────
    builder.Services.AddApplication();

    // ── Infrastructure Layer ─────────────────────────────────────────────
    builder.Services.AddInfrastructure(builder.Configuration);

    // ── Controllers ──────────────────────────────────────────────────────
    builder.Services.AddControllers()
        .AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        });

    // ── Swagger / OpenAPI ────────────────────────────────────────────────
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new()
        {
            Title = "PG Management SaaS API",
            Version = "v1",
            Description = "Multi-Tenant SaaS Platform for PG, Hostel, Co-Living, and Rental Property Management"
        });

        // Add JWT Bearer security definition to Swagger UI
        options.AddSecurityDefinition("Bearer", new()
        {
            Name = "Authorization",
            Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = Microsoft.OpenApi.Models.ParameterLocation.Header,
            Description = "Enter your JWT token (without 'Bearer ' prefix)"
        });

        options.AddSecurityRequirement(new()
        {
            {
                new() { Reference = new() { Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "Bearer" } },
                []
            }
        });
    });

    // ── CORS ─────────────────────────────────────────────────────────────
    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                         ?? ["http://localhost:5173"];

    builder.Services.AddCors(options =>
    {
        options.AddPolicy("DefaultCors", policy =>
            policy.WithOrigins(allowedOrigins)
                  .SetIsOriginAllowed(origin => true)
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials());
    });

    // ── Build ─────────────────────────────────────────────────────────────
    var app = builder.Build();

    // ── Middleware Pipeline ───────────────────────────────────────────────
    // Order matters — exceptions must be caught before any other middleware

    app.UseMiddleware<ExceptionMiddleware>();

    app.UseSerilogRequestLogging(options =>
    {
        options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
    });

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "PGMS API v1");
            options.RoutePrefix = "swagger";
        });
    }

    app.UseHttpsRedirection();
    app.UseCors("DefaultCors");

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    // ── Health Check endpoint ─────────────────────────────────────────────
    app.MapHealthChecks("/health", new()
    {
        ResponseWriter = async (context, report) =>
        {
            context.Response.ContentType = "application/json";
            var result = System.Text.Json.JsonSerializer.Serialize(new
            {
                status = report.Status.ToString(),
                timestamp = DateTimeOffset.UtcNow,
                checks = report.Entries.Select(e => new
                {
                    name = e.Key,
                    status = e.Value.Status.ToString(),
                    description = e.Value.Description
                })
            });
            await context.Response.WriteAsync(result);
        }
    });

    // ── Root endpoint —————————————————————————────————————————————————————
    app.MapGet("/", () => new
    {
        name = "PG Management SaaS API",
        version = "v1",
        status = "running",
        swagger = "/swagger"
    }).ExcludeFromDescription();

    app.MapGet("/api/debug-users", async (PGMS.Infrastructure.Persistence.PGMSDbContext db) =>
    {
        var users = await db.Users.IgnoreQueryFilters()
            .Select(u => new { u.Email, u.NormalizedEmail, u.Role, u.Status, u.IsDeleted })
            .ToListAsync();
        return users;
    }).ExcludeFromDescription();

    // ── Database Migrations & Seeding ─────────────────────────────────────
    using (var scope = app.Services.CreateScope())
    {
        var services = scope.ServiceProvider;
        try
        {
            var context = services.GetRequiredService<PGMS.Infrastructure.Persistence.PGMSDbContext>();
            await context.Database.MigrateAsync();
            await PGMS.Infrastructure.Persistence.Seed.DbInitializer.SeedSuperAdminAsync(context);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "An error occurred during database migration or seeding.");
        }
    }

    Log.Information("PG Management SaaS API started successfully.");
    await app.RunAsync();
}
catch (Exception ex) when (ex.GetType().Name is not "HostAbortedException")
{
    Log.Fatal(ex, "Application terminated unexpectedly.");
    return 1;
}
finally
{
    await Log.CloseAndFlushAsync();
}

return 0;