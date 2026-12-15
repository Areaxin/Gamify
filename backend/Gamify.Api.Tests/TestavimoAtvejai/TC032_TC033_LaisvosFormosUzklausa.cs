using Gamify.Api.Controllers;
using Gamify.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;
using static Gamify.Api.Tests.Infrastructure.RecommendationTestContext;

namespace Gamify.Api.Tests.TestavimoAtvejai;

public sealed class TC032_LaisvosFormosUzklausa
{
    private const string Uzklausa = "Noriu ramaus žaidimo vakarui su draugais, iki 20 €, kuris tiktų pradedantiesiems.";

    [Fact(DisplayName = "TC-032 1–2. DI išskiria kriterijus pagal JSON schemą ir grąžinama ne mažiau kaip 5 žaidimai")]
    public async Task GrazinamaNeMaziauKaipPenkiZaidimai()
    {
        await using var test = await Create();
        await test.AddUser(1, "demo", new DateOnly(1995, 1, 1), [1]);
        test.Offer(new AiFilters("relaxing", 2000, 2, "beginner"), RelaxingGames(7));

        var body = Body(await test.Search(1, Uzklausa), 200);

        Assert.InRange(Titles(body).Length, 5, 10);
        Assert.Null(body.GetProperty("message").GetString());
        Assert.All(body.GetProperty("games").EnumerateArray(), game =>
        {
            Assert.InRange(game.GetProperty("priceCents").GetInt32(), 0, 2000);
            Assert.InRange(game.GetProperty("matchPercentage").GetInt32(), 0, 100);
        });
    }

    [Theory(DisplayName = "TC-032 3–4. Per ilga arba tuščia užklausa atmetama su klaidos pranešimu")]
    [InlineData(1001, "Aprašymas negali viršyti 1000 simbolių.")]
    [InlineData(0, "Aprašykite, kokio žaidimo ieškote.")]
    public async Task NetinkamaUzklausaAtmetama(int length, string message)
    {
        await using var test = await Create();
        await test.AddUser(1, "demo", new DateOnly(1995, 1, 1), [1]);

        var body = Body(await test.Search(1, new string('a', length)), 400);

        Assert.Equal(message, body.GetProperty("message").GetString());
        Assert.Empty(test.OpenAi.Requests);
    }

    [Fact(DisplayName = "TC-032 1000 simbolių užklausa dar priimama")]
    public async Task TukstantisSimboliuPriimamas()
    {
        await using var test = await Create();
        await test.AddUser(1, "demo", new DateOnly(1995, 1, 1), [1]);
        test.Offer(new AiFilters("relaxing"), RelaxingGames(5));

        Body(await test.Search(1, new string('ž', 1000)), 200);
    }

    [Fact(DisplayName = "TC-032 5. DI pasiūlytas neegzistuojantis ar neoficialus žaidimas į rezultatus nepatenka")]
    public async Task NeegzistuojantisZaidimasNepateikiamas()
    {
        await using var test = await Create();
        await test.AddUser(1, "demo", new DateOnly(1995, 1, 1), [1]);
        test.Offer(new AiFilters("relaxing"),
        [
            .. RelaxingGames(5),
            new WebGameStub(5001, "Išgalvotas žaidimas", 500, ExistsInStore: false),
            new WebGameStub(5002, "Neoficiali svetainė", 500, StoreUrl: "https://example.com/app/5002/"),
            new WebGameStub(5003, "Netikras Steam domenas", 500, StoreUrl: "https://store.steampowered.com.example.com/app/5003/")
        ]);

        var body = Body(await test.Search(1, Uzklausa), 200);

        Assert.Equal(5, Titles(body).Length);
        Assert.DoesNotContain("Išgalvotas žaidimas", Titles(body));
        Assert.DoesNotContain("Neoficiali svetainė", Titles(body));
        Assert.DoesNotContain("Netikras Steam domenas", Titles(body));
        Assert.All(body.GetProperty("games").EnumerateArray(), game =>
            Assert.StartsWith("https://store.steampowered.com/app/", game.GetProperty("storeUrl").GetString()));
    }

