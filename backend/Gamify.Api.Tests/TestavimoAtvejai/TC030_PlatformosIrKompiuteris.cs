using System.Net;
using Gamify.Api.Data;
using Gamify.Api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;
using static Gamify.Api.Tests.Infrastructure.RecommendationTestContext;

namespace Gamify.Api.Tests.TestavimoAtvejai;

public sealed class TC030_PlatformosIrKompiuteris
{
    [Fact(DisplayName = "TC-030 1. Tuščias platformų sąrašas atmetamas su pranešimu")]
    public async Task TusciasPlatformuSarasasAtmetamas()
    {
        await using var app = new GamifyApiFactory();
        var user = await app.SignIn();

        var response = await user.Client.SaveProfile("Jonas", [], null, null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Pasirinkite bent vieną platformą.", (await response.Json()).GetProperty("message").GetString());
    }

    [Fact(DisplayName = "TC-030 Pasirinkus PC būtina nurodyti PC specifikacijų lygį")]
    public async Task PcLygisPrivalomasPasirinkusPc()
    {
        await using var app = new GamifyApiFactory();
        var user = await app.SignIn();

        var response = await user.Client.SaveProfile("Jonas", [Platform.PcId], null, null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Pasirinkite PC specifikacijų lygį.", (await response.Json()).GetProperty("message").GetString());
    }

    [Fact(DisplayName = "TC-030 2–3. PC ir Switch su lygiu „Vidutinis“ išsaugomi ir užkraunami prisijungus iš naujo")]
    public async Task PlatformosIssaugomosIrUzkraunamos()
    {
        await using var app = new GamifyApiFactory();
        var user = await app.SignIn();

        var saved = await user.Client.SaveProfile("Jonas", [Platform.PcId, Platform.SwitchId], "Vidutinis", null);
        await user.Client.PostAsync("/api/auth/logout", null);
        var again = app.Authorized(await app.CreateClient().LoginToken(user.Email));
        var profile = await (await again.GetAsync("/api/profile")).Json();

        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Equal([Platform.PcId, Platform.SwitchId],
            profile.GetProperty("platformIds").EnumerateArray().Select(item => item.GetInt32()));
        Assert.Equal("Vidutinis", profile.GetProperty("pcLevel").GetString());
    }

    [Fact(DisplayName = "TC-030 Rekomendacijos filtruojamos pagal išsaugotas platformas ir PC lygį")]
    public async Task RekomendacijosFiltruojamosPagalPlatformasIrPcLygi()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [Platform.PcId, Platform.SwitchId], "Vidutinis");
        test.Offer(new AiFilters("relaxing"),
            new WebGameStub(3001, "Lengvas PC žaidimas", 999, MinimumPcLevel: 1),
            new WebGameStub(3002, "Vidutinio PC žaidimas", 1099, MinimumPcLevel: 2),
            new WebGameStub(3003, "Reiklus PC žaidimas", 1199, MinimumPcLevel: 3),
            new WebGameStub(3004, "Xbox žaidimas", 999, StoreUrl: "https://www.xbox.com/lt-LT/games/store/zaidimas/9abcdefghijk"));

        var body = Body(await test.Search(1, "Ramus žaidimas"), 200);

        Assert.Equal(["Lengvas PC žaidimas", "Vidutinio PC žaidimas"], Titles(body));
        var input = test.OpenAi.LastSearchInput;
        Assert.Equal(["PC", "Switch"], input.GetProperty("platforms").EnumerateArray().Select(item => item.GetString()!));
        Assert.Equal(2, input.GetProperty("pcLevel").GetInt32());
    }
}
