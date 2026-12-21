using Janus.Api.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

string connString = builder.Configuration.GetConnectionString("Default")!;
builder.Services.AddDbContext<AppDb>(options => options.UseNpgsql(connString));

var app = builder.Build();

app.MapGet("/", () => "Hello World!");

app.Run();
