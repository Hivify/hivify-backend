
using Association.Application;
using Association.Infrastructure;
using Association.Infrastructure.Messaging;
using BuildingBlocks.Infrastructure;
using BuildingBlocks.Infrastructure.Messaging.Wolverine;
using Complaints.Application;
using Complaints.Infrastructure;
using Department.Application;
using Department.Infrastructure;
using DocumentsMgmt.Application;
using Feeds.Application;
using Feeds.Infrastructure;
using Finbuckle.MultiTenant.AspNetCore.Extensions;
using Hivify.Api.Context;
using Hivify.Api.Exceptions;
using Hivify.Api.Integrations;
using Hivify.Api.MultiTenancy;
using Hivify.Api.Security;
using Hivify.Api.Security.TenantAuth;
using Houses.Application;
using Houses.Infrastructure;
using Identity.Application;
using Identity.Infrastructure;
using Identity.Infrastructure.DotNETIdentity;
using Identity.Infrastructure.Messaging;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OnBoarding.Application;
using OnBoarding.Infrastructure;
using Tiering.Application;
using Tiering.Infrastructure;
using Tiering.Infrastructure.Persistence.Seeders;

// ============================================================
// 1. Environment Configuration
// ============================================================

// Determine which environment Hivify is running in.
var environmentName =
    Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
    ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
    ?? Environments.Production;

// Load the development environment file locally.
// Staging configuration is injected by Docker Compose.
if (environmentName.Equals(
        Environments.Development,
        StringComparison.OrdinalIgnoreCase))
{
    var envFilePath = Path.Combine(
        Directory.GetCurrentDirectory(),
        "..", "..", ".env.development");

    if (!File.Exists(envFilePath))
    {
        throw new FileNotFoundException(
            $"Development environment file not found: {envFilePath}");
    }
    Console.WriteLine($"Current directory: {Directory.GetCurrentDirectory()}");
    Console.WriteLine($"Environment file: {envFilePath}");
    Console.WriteLine($"File exists: {File.Exists(envFilePath)}");

    DotNetEnv.Env.Load(envFilePath);
}

// Create the ASP.NET Core application builder.
// Configuration now includes the loaded environment variables.
var builder = WebApplication.CreateBuilder(args);

// ============================================================
// 2. API Configuration
// ============================================================

builder.Services.AddControllers();

builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions["traceId"] =
            context.HttpContext.TraceIdentifier;
    };
});

builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen();

// ============================================================
// 3. Database Configuration
// ============================================================

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found.");

// ============================================================
// 4. Authentication & Authorization
// ============================================================

builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = IdentityConstants.ApplicationScheme;
    options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
})
.AddIdentityCookies();

builder.Services
    .AddOptions<CookieAuthenticationOptions>(
        IdentityConstants.ApplicationScheme)
    .Configure(options =>
    {
        options.Cookie.Path = "/";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    });

builder.Services.AddScoped<
    IAuthorizationHandler,
    TenantRoleAuthorizationHandler>();

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("AssociationAdmin", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.AddRequirements(
            new TenantRoleRequirement("AssociationAdmin"));
    });

// ============================================================
// 5. Building Blocks & Application Services
// ============================================================

builder.Services.AddBuildingBlocks(
    builder.Configuration,
    builder.Environment.IsDevelopment());

// Multi-tenancy
builder.Services.AddHivifyMultiTenancy();

// Cross-module integrations
builder.Services.AddServicesIntegrations();

// Security and user context
builder.Services.AddSecurityExtensions();
builder.Services.AddContextExtensions();

// Identity
builder.Services.AddUserMgmtServices();
builder.Services.AddUserIdentityInfrastructure(connectionString);

// Documents
builder.Services.AddDocumentServices();

// Complaints
builder.Services.AddComplaintsApplication();
builder.Services.AddComplaintsInfrastructure(connectionString);

// Houses
builder.Services.AddHouseServices();
builder.Services.AddHousesInfrastructure(connectionString);

// Feeds
builder.Services.AddFeedServices();
builder.Services.AddFeedInfrastructure(connectionString);

// Department
builder.Services.AddDepartmentServices();
builder.Services.AddDepartmentInfrastructure(connectionString);

// Association
builder.Services.AddAssociationServices();
builder.Services.AddAssociationInfrastructure(connectionString);

// Onboarding
builder.Services.AddOnBoardingServices();
builder.Services.AddOnboardingInfrastructure(connectionString);

// Tiering
builder.Services.AddTierInfrastructure(connectionString);
builder.Services.AddTieringServices();

// ============================================================
// 6. Wolverine Messaging
// ============================================================

builder.Host.AddWolverineMessaging(opts =>
{
    opts.AddAssociationPersistence(connectionString);
    opts.AddIdentityPersistence(connectionString);
});

// ============================================================
// 7. AI Services
// ============================================================

builder.Services.AddHivifyAIServices(builder.Configuration);

// ============================================================
// 8. CORS
// ============================================================

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.SetIsOriginAllowed(origin =>
                Uri.TryCreate(origin, UriKind.Absolute, out var uri)
                && uri.Host.EndsWith(
                    ".localhost",
                    StringComparison.OrdinalIgnoreCase))
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});

// ============================================================
// 9. Build Application
// ============================================================

var app = builder.Build();

// ============================================================
// 10. Database Seeding
// ============================================================

using (var scope = app.Services.CreateScope())
{
    await IdentitySeeder.SeedAsync(scope.ServiceProvider);
    await TierSeeder.SeedAsync(scope.ServiceProvider);
}

// ============================================================
// 11. HTTP Pipeline
// ============================================================

app.UseCors("AllowFrontend");

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMultiTenant();

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
