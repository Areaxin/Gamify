using System.Net;
using Gamify.Api.PlayStation;
using Microsoft.Extensions.Caching.Memory;
using Xunit;

namespace Gamify.Api.Tests;

public sealed class PsnHistoryClientTests
{
    [Fact]
    public async Task History_UsesTheFiveMostRecentDistinctDatedGames()
    {
        var cards = Game("Old game", "2026-10-01T00:00:00Z")
            + Game("Never played", "")
            + Game("It Takes Two®", "2026-11-20T00:00:00Z")
            + Game("Astro Bot", "2026-11-25T00:00:00Z")
            + Game("It Takes Two", "2026-11-24T00:00:00Z")
            + Game("Ratchet &amp; Clank", "2026-11-22T00:00:00Z")
            + Game("Minecraft", "2026-11-23T00:00:00Z")
            + Game("Hades", "2026-11-21T00:00:00Z");
        var source = new ProfilePage(Profile("PlayerOne", cards));
        using var cache = new MemoryCache(new MemoryCacheOptions());
        using var client = new PsnHistoryClient(source, cache);

        var history = await client.GetHistoryAsync("PlayerOne", default);

        Assert.Equal("PlayerOne", history.OnlineId);
        Assert.Equal(["Astro Bot", "It Takes Two", "Minecraft", "Ratchet & Clank", "Hades"],
            history.Games.Select(game => game.Title));
        Assert.All(history.Games, game => Assert.Equal("PS5", game.Platform));
        Assert.All(history.Games, game => Assert.Equal(120, game.MinutesPlayed));
        Assert.Same(history, await client.GetHistoryAsync("PlayerOne", default));
        Assert.Equal(1, source.RequestCount);
    }

    [Fact]
    public async Task History_RejectsAProfileForADifferentNickname()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        using var client = new PsnHistoryClient(new ProfilePage(Profile("OtherPlayer", "")), cache);

        var error = await Assert.ThrowsAsync<PsnHistoryException>(() => client.GetHistoryAsync("PlayerOne", default));

        Assert.Equal(404, error.StatusCode);
    }

    private static string Profile(string onlineId, string cards) => $"""
        <turbo-frame id="dashboard">
          <div data-controller="games-sort">
            <h2>{onlineId}</h2>
            <div data-games-sort-target="container">{cards}</div>
          </div>
        </turbo-frame>
        """;

    private static string Game(string title, string lastPlayed) => $"""
        <div class="game-item" data-last-played-at="{lastPlayed}" data-playtime-seconds="7200">
          <div><h4>{title}</h4><span>PS5</span></div>
        </div>
        """;

    private sealed class ProfilePage(string html) : HttpMessageHandler, IHttpClientFactory
    {
        public int RequestCount { get; private set; }

        public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            Assert.Equal("https://psplaytime.com/dashboard?player_name=PlayerOne", request.RequestUri?.AbsoluteUri);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(html, System.Text.Encoding.UTF8, "text/html")
            });
        }
    }
}
