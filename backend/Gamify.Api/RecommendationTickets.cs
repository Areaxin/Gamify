using System.Security.Cryptography;
using System.Text.Json;
using Gamify.Api.Data;
using Microsoft.AspNetCore.DataProtection;

namespace Gamify.Api;

public sealed class RecommendationTickets(IDataProtectionProvider protection)
{
    private readonly ITimeLimitedDataProtector protector =
        protection.CreateProtector("Gamify.SavedPlaylist.v1").ToTimeLimitedDataProtector();

    private ITimeLimitedDataProtector RatingProtector(int userId) =>
        protection.CreateProtector("Gamify.GameRating.v1", userId.ToString()).ToTimeLimitedDataProtector();

    public string CreateRating(int userId, string title) =>
        RatingProtector(userId).Protect(title, TimeSpan.FromHours(8));

    public string? ReadRating(int userId, string? token)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 8192) return null;
        try { return RatingProtector(userId).Unprotect(token); }
        catch (CryptographicException) { return null; }
    }

    public string Create(int userId, SavedPlaylistGame[] games) =>
        protector.Protect(JsonSerializer.Serialize(new Ticket(userId,
            games.Select(game => game with { PriceCents = null }).ToArray())), TimeSpan.FromHours(8));

    public SavedPlaylistGame[]? Read(string? token, int userId)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 80_000)
            return null;

        try
        {
            var ticket = JsonSerializer.Deserialize<Ticket>(protector.Unprotect(token));
            return ticket?.UserId == userId ? ticket.Games : null;
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private sealed record Ticket(int UserId, SavedPlaylistGame[] Games);
}
