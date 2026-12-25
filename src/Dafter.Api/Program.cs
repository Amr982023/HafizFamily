using System.Text;
using System.Threading.RateLimiting;
using Dafter.Application.Abstractions;
using Dafter.Application.Auth;
using Dafter.Application.Common;
using Dafter.Domain.Members;
using Dafter.Infrastructure;
using Dafter.Infrastructure.Persistence;
using Dafter.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddControllers().AddJsonOptions(options =>
{
    foreach (var converter in Dafter.Api.Json.ApiJson.Options.Converters)
        options.JsonSerializerOptions.Converters.Add(converter);
});
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? ["http://localhost:5173"])
        .AllowAnyHeader()
        .AllowAnyMethod()));

var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
var google = builder.Configuration.GetSection(GoogleOptions.Section).Get<GoogleOptions>() ?? new GoogleOptions();
builder.Services.Configure<GoogleOptions>(builder.Configuration.GetSection(GoogleOptions.Section));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
                string.IsNullOrWhiteSpace(jwt.SigningKey) ? new string('x', 64) : jwt.SigningKey)),
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    })
    .AddJwtBearer(GoogleOptions.Scheme, options =>
    {
        // Google's own ID tokens, checked against Google's published keys: signature,
        // issuer, audience (this site's client id) and expiry. Nothing else signs these,
        // and the token is only ever read on the Google sign-in endpoint.
        options.Authority = "https://accounts.google.com";
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuers = ["https://accounts.google.com", "accounts.google.com"],
            ValidateAudience = true,
            ValidAudience = google.ClientId,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });
builder.Services.AddAuthorization(o => o.AddPolicy("Admin", p => p.RequireRole(nameof(MemberRole.Admin))));

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("auth", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("write", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? ctx.Connection.RemoteIpAddress?.ToString() ?? "anon",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("otp", ctx => RateLimitPartition.GetFixedWindowLimiter(
        $"{ctx.Connection.RemoteIpAddress}|{ctx.Request.Headers["X-Email"]}",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 }));
});

builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownNetworks.Clear();
    o.KnownProxies.Clear();
});

var app = builder.Build();

await Task.CompletedTask;

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");

// Both databases are brought up before anything writes to them, then the single admin is
// created once, from configuration, and never through the site.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();

    // The image store writes into its own database. Leaving it behind loses every upload,
    // and a photo that never lands looks exactly like a save that did not stick.
    var images = scope.ServiceProvider.GetRequiredService<ImagesDbContext>();
    await images.Database.MigrateAsync();

    await AdminSeeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher>(),
        app.Configuration, scope.ServiceProvider.GetRequiredService<IClock>());
}

app.Run();

public static class DatabaseStartup
{
    /// <summary>Stops the app with the exact migration names instead of failing later.</summary>
    public static async Task EnsureNoPendingMigrationsAsync(Microsoft.EntityFrameworkCore.DbContext context, string name)
    {
        var pending = (await context.Database.GetPendingMigrationsAsync()).ToList();
        if (pending.Count == 0) return;

        throw new InvalidOperationException(
            $"The {name} database is behind its migrations ({string.Join(", ", pending)}). " +
            "Apply them (dotnet ef database update) or let Database:MigrateOnStartup do it.");
    }
}

public static class AdminSeeder
{
    public static async Task SeedAsync(AppDbContext db, IPasswordHasher hasher,
        IConfiguration configuration, IClock clock)
    {
        var email = configuration["Admin:Email"];
        var password = configuration["Admin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;
        if (await db.Members.AnyAsync(m => m.Role == MemberRole.Admin)) return;

        db.Members.Add(Member.CreateAdmin("Admin", email, hasher.Hash(password), clock.UtcNow));
        await db.SaveChangesAsync();
    }
}

public partial class Program;
