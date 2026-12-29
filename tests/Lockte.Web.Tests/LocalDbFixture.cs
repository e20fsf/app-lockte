using Lockte.Calib;
using Lockte.Cash;
using Lockte.Hr;
using Lockte.Migration;
using Lockte.Org;
using Lockte.Prod;
using Lockte.Purch;
using Lockte.Sales;
using Lockte.SharedKernel.Persistence;
using Lockte.Web.Accounts;
using Lockte.Web.Announcements;
using Lockte.Web.Monitoring;
using Lockte.Web.Reports;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lockte.Web.Tests;

/// <summary>
/// A fresh PostgreSQL database for the test run, built by the real migrations and dropped afterwards.
/// The server is env <c>LOCKTE_TEST_PG</c> (a connection string without Database); by default the development server
/// through an SSH tunnel on localhost:15432.
/// </summary>
public class LocalDbFixture : IAsyncLifetime
{
    private const string DefaultServer = "Host=localhost;Port=15432;Username=lockte";

    private ServiceProvider services = null!;

    public IServiceProvider Services => services;

    public async Task InitializeAsync()
    {
        var server = Environment.GetEnvironmentVariable("LOCKTE_TEST_PG") ?? DefaultServer;
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [$"ConnectionStrings:{AccountsRegistration.ConnectionStringName}"] = $"{server};Database=lockte_tests_{Guid.NewGuid():N}",
        }).Build();

        var collection = new ServiceCollection();
        collection.AddLogging();
        collection.AddScoped<TestCurrentUser>();
        collection.AddScoped<ICurrentUser>(sp => sp.GetRequiredService<TestCurrentUser>());
        collection.AddLockteAccounts(config);
        collection.AddScoped<TestWriteAccess>();
        collection.AddScoped<IWriteAccess>(sp => sp.GetRequiredService<TestWriteAccess>());
        collection.AddOrgModule(AccountsRegistration.ConnectionString(config));
        collection.AddHrModule(AccountsRegistration.ConnectionString(config));
        collection.AddScoped<TestPayAccess>(); // #277: the scope says whether its user may see ข้อมูลค่าจ้าง (default yes)
        collection.Replace(ServiceDescriptor.Scoped<IPayAccess>(sp => sp.GetRequiredService<TestPayAccess>()));
        collection.AddSalesModule(AccountsRegistration.ConnectionString(config));
        collection.AddProdModule(AccountsRegistration.ConnectionString(config));
        collection.AddPurchModule(AccountsRegistration.ConnectionString(config));
        collection.AddCalibModule(AccountsRegistration.ConnectionString(config));
        collection.AddCashModule(AccountsRegistration.ConnectionString(config));
        collection.AddReportData(AccountsRegistration.ConnectionString(config));
        collection.AddMonitorData(AccountsRegistration.ConnectionString(config));
        collection.AddAnnouncements(AccountsRegistration.ConnectionString(config));
        collection.AddMasterDataMigration();
        collection.AddModuleDbContext<WidgetDbContext>(AccountsRegistration.ConnectionString(config), WidgetDbContext.Schema);
        services = collection.BuildServiceProvider(validateScopes: true);

        await LockteDatabase.MigrateAsync(services);
        await using var scope = Scope(SystemUser.Name);
        await scope.Get<WidgetDbContext>().CreateTableAsync();
    }

    public async Task DisposeAsync()
    {
        await using (var scope = Scope(SystemUser.Name))
            await scope.Get<AccountsDbContext>().Database.EnsureDeletedAsync();
        await services.DisposeAsync();
    }

    /// <summary>One request / circuit acting as <paramref name="actingUser"/>.</summary>
    public TestScope Scope(string actingUser = "tester", bool canViewPay = true, bool readOnly = false)
    {
        var scope = services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TestCurrentUser>().UserName = actingUser;
        scope.ServiceProvider.GetRequiredService<TestPayAccess>().CanViewPay = canViewPay;
        scope.ServiceProvider.GetRequiredService<TestWriteAccess>().ReadOnly = readOnly;
        return new TestScope(scope);
    }
}

public sealed class TestPayAccess : IPayAccess
{
    public bool CanViewPay { get; set; } = true;
}

public sealed class TestWriteAccess : IWriteAccess
{
    public bool ReadOnly { get; set; }
    public bool IsReadOnly(Type context) => ReadOnly;
}

public sealed class TestCurrentUser : ICurrentUser
{
    public string UserName { get; set; } = "tester";
}

public sealed class TestScope(AsyncServiceScope scope) : IAsyncDisposable
{
    public T Get<T>() where T : notnull => scope.ServiceProvider.GetRequiredService<T>();
    public ValueTask DisposeAsync() => scope.DisposeAsync();
}

[CollectionDefinition(Name)]
public sealed class LocalDbCollection : ICollectionFixture<LocalDbFixture>
{
    public const string Name = "LocalDB";
}

/// <summary>
/// The data-migration tool deletes everything it loads, so its tests get a database of their own (run one after
/// another, apart from the tests of <see cref="LocalDbCollection"/>).
/// </summary>
public sealed class MigrationDbFixture : LocalDbFixture;

[CollectionDefinition(Name)]
public sealed class MigrationDbCollection : ICollectionFixture<MigrationDbFixture>
{
    public const string Name = "Migration DB";
}
