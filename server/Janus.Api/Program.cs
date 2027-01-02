using Janus.Api.Data;
using Janus.Api.Endpoints;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Accepts an AllowedOrigin value from C#'s configuration file, defaulting to a localhost address if not provided.
// Required since when hosted, our default connection string isn't going to be a localhost.
var allowedOrigin = builder.Configuration["AllowedOrigin"] ?? "http://localhost:5173";
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigin)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// We configure forwarded headers so that .NET reads the real client IP from Render's proxy.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// Introducing a rate limiter so that specific IP addresses can't infinitely spam out the backend.
var permitLimitCreateEvent = builder.Configuration.GetValue("RateLimiting:CreateEvent:PermitLimit", 10);
var windowMinutesCreateEvent = builder.Configuration.GetValue("RateLimiting:CreateEvent:WindowMinutes", 60);
var permitLimitGeneral = builder.Configuration.GetValue("RateLimiting:General:PermitLimit", 120);
var windowMinutesGeneral = builder.Configuration.GetValue("RateLimiting:General:WindowMinutes", 1);

// This function works in three parts, but essentially:
// Since Render backs cloudflare, when it forwards a request we need to parse that header for the user's actual IP address.
// Otherwise, we're running this locally, so we don't have this header attached (since Cloudflare isn't here).
// Lastly, and just like before "unknown" serves as net safety, preventing a crash.
static string GetClientIp(HttpContext httpContext) =>
    httpContext.Request.Headers["CF-Connecting-IP"].FirstOrDefault()
    ?? httpContext.Connection.RemoteIpAddress?.ToString()
    ?? "unknown";

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.OnRejected = async (context, cancellationToken) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter =
                ((int)retryAfter.TotalSeconds).ToString();
        }

        await Results.Problem(
            detail: "Too many requests. Please try again later.",
            statusCode: StatusCodes.Status429TooManyRequests
        ).ExecuteAsync(context.HttpContext);
    };

    options.AddPolicy("create-event", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            GetClientIp(httpContext),
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimitCreateEvent,
                Window = TimeSpan.FromMinutes(windowMinutesCreateEvent),
                QueueLimit = 0
            }));

    options.AddPolicy("general", httpContext =>
    RateLimitPartition.GetFixedWindowLimiter(
            GetClientIp(httpContext),
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimitGeneral,
            Window = TimeSpan.FromMinutes(windowMinutesGeneral),
            QueueLimit = 0
        }));
});

// Converts Translated enums stored in the database, and maintains their value when sent back as a response. 
// (I.e., "Going" => "Going" and not "Going" => 0).
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

// Enables data annotations to be used on our DTOs so that we can simplify validation.
builder.Services.AddValidation();

// Mounts the database as a scoped service so that we can build queries.
builder.Services.AddDbContext<AppDb>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
    
var app = builder.Build();

// For every reboot, if a new change is found in the database schema, it will run a new migration.
// Prevents us from needing to manually run our migration command.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDb>();
    db.Database.Migrate();
}

app.UseForwardedHeaders();
app.UseCors("FrontendPolicy");
app.UseRateLimiter();

app.MapGet("/", () => "Hello World!");
app.MapEventEndpoints();
app.MapRsvpEndpoints();
app.MapAdminEndpoints();

app.Run();
public partial class Program { } // Expose the class for integration tests.