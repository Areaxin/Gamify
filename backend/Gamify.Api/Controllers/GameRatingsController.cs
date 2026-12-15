using System.Text;
using System.Text.RegularExpressions;
using Gamify.Api.Data;
using Gamify.Api.PlayStation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Gamify.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/game-ratings")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class GameRatingsController(GamifyDbContext db, RecommendationTickets tickets, TimeProvider clock)
    : ControllerBase
{
    [HttpPut]
    public async Task<IActionResult> Save(RatingRequest request, CancellationToken cancellationToken)
    {
        if (!JwtSessions.TryReadClaims(User, out var userId, out _)) return Unauthorized();
        if (request.Score is < 1 or > 5)
            return BadRequest(new { message = "Pasirinkite nuo 1 iki 5 žvaigždučių." });
        var comment = request.Comment ?? "";
        if (comment.EnumerateRunes().Count() > 300)
            return BadRequest(new { message = "Komentaras negali viršyti 300 simbolių." });
        var title = tickets.ReadRating(userId, request.Ticket);
        if (string.IsNullOrWhiteSpace(title))
            return BadRequest(new { message = "Vertinimo laikas baigėsi. Atverkite žaidimą iš naujo." });

        // Store plain text only. Clients render comments as text, never as HTML.
        comment = Regex.Replace(comment, @"<[^>]*>|[<>\x00-\x08\x0B\x0C\x0E-\x1F]", "").Trim();
        var key = Ratings.Key(title);
        var now = clock.GetUtcNow().ToUnixTimeSeconds();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO GameRatings (UserId, GameKey, Title, Score, Comment, UpdatedAt)
            VALUES ({userId}, {key}, {title}, {request.Score}, {comment}, {now})
            ON CONFLICT(UserId, GameKey) DO UPDATE SET
                Score = excluded.Score, Comment = excluded.Comment, UpdatedAt = excluded.UpdatedAt
            """, cancellationToken);
        return Ok(new RatingView(request.Ticket!, request.Score, comment));
    }
}

public sealed record RatingRequest(string? Ticket, int Score, string? Comment);
public sealed record RatingView(string Ticket, int? Score, string? Comment);

internal static class Ratings
{
    internal static string Key(string title)
    {
        var key = LocalGameRecommendations.NormalizeTitle(title);
        return key.Length == 0 ? title.Trim() : key;
    }

    internal static async Task<Dictionary<string, RatingView>> ForGames(GamifyDbContext db,
        RecommendationTickets tickets, int userId, IEnumerable<string> titles, CancellationToken cancellationToken)
    {
        var names = titles.Distinct().ToArray();
        var keys = names.Select(Key).ToArray();
        var ratings = await db.GameRatings.AsNoTracking()
            .Where(r => r.UserId == userId && keys.Contains(r.GameKey))
            .ToDictionaryAsync(r => r.GameKey, cancellationToken);
        return names.ToDictionary(title => title, title =>
        {
            var previous = ratings.GetValueOrDefault(Key(title));
            return new RatingView(tickets.CreateRating(userId, title), previous?.Score, previous?.Comment);
        });
    }
}
