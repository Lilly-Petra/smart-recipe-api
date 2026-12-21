using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SmartRecipe.Api.Data;

namespace SmartRecipe.Api.Tests;

internal sealed class RecipeTestDatabase : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("smartrecipe-tests-");

    public string FilePath => Path.Combine(_directory.FullName, "recipes.db");

    public async Task<WebApplicationFactory<Program>> StartApplicationAsync()
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = FilePath,
            Pooling = false
        }.ToString();

        var factory = new RecipeApplicationFactory(connectionString);
        try
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            if (!db.Database.IsSqlite() || db.Database.GetConnectionString() != connectionString)
            {
                throw new InvalidOperationException("The test host is not configured for its isolated SQLite file.");
            }

            await db.Database.MigrateAsync();
            return factory;
        }
        catch
        {
            await factory.DisposeAsync();
            throw;
        }
    }

    public void Dispose()
    {
        // The caller closes all hosts first. Deleting this owned directory also removes any SQLite sidecars.
        Directory.Delete(_directory.FullName, recursive: true);
        if (Directory.Exists(_directory.FullName))
        {
            throw new IOException($"Test database directory still exists: {_directory.FullName}");
        }
    }

    private sealed class RecipeApplicationFactory(string connectionString) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = connectionString,
                    ["Logging:LogLevel:Default"] = "Warning"
                }));
        }
    }
}
