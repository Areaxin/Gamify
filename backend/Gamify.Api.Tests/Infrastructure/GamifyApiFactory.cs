using Gamify.Api;
using Gamify.Api.Ai;
using Gamify.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Gamify.Api.Tests.Infrastructure;

internal sealed class GamifyApiFactory : WebApplicationFactory<Program>
{
    public const string OpenAiKey = "test-openai-key-0000";

    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"gamify-tests-{Guid.NewGuid():N}.db");

    public FakeOpenAiHandler OpenAi { get; } = new();
    public FakeStoreHandler Stores { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<GamifyDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<GamifyDbContext>>();
            services.RemoveAll<GamifyDbContext>();
            services.AddDbContext<GamifyDbContext>(options => options.UseSqlite($"Data Source={_databasePath}"));

            services.RemoveAll<IOptions<AiOptions>>();
            services.AddSingleton(Options.Create(new AiOptions { ApiKey = OpenAiKey, Model = "test-model" }));
            services.AddHttpClient<OpenAiResponsesClient>().ConfigurePrimaryHttpMessageHandler(() => OpenAi);
            services.AddHttpClient<LiveStoreClient>().ConfigurePrimaryHttpMessageHandler(() => Stores);
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<GamifyDbContext>().Database.EnsureCreated();
        return host;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        SqliteConnection.ClearAllPools();
        try
        {
            File.Delete(_databasePath);
        }
        catch (IOException)
        {
        }
    }
}
