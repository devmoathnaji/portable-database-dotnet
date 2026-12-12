using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shop.Core;
using Shop.Data;
using Testcontainers.MsSql;
using Testcontainers.PostgreSql;

namespace Shop.Tests;

/// <summary>
/// Starts a real, empty database in Docker and wires the app to it exactly as the API does,
/// through the same AddShopData method and the same "Database:Provider" setting.
/// </summary>
public abstract class DatabaseFixture : IAsyncLifetime
{
    private ServiceProvider? _services;

    protected abstract string Provider { get; }
    protected abstract Task<string> StartDatabaseAsync();
    protected abstract Task StopDatabaseAsync();

    public IServiceScope NewScope() => _services!.CreateScope();

    public async Task InitializeAsync()
    {
        var connection = await StartDatabaseAsync();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:Provider"] = Provider,
                [$"ConnectionStrings:{Provider}"] = connection,
            })
            .Build();

        _services = new ServiceCollection()
            .AddShopData(config)
            .AddSingleton(TimeProvider.System)
            .AddScoped<OrderService>()
            .BuildServiceProvider();

        await _services.PrepareDatabaseAsync(withSampleProducts: false);
    }

    public async Task DisposeAsync()
    {
        if (_services is not null) await _services.DisposeAsync();
        await StopDatabaseAsync();
    }
}

public class PostgresFixture : DatabaseFixture
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17.10").Build();

    protected override string Provider => "Postgres";

    protected override async Task<string> StartDatabaseAsync()
    {
        await _container.StartAsync();
        return _container.GetConnectionString();
    }

    protected override Task StopDatabaseAsync() => _container.DisposeAsync().AsTask();
}

public class SqlServerFixture : DatabaseFixture
{
    private readonly MsSqlContainer _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2025-CU8-ubuntu-24.04").Build();

    protected override string Provider => "SqlServer";

    protected override async Task<string> StartDatabaseAsync()
    {
        await _container.StartAsync();
        return _container.GetConnectionString();
    }

    protected override Task StopDatabaseAsync() => _container.DisposeAsync().AsTask();
}
