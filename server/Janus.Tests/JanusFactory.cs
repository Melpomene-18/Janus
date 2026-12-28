using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

public class JanusFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {

        builder.ConfigureAppConfiguration((context, config) =>
        {
            // Reads the UserSecretsId from Janus.Api.csproj.
            config.AddUserSecrets<Program>(optional: true);

            var builtConfig = config.Build();
            var testConnection = builtConfig.GetConnectionString("Test");

            if (!string.IsNullOrEmpty(testConnection))
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Default"] = testConnection
                });
            }
        });
    }
}