using Janus.Api.Data;
using Janus.Api.Endpoints;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Converts Translated enums stored in the database, and maintains their value when sent back as a response. (I.e., "Going" => "Going" and not "Going" => 0).
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddValidation();

string connString = builder.Configuration.GetConnectionString("Default")!;
builder.Services.AddDbContext<AppDb>(options => options.UseNpgsql(connString));

var app = builder.Build();

app.MapGet("/", () => "Hello World!");
app.MapEventEndpoints();
app.MapRsvpEndpoints();
app.MapAdminEndpoints();

app.Run();
public partial class Program { } // Doing this for the tests.