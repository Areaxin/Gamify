using System.Diagnostics;
using Gamify.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Gamify.Api;

public sealed class RequestStatistics(DbContextOptions<GamifyDbContext> options, TimeProvider clock,
    ILogger<RequestStatistics> logger)
{
    public async Task<T> MeasureAiAsync<T>(string source, Func<Task<T>> send)
    {
        var start = Stopwatch.GetTimestamp();
        var failed = true;
        try
        {
            var result = await send();
            failed = false;
            return result;
        }
        finally
        {
            await RecordAsync(source, failed, Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        }
    }

    public async Task RecordAsync(string source, bool failed, double durationMs = 0)
    {
        var second = clock.GetUtcNow().ToUnixTimeSeconds();
        try
        {
            // Use a separate context so a failed business transaction cannot discard the error count.
            await using var db = new GamifyDbContext(options);
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO RequestMetrics (Second, Source, Requests, Errors, TotalMs)
                VALUES ({second}, {source}, 1, {(failed ? 1 : 0)}, {durationMs})
                ON CONFLICT(Second, Source) DO UPDATE SET
                    Requests = Requests + 1, Errors = Errors + excluded.Errors, TotalMs = TotalMs + excluded.TotalMs
                """);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not record request statistics for {Source}", source);
        }
    }
}

public sealed class RequestStatisticsMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, RequestStatistics statistics)
    {
        var path = context.Request.Path;
        if (HttpMethods.IsOptions(context.Request.Method) || path.StartsWithSegments("/api/admin/statistics")
            || !(path.StartsWithSegments("/api") || path.StartsWithSegments("/share")))
        {
            await next(context);
            return;
        }

        var failed = true;
        try
        {
            await next(context);
            failed = context.Response.StatusCode >= 400;
        }
        finally
        {
            await statistics.RecordAsync("HTTP", failed);
        }
    }
}

public sealed class StatisticsCleanup(IServiceScopeFactory scopes, TimeProvider clock,
    ILogger<StatisticsCleanup> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1), clock);
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<GamifyDbContext>();
                var cutoff = clock.GetUtcNow().AddDays(-7).ToUnixTimeSeconds();
                await db.RequestMetrics.Where(m => m.Second <= cutoff).ExecuteDeleteAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Could not remove expired statistics");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
