using System.Text.Json;
using Gamify.Api.Data;
using Gamify.Api.PlayStation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Gamify.Api.Controllers;

[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class SharedPlaylistController(GamifyDbContext db) : Controller
{
    [HttpGet("/share/{token:length(64)}")]
    public async Task<IActionResult> Show(string token, CancellationToken cancellationToken)
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
        Response.Headers["Content-Security-Policy"] =
            "default-src 'none'; img-src https:; style-src 'unsafe-inline'; frame-ancestors 'none'";

        var playlist = await db.SavedPlaylists.Where(p => p.ShareToken == token)
            .Select(p => new { p.Name, p.GamesJson }).SingleOrDefaultAsync(cancellationToken);
        if (playlist is null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View("Show");
        }

        var games = JsonSerializer.Deserialize<SavedPlaylistGame[]>(playlist.GamesJson) ?? [];
        return View("Show", new PublicPlaylist(playlist.Name, games.Select(ToPublicGame).ToArray()));
    }

    private static PublicGame ToPublicGame(SavedPlaylistGame game)
    {
        var store = StoreLinks.Resolve(game.StoreUrl);
        if (store is null && game.Platforms.Contains("PC"))
        {
            store = StoreLinks.Resolve(game.Title.Trim().ToLowerInvariant() switch
            {
                "minecraft" => "https://www.xbox.com/en-US/games/store/minecraft-java-bedrock-edition-for-pc/9NXP44L49SHJ",
                "fae farm" => StoreLinks.Steam(2230110),
                _ => null
            });
        }

        var cover = store?.SteamAppId is int id
            ? $"https://cdn.akamai.steamstatic.com/steam/apps/{id}/header.jpg"
            : game.CoverImageUrl;
        if (cover?.StartsWith("https://", StringComparison.OrdinalIgnoreCase) != true)
            cover = PlayStationCatalog.Games.FirstOrDefault(g =>
                g.Title.Equals(game.Title.Trim(), StringComparison.OrdinalIgnoreCase))?.CoverImageUrl;

        return new PublicGame(game.Title, cover, game.Platforms, game.MaxPlayers, game.Pegi, game.Esrb, store);
    }
}

public sealed record PublicPlaylist(string Name, PublicGame[] Games);
public sealed record PublicGame(string Title, string? Cover, string[] Platforms, int MaxPlayers, int? Pegi,
    string? Esrb, StoreLink? Store);
