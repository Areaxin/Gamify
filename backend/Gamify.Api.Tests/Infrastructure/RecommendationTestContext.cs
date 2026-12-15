using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using Gamify.Api.Ai;
using Gamify.Api.Controllers;
using Gamify.Api.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;

namespace Gamify.Api.Tests.Infrastructure;

public sealed class RecommendationTestContext : IAsyncDisposable
{
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private readonly SqliteConnection _connection;
    private readonly HttpClient _aiHttp;
    private readonly HttpClient _storeHttp;

    private RecommendationTestContext(SqliteConnection connection, GamifyDbContext db)
    {
        _connection = connection;
        Db = db;
        _aiHttp = new HttpClient(OpenAi) { BaseAddress = new Uri("https://api.openai.com/v1/") };
        _storeHttp = new HttpClient(Stores);
        Statistics = new RequestStatistics(new DbContextOptionsBuilder<GamifyDbContext>()
            .UseSqlite(connection).Options, TimeProvider.System, new ListLogger<RequestStatistics>());
        Ai = new OpenAiResponsesClient(_aiHttp,
            Options.Create(new AiOptions { ApiKey = "test-key", Model = "test-model" }), Statistics);
        StoreClient = new LiveStoreClient(_storeHttp);
        Tickets = new RecommendationTickets(new EphemeralDataProtectionProvider());
    }

    public GamifyDbContext Db { get; }
    public RequestStatistics Statistics { get; }
    public FakeOpenAiHandler OpenAi { get; } = new();
    public FakeStoreHandler Stores { get; } = new();
    public OpenAiResponsesClient Ai { get; }
    public LiveStoreClient StoreClient { get; }
    public RecommendationTickets Tickets { get; }
    public ListLogger<LiveRecommendations> SearchLog { get; } = new();

    public static async Task<RecommendationTestContext> Create()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<GamifyDbContext>().UseSqlite(connection).Options;
        var db = new GamifyDbContext(options);
        await db.Database.EnsureCreatedAsync();
        return new RecommendationTestContext(connection, db);
    }

    public async Task<User> AddUser(int id, string name, DateOnly? birthDate, int[] platformIds, string? pcLevel = "Aukštas",
        int? preferredBudgetCents = null, string? preferredExperience = null)
    {
        var platforms = await Db.Platforms.Where(platform => platformIds.Contains(platform.Id)).ToListAsync();
        var user = new User
        {
            Id = id,
            Name = name,
            Email = $"user{id}@example.test",
            NormalizedEmail = $"USER{id}@EXAMPLE.TEST",
            PasswordHash = "not-a-real-hash",
            BirthDate = birthDate,
            Platforms = platforms,
            PcLevel = platformIds.Contains(Platform.PcId) ? pcLevel : null,
            PreferredBudgetCents = preferredBudgetCents,
            PreferredExperience = preferredExperience
        };
        Db.Users.Add(user);
        await Db.SaveChangesAsync();
        return user;
    }

    public void Offer(AiFilters filters, params WebGameStub[] games)
    {
        Stores.Add(games);
        OpenAi.ReturnGames(filters, games);
    }

    public RecommendationsController Recommendations(int userId) =>
        new(Db, Ai, new LiveRecommendations(Ai, StoreClient, SearchLog), Tickets) { ControllerContext = ControllerContext(userId) };

    public SavedPlaylistsController Playlists(int userId) =>
        new(Db, Tickets, StoreClient) { ControllerContext = ControllerContext(userId) };

    public QueryHistoryController History(int userId) => new(Db) { ControllerContext = ControllerContext(userId) };

    public UserGroupsController Groups(int userId) => new(Db) { ControllerContext = ControllerContext(userId) };

    public ProfileController Profile(int userId) => new(Db) { ControllerContext = ControllerContext(userId) };

    public Task<IActionResult> Search(int userId, string text, RecommendationFilters? filters = null,
        bool forGroup = false, int? groupId = null) =>
        Recommendations(userId).Search(new RecommendationRequest(text, forGroup, groupId, filters), CancellationToken.None);

    public static ControllerContext ControllerContext(int userId) => new()
    {
        HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            ], "test"))
        }
    };

    public static JsonElement Body(IActionResult result, int expectedStatus)
    {
        var objectResult = Assert.IsAssignableFrom<ObjectResult>(result);
        Assert.Equal(expectedStatus, objectResult.StatusCode ?? StatusCodes.Status200OK);
        return JsonSerializer.SerializeToElement(objectResult.Value, WebJson);
    }

    public static string[] Titles(JsonElement body) =>
        body.GetProperty("games").EnumerateArray().Select(game => game.GetProperty("title").GetString()!).ToArray();

    public static WebGameStub[] RelaxingGames(int count, int firstAppId = 1000) =>
        Enumerable.Range(0, count)
            .Select(index => new WebGameStub(firstAppId + index, $"Ramus žaidimas {index + 1}", 500 + index * 100))
            .ToArray();

    public async ValueTask DisposeAsync()
    {
        await Db.DisposeAsync();
        await _connection.DisposeAsync();
        _aiHttp.Dispose();
        _storeHttp.Dispose();
    }
}
