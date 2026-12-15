using System.Net;
using System.Text.Json;
using Gamify.Api.Tests.Infrastructure;
using Xunit;
using static Gamify.Api.Tests.Infrastructure.RecommendationTestContext;

namespace Gamify.Api.Tests.TestavimoAtvejai;

public sealed class TC008_DiKalbos
{
    [Theory(DisplayName = "TC-008 Užklausos lietuvių ir anglų kalbomis apdorojamos ir interpretuojamos")]
    [InlineData("Noriu ramaus žaidimo vakarui su draugais, iki 20 €, kuris tiktų pradedantiesiems.")]
    [InlineData("I want a relaxing game for an evening with friends, up to 20 euros, suitable for beginners.")]
    public async Task UzklausosAbiemKalbomisApdorojamos(string text)
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [1]);
        test.Offer(new AiFilters("relaxing", 2000, 2, "beginner"), RelaxingGames(5));

        var body = Body(await test.Search(1, text), 200);

        Assert.Equal(text, test.OpenAi.LastSearchInput.GetProperty("query").GetString());
        Assert.Equal(5, Titles(body).Length);
        Assert.All(body.GetProperty("games").EnumerateArray(), game =>
            Assert.Contains("rami", game.GetProperty("explanation").GetString()));
    }
}

public sealed class TC009_StrukturizuotiRezultatai
{
    [Fact(DisplayName = "TC-009 DI modulis užklausoje reikalauja griežtos JSON schemos atsakymo")]
    public async Task DiUzklausaReikalaujaJsonSchemos()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [1]);
        test.Offer(new AiFilters("relaxing"), RelaxingGames(5));

        await test.Search(1, "Ramus žaidimas");

        var format = test.OpenAi.LastRequest.GetProperty("text").GetProperty("format");
        Assert.Equal("json_schema", format.GetProperty("type").GetString());
        Assert.Equal("game_search", format.GetProperty("name").GetString());
        Assert.True(format.GetProperty("strict").GetBoolean());
        var required = format.GetProperty("schema").GetProperty("required").EnumerateArray().Select(item => item.GetString()!);
        Assert.Equal(["filters", "games"], required);
        Assert.Equal("web_search", test.OpenAi.LastRequest.GetProperty("tools")[0].GetProperty("type").GetString());
    }

    [Fact(DisplayName = "TC-009 Atsakyme pateikiami visi numatyti struktūrizuoti žaidimo laukai")]
    public async Task AtsakymeYraVisiStrukturizuotiLaukai()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [1]);
        test.Offer(new AiFilters("relaxing", 2000), RelaxingGames(5));

        var body = Body(await test.Search(1, "Ramus žaidimas iki 20 €"), 200);

        string[] fields = ["id", "title", "coverImageUrl", "priceCents", "platforms", "matchPercentage", "explanation",
            "maxPlayers", "pegi", "esrb", "storeUrl", "storeName"];
        Assert.All(body.GetProperty("games").EnumerateArray(), game =>
            Assert.All(fields, field => Assert.True(game.TryGetProperty(field, out _), $"Trūksta lauko {field}")));
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("recommendationToken").GetString()));
    }

    [Theory(DisplayName = "TC-009 Schemos neatitinkantis DI atsakymas atmetamas (HTTP 502)")]
    [InlineData("""{"filters":{"mood":"relaxing","maxBudgetCents":null,"playerCount":null,"experience":null}}""")]
    [InlineData("""{"filters":{"mood":"relaxing","maxBudgetCents":null,"playerCount":null,"experience":null,"extra":1},"games":[]}""")]
    [InlineData("""{"filters":{"mood":"sad","maxBudgetCents":null,"playerCount":null,"experience":null},"games":[]}""")]
    [InlineData("""ne JSON""")]
    public async Task SchemosNeatitinkantisAtsakymasAtmetamas(string aiText)
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [1]);
        test.OpenAi.ReturnText(aiText);

        var body = Body(await test.Search(1, "Ramus žaidimas"), 502);

        Assert.Equal("Nepavyko gauti žaidimų iš interneto paieškos. Pabandykite dar kartą.", body.GetProperty("message").GetString());
    }
}

public sealed class TC010_PlatformaIrZanras
{
    [Fact(DisplayName = "TC-010 Rekomenduojami tik naudotojo platformą ir nurodytą žanrą (nuotaiką) atitinkantys žaidimai")]
    public async Task RekomendacijosAtitinkaPlatformaIrZanra()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [1]);
        WebGameStub[] games =
        [
            new(2001, "Ramus PC žaidimas", 999),
            new(2002, "Siaubo PC žaidimas", 999, Moods: ["horror"]),
            new(2003, "Ramus PlayStation žaidimas", 999, StoreUrl: "https://store.playstation.com/en-ie/concept/10000001"),
            new(2004, "Antras ramus PC žaidimas", 1499)
        ];
        test.Offer(new AiFilters("relaxing"), games);

        var body = Body(await test.Search(1, "Ramus žaidimas"), 200);

        Assert.Equal(["Ramus PC žaidimas", "Antras ramus PC žaidimas"], Titles(body));
        Assert.All(body.GetProperty("games").EnumerateArray(), game =>
            Assert.Equal(["PC"], game.GetProperty("platforms").EnumerateArray().Select(item => item.GetString()!)));
        Assert.Equal(["PC"], test.OpenAi.LastSearchInput.GetProperty("platforms").EnumerateArray().Select(item => item.GetString()!));
    }

    [Fact(DisplayName = "TC-010 Pasirinkus siaubo žanrą rekomenduojami tik siaubo žaidimai")]
    public async Task SiauboZanrasAtrenkaSiauboZaidimus()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [1]);
        test.Offer(new AiFilters("horror"),
            new WebGameStub(2101, "Phasmophobia", 1399, Pegi: 16, Esrb: 13, Moods: ["horror"]),
            new WebGameStub(2102, "Stardew Valley", 1399));

        var body = Body(await test.Search(1, "Siaubo žaidimas"), 200);

        Assert.Equal(["Phasmophobia"], Titles(body));
    }
}
