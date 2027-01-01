using Janus.Api.Data;
using Janus.Api.Endpoints;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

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

// Converts Translated enums stored in the database, and maintains their value when sent back as a response. 
// (I.e., "Going" => "Going" and not "Going" => 0).
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddValidation();

string connString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Connection string 'Default' not found.");
builder.Services.AddDbContext<AppDb>(options => options.UseNpgsql(connString));

var app = builder.Build();

// For every reboot, if a new change is found in the database schema, it will run a new migration.
// Prevents us from needing to manually run our migration command.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDb>();
    db.Database.Migrate();
}

// TODO: UseForwardHeaders eventually for rate limiting.

app.UseCors("FrontendPolicy");

app.MapGet("/", () => "Hello World!");
app.MapEventEndpoints();
app.MapRsvpEndpoints();
app.MapAdminEndpoints();

app.Run();
public partial class Program { } // Expose the class for integration tests.