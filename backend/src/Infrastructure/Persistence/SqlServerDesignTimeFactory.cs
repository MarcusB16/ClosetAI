using ClosetAPI.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ClosetAPI.Infrastructure.Persistence;

public class SqlServerDesignTimeFactory : IDesignTimeDbContextFactory<SqlServerClosetDbContext>
{
    private const string EnvironmentVariable = "ConnectionStrings__" + PersistenceServiceExtensions.ConnectionStringName;
    private const string SecretKey = "ConnectionStrings:" + PersistenceServiceExtensions.ConnectionStringName;

    public SqlServerClosetDbContext CreateDbContext(string[] args)
    {
        var userSecrets = new ConfigurationBuilder()
            .AddUserSecrets<SqlServerDesignTimeFactory>(optional: true)
            .Build();
        var connectionString = ResolveConnectionString(
            Environment.GetEnvironmentVariable(EnvironmentVariable),
            userSecrets[SecretKey]);

        var options = new DbContextOptionsBuilder<SqlServerClosetDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        return new SqlServerClosetDbContext(options);
    }

    public static string ResolveConnectionString(string? fromEnvironment, string? fromUserSecrets)
    {
        if (!string.IsNullOrWhiteSpace(fromEnvironment)) return fromEnvironment;
        if (!string.IsNullOrWhiteSpace(fromUserSecrets)) return fromUserSecrets;

        throw new InvalidOperationException(
            "No SQL Server connection string is configured for design-time tooling. From the repo root, run " +
            $"`dotnet user-secrets set \"{SecretKey}\" \"<your local connection string>\" --project backend/src` " +
            $"or export the {EnvironmentVariable} environment variable.");
    }
}
