using Engineering_backend.Data;
using Engineering_backend.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);


// ========================================
// DATABASE
// ========================================
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Database connection string is not configured."
    );

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(
        connectionString,
        npgsqlOptions =>
        {
            npgsqlOptions.EnableRetryOnFailure();
        }
    )
);


// ========================================
// DATA PROTECTION
// ========================================
builder.Services.AddDataProtection();


// ========================================
// IDENTITY
// ========================================
builder.Services
    .AddIdentityCore<ApplicationUser>(options =>
    {
        // Email
        options.User.RequireUniqueEmail = true;

        // Password
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = false;

        // Lockout
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan =
            TimeSpan.FromMinutes(15);
        options.Lockout.AllowedForNewUsers = true;
    })
    .AddRoles<ApplicationRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();


// ========================================
// AUTHORIZATION
// ========================================
builder.Services.AddAuthorization();


// ========================================
// CONTROLLERS & OPENAPI
// ========================================
builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();


// ========================================
// HTTP PIPELINE
// ========================================
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthorization();
app.MapControllers();
app.Run();