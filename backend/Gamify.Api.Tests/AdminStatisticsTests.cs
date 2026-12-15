using Gamify.Api.Controllers;
using Gamify.Api.Data;
using Gamify.Api.PlayStation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Gamify.Api.Tests;

public sealed class AdminStatisticsTests
{
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public async Task StatisticsUseSelectedPeriodAndWeightedMeanAndCountFailedCalls()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<GamifyDbContext>().UseSqlite(connection).Options;
        await using var db = new GamifyDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var clock = new Clock();
        var catalog = new CatalogIndex(clock, NullLogger<CatalogIndex>.Instance);
        var controller = new AdminStatisticsController(db, clock, catalog);
        var stats = new RequestStatistics(options, clock, NullLogger<RequestStatistics>.Instance);
        Assert.Null((await controller.Get(default)).Value!.AverageAiMs);
        Assert.IsType<BadRequestObjectResult>((await controller.Get(default, -1)).Result);
        await stats.RecordAsync("HTTP", true);
        await stats.RecordAsync("OpenAI", true, 600);
        clock.Now = clock.Now.AddMinutes(16);
        await stats.RecordAsync("HTTP", false);
        await stats.RecordAsync("Ollama", false, 100);
        await stats.RecordAsync("Ollama", false, 200);
        var recent = (await controller.Get(default, 15)).Value!;
        Assert.Equal(1, recent.Requests);
        Assert.Equal(0, recent.Errors);
        Assert.Equal(2, recent.OllamaRequests);
        Assert.Equal(150, recent.AverageAiMs);
        Assert.True(recent.Catalog.Success);
        Assert.True(recent.Catalog.Games > 0);
        Assert.Equal(clock.Now.AddMinutes(-16), recent.Catalog.CompletedAt);
        var hour = (await controller.Get(default)).Value!;
        Assert.Equal(300, hour.AverageAiMs);
        Assert.Equal(1, hour.Errors);
        Assert.Equal(1, hour.AiErrors);
        Assert.Equal(3, hour.AiRequests);
        await Assert.ThrowsAsync<HttpRequestException>(() =>
            stats.MeasureAiAsync<int>("Ollama", () => throw new HttpRequestException()));
        Assert.Equal(2, (await controller.Get(default)).Value!.AiErrors);
    }
}
