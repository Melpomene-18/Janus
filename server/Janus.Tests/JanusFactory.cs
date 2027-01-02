using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

public class JanusFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var config = new ConfigurationBuilder()
            .AddUserSecrets<Program>(optional: true)
            .Build();

        var testConnection = config.GetConnectionString("Test");
        if (!string.IsNullOrEmpty(testConnection))
        {
            builder.UseSetting("ConnectionStrings:Default", testConnection);
        }

        builder.UseSetting("RateLimiting:CreateEvent:PermitLimit", "1000000");
        builder.UseSetting("RateLimiting:General:PermitLimit", "1000000");
    }
}