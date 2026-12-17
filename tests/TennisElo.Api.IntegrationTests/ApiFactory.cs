using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TennisElo.Api.IntegrationTests;

/// <summary>Runs the API in memory against the temporary database.</summary>
public class ApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Not "Development": the user secrets point to the real development database.
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:TennisElo", connectionString);
    }
}
