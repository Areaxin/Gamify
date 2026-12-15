using System.Net;
using System.Text;
using System.Text.Json;

namespace Gamify.Api.Tests.Infrastructure;

public sealed record AiFilters(string? Mood = null, int? MaxBudgetCents = null, int? PlayerCount = null, string? Experience = null);

public sealed record WebGameStub(
    int AppId,
    string Title,
    int PriceCents,
    int? Pegi = 3,
    int? Esrb = 0,
    int MaxPlayers = 4,
    int? MinimumPcLevel = 1,
    int Difficulty = 1,
    string[]? Moods = null,
    string? StoreUrl = null,
    int RequiredAge = 0,
    bool ExistsInStore = true)
{
    public string Url => StoreUrl ?? $"https://store.steampowered.com/app/{AppId}/";
}

public sealed class FakeOpenAiHandler : HttpMessageHandler
{
    private readonly Queue<Func<HttpResponseMessage>> _responses = new();
    private readonly List<string> _requests = [];

    public IReadOnlyList<string> Requests
    {
        get { lock (_requests) return _requests.ToArray(); }
    }

    public JsonElement LastRequest => JsonDocument.Parse(Requests[^1]).RootElement;

    public JsonElement LastSearchInput => JsonDocument.Parse(LastRequest.GetProperty("input").GetString()!).RootElement;

    public void ReturnGames(AiFilters filters, params WebGameStub[] games) =>
        Enqueue(() => Json(HttpStatusCode.OK, ResponseBody(ResultText(filters, games), games)));

    public void ReturnText(string text) =>
        Enqueue(() => Json(HttpStatusCode.OK, ResponseBody(text, [])));

    public void ReturnStatus(HttpStatusCode status) =>
        Enqueue(() => Json(status, """{"error":{"message":"Imituota klaida"}}"""));

    public void TimeOut() =>
        Enqueue(() => throw new TaskCanceledException("Imituotas laiko limitas."));

    public void Enqueue(Func<HttpResponseMessage> response)
    {
        lock (_responses) _responses.Enqueue(response);
    }

    public static string ResultText(AiFilters filters, IEnumerable<WebGameStub> games) => JsonSerializer.Serialize(new
    {
        filters = new
        {
            mood = filters.Mood,
            maxBudgetCents = filters.MaxBudgetCents,
            playerCount = filters.PlayerCount,
            experience = filters.Experience
        },
        games = games.Select(game => new
        {
            title = game.Title,
            storeUrl = game.Url,
            ratingUrl = game.Pegi is null && game.Esrb is null ? null : game.Url,
            pegi = game.Pegi,
            esrb = game.Esrb,
            maxPlayers = game.MaxPlayers,
            minimumPcLevel = game.MinimumPcLevel,
            difficulty = game.Difficulty,
            moods = game.Moods ?? ["relaxing"]
        })
    });

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
        lock (_requests) _requests.Add(body);

        Func<HttpResponseMessage> respond;
        lock (_responses)
        {
            if (_responses.Count == 0)
                throw new InvalidOperationException("Testas nenurodė imituojamo OpenAI atsakymo.");
            respond = _responses.Dequeue();
        }
        return respond();
    }

    private static string ResponseBody(string text, IEnumerable<WebGameStub> games) => JsonSerializer.Serialize(new
    {
        status = "completed",
        output = new object[]
        {
            new
            {
                type = "web_search_call",
                action = new
                {
                    type = "search",
                    sources = games.Select(game => new { type = "url", url = game.Url }).ToArray()
                }
            },
            new
            {
                type = "message",
                content = new[] { new { type = "output_text", text, annotations = Array.Empty<object>() } }
            }
        }
    });

    private static HttpResponseMessage Json(HttpStatusCode status, string body) => new(status)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json")
    };
}
