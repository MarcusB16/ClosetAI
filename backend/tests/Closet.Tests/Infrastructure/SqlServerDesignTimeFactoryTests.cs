using ClosetAPI.Infrastructure.Persistence;

namespace Closet.Tests.Infrastructure;

public class SqlServerDesignTimeFactoryTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("", "  ")]
    public void A_missing_connection_string_explains_how_to_set_it(string? fromEnvironment, string? fromUserSecrets)
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => SqlServerDesignTimeFactory.ResolveConnectionString(fromEnvironment, fromUserSecrets));

        Assert.Contains("dotnet user-secrets set \"ConnectionStrings:Closet\"", exception.Message);
        Assert.Contains("ConnectionStrings__Closet", exception.Message);
    }

    [Theory]
    [InlineData("Server=env", "Server=secrets", "Server=env")]
    [InlineData("", "Server=secrets", "Server=secrets")]
    public void The_environment_variable_wins_over_user_secrets(string? fromEnvironment, string? fromUserSecrets, string expected)
    {
        Assert.Equal(expected, SqlServerDesignTimeFactory.ResolveConnectionString(fromEnvironment, fromUserSecrets));
    }
}
