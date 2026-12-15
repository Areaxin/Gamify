using System.Net;
using Gamify.Api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;
using static Gamify.Api.Tests.Infrastructure.RecommendationTestContext;

namespace Gamify.Api.Tests.TestavimoAtvejai;

public sealed class TC012_IsorinioApiKlaidos
{
    [Fact(DisplayName = "TC-012 OpenAI HTTP 500 klaida: naudotojas gauna aiškų pranešimą (HTTP 502)")]
    public async Task Http500GrazinaAiskuPranesima()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [1]);
        test.OpenAi.ReturnStatus(HttpStatusCode.InternalServerError);

        var body = Body(await test.Search(1, "Ramus žaidimas"), 502);

        Assert.Equal("Nepavyko gauti žaidimų iš interneto paieškos. Pabandykite dar kartą.", body.GetProperty("message").GetString());
    }

    [Fact(DisplayName = "TC-012 Netinkamas OpenAI JSON atsakymas: naudotojas gauna aiškų pranešimą (HTTP 502)")]
    public async Task NetinkamasJsonGrazinaAiskuPranesima()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [1]);
        test.OpenAi.Enqueue(() => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{ sugadintas", System.Text.Encoding.UTF8, "application/json")
        });

        var body = Body(await test.Search(1, "Ramus žaidimas"), 502);

        Assert.Equal("Nepavyko gauti žaidimų iš interneto paieškos. Pabandykite dar kartą.", body.GetProperty("message").GetString());
    }

    [Fact(DisplayName = "TC-012 OpenAI laiko riba: naudotojas gauna aiškų pranešimą (HTTP 504)")]
    public async Task LaikoRibaGrazinaAiskuPranesima()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [1]);
        test.OpenAi.TimeOut();

        var body = Body(await test.Search(1, "Ramus žaidimas"), 504);

        Assert.Equal("DI atsakymas užtruko per ilgai. Pabandykite dar kartą.", body.GetProperty("message").GetString());
    }

    [Fact(DisplayName = "TC-012 Nesukonfigūravus OpenAI rakto pateikiamas aiškus pranešimas (HTTP 503)")]
    public async Task NesukonfiguravusRaktoPateikiamasPranesimas()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [1]);
        var unconfigured = new Gamify.Api.Ai.OpenAiResponsesClient(new HttpClient(),
            Microsoft.Extensions.Options.Options.Create(new Gamify.Api.Ai.AiOptions()), test.Statistics);
        var controller = new Gamify.Api.Controllers.RecommendationsController(test.Db, unconfigured,
            new LiveRecommendations(unconfigured, test.StoreClient, test.SearchLog), test.Tickets)
        {
            ControllerContext = ControllerContext(1)
        };

        var result = await controller.Search(new Gamify.Api.Controllers.RecommendationRequest("Ramus žaidimas"), CancellationToken.None);

        Assert.Equal("Rekomendacijoms dar nesukonfigūruotas OpenAI raktas arba modelis.",
            Body(result, 503).GetProperty("message").GetString());
    }
}

public sealed class TC027_AtkurimasPoSutrikimo
{
    [Fact(DisplayName = "TC-027 Po išorinės paslaugos sutrikimo sistema lieka pasiekiama ir pakartotinė užklausa pavyksta")]
    public async Task PakartotineUzklausaPavyksta()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [1]);
        test.OpenAi.ReturnStatus(HttpStatusCode.ServiceUnavailable);
        test.OpenAi.TimeOut();
        test.Offer(new AiFilters("relaxing"), RelaxingGames(5));

        Body(await test.Search(1, "Ramus žaidimas"), 502);
        Body(await test.Search(1, "Ramus žaidimas"), 504);
        var recovered = Body(await test.Search(1, "Ramus žaidimas"), 200);

        Assert.Equal(5, Titles(recovered).Length);
        Assert.Equal(3, test.OpenAi.Requests.Count);
        Assert.True(await test.Db.Users.AnyAsync(user => user.Id == 1));
    }

    [Fact(DisplayName = "TC-027 Parduotuvės nepasiekiamumas nenutraukia paieškos – nepatikrinti žaidimai praleidžiami")]
    public async Task ParduotuvesSutrikimasNenutraukiaPaieskos()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [1]);
        var available = RelaxingGames(5);
        var unavailable = new WebGameStub(9999, "Nepasiekiamas žaidimas", 500, ExistsInStore: false);
        test.Offer(new AiFilters("relaxing"), [.. available, unavailable]);

        var body = Body(await test.Search(1, "Ramus žaidimas"), 200);

        Assert.DoesNotContain("Nepasiekiamas žaidimas", Titles(body));
        Assert.Equal(5, Titles(body).Length);
    }
}

public sealed class TC034_ApdorojimoBusena
{
    [Fact(DisplayName = "TC-034 Ilgai trunkantis DI apdorojimas baigiamas valdoma klaida su galimybe bandyti dar kartą")]
    public async Task IlgasApdorojimasBaigiamasValdomaKlaida()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [1]);
        test.OpenAi.TimeOut();
        test.Offer(new AiFilters("relaxing"), RelaxingGames(5));

        var timeout = Body(await test.Search(1, "Ramus žaidimas"), 504);
        var retry = Body(await test.Search(1, "Ramus žaidimas"), 200);

        Assert.Contains("Pabandykite dar kartą", timeout.GetProperty("message").GetString());
        Assert.NotEmpty(Titles(retry));
    }

    [Fact(DisplayName = "TC-034 Rekomendacijų užklausoms taikomas pakartotinio siuntimo ribojimas")]
    public void TaikomasPakartotinioSiuntimoRibojimas()
    {
        var method = typeof(Gamify.Api.Controllers.RecommendationsController).GetMethod("Search")!;
        var limit = method.GetCustomAttributes(typeof(Microsoft.AspNetCore.RateLimiting.EnableRateLimitingAttribute), false)
            .Cast<Microsoft.AspNetCore.RateLimiting.EnableRateLimitingAttribute>().Single();

        Assert.Equal("recommendations", limit.PolicyName);
        Assert.Contains("PermitLimit = 12", SourceTree.Read("backend", "Gamify.Api", "Program.cs"));
    }
}
