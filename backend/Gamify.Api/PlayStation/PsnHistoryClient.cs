using System.Globalization;
using System.Net;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;

namespace Gamify.Api.PlayStation;

public sealed record PlayedGame(string Title, string? Platform, int? MinutesPlayed, DateTimeOffset LastPlayed);

public sealed record PsnHistory(string OnlineId, IReadOnlyList<PlayedGame> Games);

public sealed class PsnHistoryException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}

public sealed class PsnHistoryClient(IHttpClientFactory clients, IMemoryCache cache) : IDisposable
{
    private const string Dashboard = "https://psplaytime.com/dashboard";
    private const string Unavailable = "„PS Playtime“ šiuo metu nepasiekiamas. Pabandykite vėliau.";
    private const string MissingHistory = "Viešos žaidimų istorijos nerasta. Patikrinkite PSN Online ID didžiąsias ir mažąsias raides bei istorijos privatumo nustatymus.";
    private readonly SemaphoreSlim lookupLock = new(1, 1);
    private DateTimeOffset nextLookup;

    public async Task<PsnHistory> GetHistoryAsync(string onlineId, CancellationToken cancellationToken)
    {
        var key = (typeof(PsnHistory), onlineId);
        if (cache.TryGetValue(key, out PsnHistory? cached) && cached is not null)
            return cached;

        await lookupLock.WaitAsync(cancellationToken);
        try
        {
            if (cache.TryGetValue(key, out cached) && cached is not null)
                return cached;

            // Limit requests to the public site, including lookups for different users.
            var delay = nextLookup - DateTimeOffset.UtcNow;
            if (delay > TimeSpan.Zero)
                await Task.Delay(delay, cancellationToken);

            nextLookup = DateTimeOffset.UtcNow.AddSeconds(3);
            using var client = clients.CreateClient(nameof(PsnHistoryClient));
            var url = QueryHelpers.AddQueryString(Dashboard, "player_name", onlineId);
            using var response = await client.GetAsync(url, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
                throw new PsnHistoryException(404, MissingHistory);
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentType?.MediaType != "text/html")
                throw new PsnHistoryException(502, Unavailable);

            var html = await response.Content.ReadAsStringAsync(cancellationToken);
            var history = await ParseHistoryAsync(html, onlineId, cancellationToken);
            cache.Set(key, history, TimeSpan.FromMinutes(5));
            return history;
        }
        catch (Exception error) when (error is HttpRequestException
            || error is OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            throw new PsnHistoryException(502, Unavailable);
        }
        finally
        {
            lookupLock.Release();
        }
    }

    private static async Task<PsnHistory> ParseHistoryAsync(string html, string onlineId, CancellationToken cancellationToken)
    {
        using var document = await new HtmlParser().ParseDocumentAsync(html, cancellationToken);
        var results = document.QuerySelector("turbo-frame#dashboard [data-controller~='games-sort']");
        var profileId = results?.QuerySelector("h2")?.TextContent.Trim();
        if (results is null || !string.Equals(profileId, onlineId, StringComparison.OrdinalIgnoreCase))
            throw new PsnHistoryException(404, MissingHistory);

        var container = results.QuerySelector("[data-games-sort-target='container']");
        if (container is null)
            throw new PsnHistoryException(502, "Nepavyko perskaityti „PS Playtime“ žaidimų sąrašo.");

        var games = container.QuerySelectorAll(".game-item")
            .Select(ReadGame)
            .OfType<PlayedGame>()
            .OrderByDescending(game => game.LastPlayed)
            .DistinctBy(game => LocalGameRecommendations.NormalizeTitle(game.Title))
            .Take(5)
            .ToArray();
        return new PsnHistory(profileId!, games);
    }

    private static PlayedGame? ReadGame(IElement card)
    {
        var heading = card.QuerySelector("h4");
        var title = heading?.TextContent.Trim();
        if (string.IsNullOrWhiteSpace(title) || title.Length > 200
            || !DateTimeOffset.TryParse(card.GetAttribute("data-last-played-at"), CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out var lastPlayed))
            return null;

        var platform = heading?.NextElementSibling?.TextContent.Trim();
        var seconds = card.GetAttribute("data-playtime-seconds");
        var minutes = int.TryParse(seconds, NumberStyles.None, CultureInfo.InvariantCulture, out var playtime)
            ? playtime / 60
            : (int?)null;

        return new PlayedGame(title, platform, minutes, lastPlayed);
    }

    public void Dispose() => lookupLock.Dispose();
}
