using Gamify.Api.Data;
using Gamify.Api.PlayStation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Gamify.Api.Controllers;

[ApiController]
[Authorize(Policy = "Administrator")]
[Route("api/admin/statistics")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminStatisticsController(GamifyDbContext db, TimeProvider clock, CatalogIndex catalog) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<StatisticsReport>> Get(CancellationToken cancellationToken, int minutes = 60)
    {
        if (minutes is not (15 or 60 or 1440 or 10080))
            return BadRequest(new { message = "Nepalaikomas laikotarpis." });

        var now = clock.GetUtcNow();
        var end = now.ToUnixTimeSeconds();
        var start = end - minutes * 60;
        var totals = await db.RequestMetrics.Where(m => m.Second > start && m.Second <= end)
            .GroupBy(m => m.Source)
            .Select(g => new { Source = g.Key, Count = g.Sum(m => m.Requests),
                Errors = g.Sum(m => m.Errors), Ms = g.Sum(m => m.TotalMs) })
            .ToListAsync(cancellationToken);

        var http = totals.SingleOrDefault(t => t.Source == "HTTP");
        var ai = totals.Where(t => t.Source != "HTTP").ToArray();
        var calls = ai.Sum(t => t.Count);
        var ratings = db.GameRatings.AsNoTracking().Where(r => r.UpdatedAt > start && r.UpdatedAt <= end);
        var summary = await ratings.GroupBy(r => 1)
            .Select(g => new { Count = g.Count(), Average = g.Average(r => r.Score) })
            .SingleOrDefaultAsync(cancellationToken);
        var latest = await ratings.OrderByDescending(r => r.UpdatedAt).ThenBy(r => r.Title)
            .Take(20).Select(r => new RecentRating(r.Title, r.Score, r.Comment, r.UpdatedAt))
            .ToListAsync(cancellationToken);
        return new StatisticsReport(now, http?.Count ?? 0, http?.Errors ?? 0, calls,
            ai.Sum(t => t.Errors), calls == 0 ? null : ai.Sum(t => t.Ms) / calls,
            ai.SingleOrDefault(t => t.Source == "Ollama")?.Count ?? 0, catalog.LastSync,
            new RatingSummary(summary?.Count ?? 0, summary?.Average, latest));
    }
}

public sealed record StatisticsReport(DateTimeOffset UpdatedAt, long Requests, long Errors,
    long AiRequests, long AiErrors, double? AverageAiMs, long OllamaRequests, CatalogSync Catalog, RatingSummary Ratings);

public sealed record RatingSummary(int Count, double? Average, List<RecentRating> Latest);
public sealed record RecentRating(string Title, int Score, string? Comment, long UpdatedAt);