    [Fact(DisplayName = "TC-032 Nesant tinkamų žaidimų pateikiamas aiškus pranešimas")]
    public async Task NesantTinkamuPateikiamasPranesimas()
    {
        await using var test = await Create();
        await test.AddUser(1, "demo", new DateOnly(1995, 1, 1), [1]);
        test.Offer(new AiFilters("relaxing"), new WebGameStub(5101, "Siaubo žaidimas", 999, Moods: ["horror"]));

        var body = Body(await test.Search(1, Uzklausa), 200);

        Assert.Empty(Titles(body));
        Assert.Equal("Nieko nerasta.", body.GetProperty("message").GetString());
    }

    [Fact(DisplayName = "TC-032 Paieškai reikalingas užpildytas profilis (gimimo data ir platformos)")]
    public async Task ReikalingasUzpildytasProfilis()
    {
        await using var test = await Create();
        await test.AddUser(1, "be datos", null, [1]);
        await test.AddUser(2, "be platformų", new DateOnly(1995, 1, 1), []);

        Assert.Equal("Pirmiausia profilyje nurodykite gimimo datą.",
            Body(await test.Search(1, Uzklausa), 400).GetProperty("message").GetString());
        Assert.Equal("Pirmiausia profilyje pasirinkite turimas platformas.",
            Body(await test.Search(2, Uzklausa), 400).GetProperty("message").GetString());
    }
}

public sealed class TC033_UzklausuSablonai
{
    [Fact(DisplayName = "TC-033 1. Pateikiami ne mažiau kaip 5 iš anksto paruošti užklausų šablonai")]
    public async Task PateikiamiPenkiSablonai()
    {
        await using var test = await Create();

        var result = await new QueryTemplatesController(test.Db).Get(CancellationToken.None);

        var templates = Body(result, 200).EnumerateArray().ToArray();
        Assert.True(templates.Length >= 5);
        Assert.All(templates, template =>
        {
            Assert.False(string.IsNullOrWhiteSpace(template.GetProperty("title").GetString()));
            Assert.False(string.IsNullOrWhiteSpace(template.GetProperty("text").GetString()));
        });
        Assert.Equal("Ramus žaidimas vienam", templates[0].GetProperty("title").GetString());
    }

    [Fact(DisplayName = "TC-033 Neaktyvūs šablonai nerodomi, o likę rikiuojami pagal eiliškumą")]
    public async Task NeaktyvusSablonaiNerodomi()
    {
        await using var test = await Create();
        await test.Db.QueryTemplates.Where(template => template.Id == 1)
            .ExecuteUpdateAsync(setters => setters.SetProperty(template => template.IsActive, false));

        var templates = Body(await new QueryTemplatesController(test.Db).Get(CancellationToken.None), 200)
            .EnumerateArray().Select(template => template.GetProperty("id").GetInt32()).ToArray();

        Assert.DoesNotContain(1, templates);
        Assert.Equal(templates.Order(), templates);
    }

    [Fact(DisplayName = "TC-033 3. Šablono tekstas su pakeistu biudžetu apdorojamas kaip laisvos formos užklausa")]
    public async Task SablonasApdorojamasKaipLaisvaUzklausa()
    {
        await using var test = await Create();
        await test.AddUser(1, "demo", new DateOnly(1995, 1, 1), [1]);
        test.Offer(new AiFilters("party", 3000, 4), RelaxingGames(5).Select(game => game with { Moods = ["party"] }).ToArray());
        var template = Body(await new QueryTemplatesController(test.Db).Get(CancellationToken.None), 200)
            .EnumerateArray().Single(item => item.GetProperty("id").GetInt32() == 4).GetProperty("text").GetString()!;
        var edited = template.Replace("20 eurų", "30 eurų");

        var body = Body(await test.Search(1, edited), 200);

        Assert.Equal(edited, test.OpenAi.LastSearchInput.GetProperty("query").GetString());
        Assert.Equal(5, Titles(body).Length);
    }
}
