using Janus.Api.Data;
using Janus.Api.Endpoints;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddValidation();

string connString = builder.Configuration.GetConnectionString("Default")!;
builder.Services.AddDbContext<AppDb>(options => options.UseNpgsql(connString));

var app = builder.Build();

app.MapGet("/", () => Tokens.Generate());
app.MapEventEndpoints();

app.Run();
