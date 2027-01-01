using System.Net;
using Closet.Tests.Support;

namespace Closet.Tests.Api;

public class HealthEndpointTests
{
    [Fact]
    public async Task Health_is_ok_in_production_when_the_database_is_reachable()
    {
        using var factory = new ApiFactory { EnvironmentName = "Production" };

        var response = await factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Health_is_unavailable_when_the_database_cannot_be_reached()
    {
        var missingDatabase = Path.Combine(Path.GetTempPath(), $"closet-missing-{Guid.NewGuid():N}", "closet.db");
        using var factory = new ApiFactory
        {
            EnvironmentName = "Production",
            Settings =
            {
                ["Database:MigrateOnStartup"] = "false",
                ["ConnectionStrings:Closet"] = $"Data Source={missingDatabase}",
            },
        };

        var response = await factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("Unhealthy", await response.Content.ReadAsStringAsync());
    }
}
