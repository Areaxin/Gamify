using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Web;

namespace Gamify.Api.Tests.Infrastructure;

public sealed class FakeStoreHandler : HttpMessageHandler
{
    private readonly ConcurrentDictionary<int, WebGameStub> _steamGames = new();

    public void Add(params WebGameStub[] games)
    {
        foreach (var game in games.Where(game => game.ExistsInStore && game.StoreUrl is null))
            _steamGames[game.AppId] = game;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var uri = request.RequestUri!;
        if (uri.Host != "store.steampowered.com" || uri.AbsolutePath != "/api/appdetails")
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));

        var appId = HttpUtility.ParseQueryString(uri.Query)["appids"]!;
        object item = _steamGames.TryGetValue(int.Parse(appId), out var game)
            ? new
            {
                success = true,
                data = new
                {
                    name = game.Title,
                    type = "game",
                    is_free = game.PriceCents == 0,
                    required_age = game.RequiredAge,
                    price_overview = new { currency = "EUR", initial = game.PriceCents, final = game.PriceCents },
                    categories = new[] { new { id = 2 }, new { id = 1 } },
                    pc_requirements = new { minimum = "<strong>Minimum:</strong> Windows 10" }
                }
            }
            : new { success = false };

        var body = JsonSerializer.Serialize(new Dictionary<string, object> { [appId] = item });
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        });
    }
}
