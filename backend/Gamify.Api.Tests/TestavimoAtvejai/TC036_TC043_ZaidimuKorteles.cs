using Gamify.Api.Data;
using Gamify.Api.Tests.Infrastructure;
using Xunit;
using static Gamify.Api.Tests.Infrastructure.RecommendationTestContext;

namespace Gamify.Api.Tests.TestavimoAtvejai;

public sealed class TC036_ZaidimuKorteles
{
    [Fact(DisplayName = "TC-036 Kortelėje pateikiamas pavadinimas, viršelis, kaina, platformos, atitikimo balas ir paaiškinimas")]
    public async Task KortelejePateikiamaPagrindineInformacija()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [1]);
        test.Offer(new AiFilters("relaxing", 2000, 2, "beginner"), new WebGameStub(413150, "Stardew Valley", 1399, Pegi: 12, Esrb: 10));

        var game = Body(await test.Search(1, "Ramus žaidimas dviem iki 20 €"), 200).GetProperty("games")[0];

        Assert.Equal("Stardew Valley", game.GetProperty("title").GetString());
        Assert.Equal("https://cdn.akamai.steamstatic.com/steam/apps/413150/library_600x900.jpg", game.GetProperty("coverImageUrl").GetString());
        Assert.Equal(1399, game.GetProperty("priceCents").GetInt32());
        Assert.Equal(["PC"], game.GetProperty("platforms").EnumerateArray().Select(item => item.GetString()!));
        Assert.Equal(RecommendationScoring.Calculate(
            new Game { PriceCents = 1399, MaxPlayers = 4, Difficulty = 1, Moods = GameMood.Relaxing },
            "relaxing", 2000, 2, "beginner").Percentage, game.GetProperty("matchPercentage").GetInt32());
        var explanation = game.GetProperty("explanation").GetString()!;
        Assert.StartsWith("Atitinka „rami“ nuotaiką", explanation);
        Assert.InRange(explanation.Split(';', '.').Count(part => !string.IsNullOrWhiteSpace(part)), 1, 4);
        Assert.Equal("Steam", game.GetProperty("storeName").GetString());
    }

    [Theory(DisplayName = "TC-036 Atitikimo balas skaičiuojamas pagal svertinę formulę (0–100)")]
    [InlineData("relaxing", 2000, 2, "beginner", 1000, 4, 1, 88)]
    [InlineData("action", null, null, null, 1000, 4, 1, 0)]
    [InlineData(null, null, null, null, 1000, 4, 1, 50)]
    [InlineData("relaxing", 1000, null, null, 0, 1, 3, 100)]
    public void AtitikimoBalasSkaiciuojamas(string? mood, int? budget, int? players, string? experience,
        int price, int maxPlayers, int difficulty, int expected)
    {
        var game = new Game { Moods = GameMood.Relaxing, PriceCents = price, MaxPlayers = maxPlayers, Difficulty = difficulty };

        Assert.Equal(expected, RecommendationScoring.Calculate(game, mood, budget, players, experience).Percentage);
    }
}

public sealed class TC043_Rusiavimas
{
    [Fact(DisplayName = "TC-043 Numatytasis rūšiavimas – pagal atitikimo balą mažėjančia tvarka, esant lygybei – pigesni pirmiau")]
    public async Task NumatytasisRusiavimasPagalAtitikima()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [1]);
        test.Offer(new AiFilters("relaxing", 2000, null, "beginner"),
            new WebGameStub(6001, "Brangus lengvas", 1900, Difficulty: 1),
            new WebGameStub(6002, "Pigus sunkus", 100, Difficulty: 3),
            new WebGameStub(6003, "Pigus lengvas", 100, Difficulty: 1),
            new WebGameStub(6004, "Vidutinis", 1000, Difficulty: 2));

        var games = Body(await test.Search(1, "Ramus žaidimas"), 200).GetProperty("games").EnumerateArray().ToArray();

        var scores = games.Select(game => game.GetProperty("matchPercentage").GetInt32()).ToArray();
        Assert.Equal(scores.OrderDescending(), scores);
        Assert.Equal("Pigus lengvas", games[0].GetProperty("title").GetString());
        Assert.Equal(Enumerable.Range(1, games.Length), games.Select(game => game.GetProperty("id").GetInt32()));
    }
}
