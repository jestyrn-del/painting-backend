using System.Security.Claims;
using Engineering_backend.Services.Auth;
using Engineering_backend.Services.Email;
using Engineering_backend.Services.Storage;
using Engineering_backend.Services.Requests;
using Engineering_backend.Configuration;
using Engineering_backend.Data;
using Engineering_backend.Models.Entities;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);


const long maxRequestSize = 100 * 1024 * 1024; // 100 MB

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = maxRequestSize;
});

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = maxRequestSize;
});


// DATABASE
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Database connection string is not configured."
    );

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(
        connectionString,
        npgsqlOptions => npgsqlOptions.EnableRetryOnFailure()
    )
);


// DATA PROTECTION
builder.Services.AddDataProtection();


// IDENTITY
builder.Services
    .AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;

        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = false;

        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan =
            TimeSpan.FromMinutes(15);
        options.Lockout.AllowedForNewUsers = true;
    })
    .AddRoles<ApplicationRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();


// JWT OPTIONS
var jwtOptions = builder.Configuration
    .GetSection(JwtOptions.SectionName)
    .Get<JwtOptions>()
    ?? throw new InvalidOperationException(
        "JWT configuration is missing."
    );

if (string.IsNullOrWhiteSpace(jwtOptions.Issuer) ||
    string.IsNullOrWhiteSpace(jwtOptions.Audience) ||
    string.IsNullOrWhiteSpace(jwtOptions.SecretKey))
{
    throw new InvalidOperationException(
        "JWT configuration contains empty required values."
    );
}

var secretKey = Encoding.UTF8.GetBytes(jwtOptions.SecretKey);

if (secretKey.Length < 32)
{
    throw new InvalidOperationException(
        "JWT secret key must contain at least 32 bytes."
    );
}

builder.Services.Configure<JwtOptions>(
    builder.Configuration.GetSection(JwtOptions.SectionName)
);


// TOKEN SERVICES
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<MagicLinkService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<FileStorageService>();
builder.Services.AddScoped<RequestService>();


// EMAIL SERVICES
builder.Services.AddScoped<DevelopmentEmailService>();
builder.Services.AddScoped<RequestMail>();
builder.Services.AddHostedService<NotificationWorker>();


// AUTHENTICATION
builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        // A transfer or deactivation must take effect even for an unexpired JWT.
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                if (!Guid.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
                {
                    context.Fail("Invalid account");
                    return;
                }
                var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
                var user = await CurrentAdmin.Active(db, id).SingleOrDefaultAsync(context.HttpContext.RequestAborted);
                if (user is null)
                {
                    context.Fail("Inactive account");
                    return;
                }
                context.HttpContext.Features.Set(user);
                var identity = (ClaimsIdentity)context.Principal!.Identity!;
                foreach (var role in identity.FindAll(identity.RoleClaimType).ToArray())
                    identity.RemoveClaim(role);
                foreach (var role in user.Roles)
                    identity.AddClaim(new Claim(identity.RoleClaimType, role));
            }
        };
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,

            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,

            ValidateLifetime = true,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(secretKey),

            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });


// AUTHORIZATION
builder.Services.AddAuthorization();


// CONTROLLERS & OPENAPI
builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

if (args is ["reset-demo-password"])
{
    if (app.Configuration["Jwt:Issuer"] != "painting-local" ||
        Environment.GetEnvironmentVariable("INITIAL_ADMIN_EMAIL") != "admin@example.test")
        throw new InvalidOperationException("This command is only for the local MVP.");
    var password = Console.ReadLine();
    if (string.IsNullOrEmpty(password) || password != Console.ReadLine())
    {
        Console.Error.WriteLine("Passwords are empty or do not match.");
        Environment.ExitCode = 1;
        return;
    }

    await using var outer = app.Services.CreateAsyncScope();
    var strategy = outer.ServiceProvider.GetRequiredService<ApplicationDbContext>()
        .Database.CreateExecutionStrategy();
    await strategy.ExecuteAsync(async () =>
    {
        await using var scope = app.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var user = await users.FindByEmailAsync("admin@example.test");
        if (user == null || !await users.IsInRoleAsync(user, "SuperAdmin"))
            throw new InvalidOperationException("Demo administrator not found.");

        await using var transaction = await db.Database.BeginTransactionAsync();
        var token = await users.GeneratePasswordResetTokenAsync(user);
        var result = await users.ResetPasswordAsync(user, token, password);
        if (!result.Succeeded)
        {
            Console.Error.WriteLine(string.Join(Environment.NewLine, result.Errors.Select(e => e.Description)));
            Environment.ExitCode = 1;
            return;
        }
        await db.RefreshTokens.Where(t => t.UserId == user.Id && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTime.UtcNow));
        await transaction.CommitAsync();
        Console.WriteLine("Demo password updated.");
    });
    return;
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

if (app.Configuration.GetValue<bool>("ApplyMigrations"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();
}

await IdentitySeeder.SeedAsync(app.Services);

if (args is ["seed-demo"])
{
    if (app.Configuration["Jwt:Issuer"] != "painting-local")
        throw new InvalidOperationException("Only for the local MVP.");
    await using var scope = app.Services.CreateAsyncScope();
    await DemoRequests.Seed(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    return;
}

app.Run();