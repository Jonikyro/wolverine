using IntegrationTests;
using JasperFx;
using JasperFx.Resources;
using Marten;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Shouldly;
using Wolverine;
using Wolverine.EntityFrameworkCore;
using Wolverine.EntityFrameworkCore.Codegen;
using Wolverine.Marten.Persistence.Sagas;
using Wolverine.Persistence.Durability;
using Wolverine.Postgresql;
using Wolverine.Runtime;
using Wolverine.Runtime.Handlers;
using Wolverine.SqlServer;
using Xunit;

namespace PersistenceTests;

public class application_of_transaction_middleware : IAsyncLifetime
{
    private IHost _host;
    private IServiceContainer theContainer;
    private HandlerGraph theHandlers;

    public async Task InitializeAsync()
    {
        _host = await Host.CreateDefaultBuilder().UseWolverine(opts =>
        {
            opts.Durability.Mode = DurabilityMode.Solo;
            opts.Durability.DurabilityAgentEnabled = false;

            opts.Services.AddMarten(Servers.PostgresConnectionString);
            opts.Services.AddDbContextWithWolverineIntegration<ISampleDbContext1, SampleDbContext>(x =>
                x.UseSqlServer(Servers.SqlServerConnectionString));

            opts.Services.AddScoped<ISampleDbContext2, SampleDbContext>();

            opts.PersistMessagesWithSqlServer(Servers.SqlServerConnectionString, role: MessageStoreRole.Ancillary);
            opts.PersistMessagesWithPostgresql(Servers.PostgresConnectionString);

            opts.Policies.AutoApplyTransactions();

            opts.Services.AddScoped<ISomeService, SomeService>();

            opts.Services.AddResourceSetupOnStartup();
        }).StartAsync();

        this.theHandlers = this._host.Services.GetRequiredService<IWolverineRuntime>().ShouldBeOfType<WolverineRuntime>()
            .Handlers;

        this.theContainer = this._host.Services.GetRequiredService<IServiceContainer>();
    }

    public async Task DisposeAsync()
    {
        await this._host.StopAsync();
        this._host.Dispose();
    }

    [Theory]
    [InlineData(typeof(T1), false)]
    [InlineData(typeof(T2), false)]
    [InlineData(typeof(T3), true)]
    [InlineData(typeof(T4), false)]
    [InlineData(typeof(T5), false)]
    [InlineData(typeof(T6), false)]
    [InlineData(typeof(T7), true)]
    public void marten_document_session_matching(Type messageType, bool expected)
    {
        MartenPersistenceFrameProvider provider = new MartenPersistenceFrameProvider();
        var chain = this.theHandlers.ChainFor(messageType);

        provider.CanApply(chain, this.theContainer).ShouldBe(expected);
    }

    [Theory]
    [InlineData(typeof(T1), false)]
    [InlineData(typeof(T2), false)]
    [InlineData(typeof(T3), false)]
    [InlineData(typeof(T4), true)]
    [InlineData(typeof(T5), true)]
    [InlineData(typeof(T6), true)]
    [InlineData(typeof(T7), false)]
    public void dbcontext_matching(Type messageType, bool expected)
    {
        EFCorePersistenceFrameProvider provider = new EFCorePersistenceFrameProvider();
        var chain = this.theHandlers.ChainFor(messageType);

        chain.ShouldNotBeNull();

        provider.CanApply(chain, this.theContainer).ShouldBe(expected);
    }
}

public class T7Handler
{
    private readonly ISomeService _service;

    public T7Handler(ISomeService service)
    {
        this._service = service;
    }

    public void Handle(T7 message)
    {
    }
}

public interface ISomeService;

public class SomeService : ISomeService
{
    public SomeService(IDocumentSession session)
    {
    }
}

public static class TransactionHandler
{
    public static void Handle(T1 t, SqlConnection connection)
    {
    }

    public static void Handle(T2 t, NpgsqlTransaction connection)
    {
    }

    public static void Handle(T3 t, IDocumentSession session)
    {
    }

    public static void Handle(T4 t, SampleDbContext context)
    {
    }

    public static void Handle(T5 t, ISampleDbContext1 context)
    {
    }

    public static void Handle(T6 t, ISampleDbContext1 context1, ISampleDbContext2 context2)
    {
    }
}

public record T1;

public record T2;

public record T3;

public record T4;

public record T5;

public record T6;

public record T7;