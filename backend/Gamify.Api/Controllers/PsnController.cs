using System.Text.Json;
using System.Text.RegularExpressions;
using Gamify.Api.PlayStation;
using Gamify.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Gamify.Api.Controllers;

[ApiController]
[Authorize]
[EnableRateLimiting("psn")]
[Route("api/psn")]
public sealed partial class PsnController(
    PsnHistoryClient psn, LocalGameRecommendations localAi, GamifyDbContext db, RecommendationTickets tickets) : ControllerBase
{
    [HttpGet("history")]
    public async Task<IActionResult> History(string? onlineId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await GetHistoryAsync(onlineId, cancellationToken));
        }
        catch (PsnHistoryException error)
        {
            return StatusCode(error.StatusCode, new { message = error.Message });
        }
    }

    [HttpPost("recommendations")]
    public async Task<IActionResult> Recommendations(PsnRecommendationRequest request, CancellationToken cancellationToken)
    {
        if (!JwtSessions.TryReadClaims(User, out var userId, out _)) return Unauthorized();
        if (request.Console is not (null or "PS4" or "PS5"))
            return BadRequest(new { message = "Pasirinkite PS4 arba PS5." });

        try
        {
            var history = await GetHistoryAsync(request.OnlineId, cancellationToken);
            if (history.Games.Count == 0)
                return BadRequest(new { message = "PSN istorijoje nėra žaidimų, pagal kuriuos būtų galima rekomenduoti." });

            var console = request.Console ?? (history.Games.Any(game => game.Platform == "PS5")
                || !history.Games.Any(game => game.Platform == "PS4") ? "PS5" : "PS4");
            var disliked = await db.GameRatings.Where(r => r.UserId == userId && r.Score <= 2)
                .Select(r => r.GameKey).ToHashSetAsync(cancellationToken);
            var games = await localAi.GenerateAsync(history.Games, console, cancellationToken, disliked);
            var ratings = await Ratings.ForGames(db, tickets, userId, games.Select(g => g.Title), cancellationToken);
            return Ok(new { model = LocalGameRecommendations.Model, games, ratings });
        }
        catch (PsnHistoryException error)
        {
            return StatusCode(error.StatusCode, new { message = error.Message });
        }
        catch (HttpRequestException error) when (error.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return StatusCode(503, new { message = "Vietiniame „Ollama“ nerastas modelis qwen3.5:4b." });
        }
        catch (HttpRequestException)
        {
            return StatusCode(503, new { message = "Nepavyko susisiekti su vietiniu „Ollama“. Patikrinkite, ar jis paleistas." });
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return StatusCode(504, new { message = "Vietinis AI užtruko per ilgai. Pabandykite dar kartą." });
        }
        catch (JsonException)
        {
            return StatusCode(502, new { message = "Vietinis AI negrąžino tinkamų rekomendacijų. Pabandykite dar kartą." });
        }
    }

    private Task<PsnHistory> GetHistoryAsync(string? onlineId, CancellationToken cancellationToken)
    {
        onlineId = onlineId?.Trim();
        if (onlineId is null || !OnlineIdPattern().IsMatch(onlineId))
            throw new PsnHistoryException(400, "Įveskite galiojantį 3–16 simbolių PSN Online ID.");
        return psn.GetHistoryAsync(onlineId, cancellationToken);
    }

    [GeneratedRegex(@"\A[A-Za-z][A-Za-z0-9_-]{2,15}\z", RegexOptions.CultureInvariant)]
    private static partial Regex OnlineIdPattern();
}

public sealed record PsnRecommendationRequest(string? OnlineId, string? Console);
