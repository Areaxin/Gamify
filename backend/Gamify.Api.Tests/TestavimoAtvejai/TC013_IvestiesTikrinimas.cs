using System.Net;
using System.Net.Http.Json;
using Gamify.Api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Gamify.Api.Tests.TestavimoAtvejai;

public sealed class TC013_IvestiesTikrinimas
{
    [Theory(DisplayName = "TC-013 Netinkami registracijos duomenys atmetami ir neišsaugomi")]
    [InlineData("", "jonas@example.com", "Slaptazodis123", "Įveskite vardą (iki 80 simbolių).")]
    [InlineData("Jonas", "ne-el-pastas", "Slaptazodis123", "Įveskite galiojantį el. pašto adresą (iki 254 simbolių).")]
    [InlineData("Jonas", "", "Slaptazodis123", "Įveskite galiojantį el. pašto adresą (iki 254 simbolių).")]
    [InlineData("Jonas", "jonas@example.com", "", "Slaptažodis turi būti bent 8 simbolių.")]
    [InlineData("Jonas", "jonas@example.com", "ąčęėįšųūžąčęėįšųūžąčęėįšųūžąčęėįšųūžx", "Slaptažodis negali viršyti 72 baitų ar turėti nulinio simbolio.")]
    public async Task NetinkamiRegistracijosDuomenysAtmetami(string name, string email, string password, string message)
    {
        await using var app = new GamifyApiFactory();

        var response = await app.CreateClient().Register(name, email, password);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(message, (await response.Json()).GetProperty("message").GetString());
        Assert.Equal(0, await app.Database(db => db.Users.CountAsync()));
    }

    [Theory(DisplayName = "TC-013 Netinkami profilio duomenys atmetami, o profilis nepakeičiamas")]
    [InlineData(-1.0, null, 4, "Pageidaujamas biudžetas turi būti nuo 0 iki 1000 € (iki 2 skaitmenų po kablelio).")]
    [InlineData(1000.01, null, 4, "Pageidaujamas biudžetas turi būti nuo 0 iki 1000 € (iki 2 skaitmenų po kablelio).")]
    [InlineData(10.555, null, 4, "Pageidaujamas biudžetas turi būti nuo 0 iki 1000 € (iki 2 skaitmenų po kablelio).")]
    [InlineData(null, "Expert", 4, "Pasirinkite galiojantį patirties lygį.")]
    [InlineData(null, "2", 4, "Pasirinkite galiojantį patirties lygį.")]
    [InlineData(null, null, 99, "Pasirinkta nežinoma platforma.")]
    public async Task NetinkamiProfilioDuomenysAtmetami(double? budget, string? experience, int platformId, string message)
    {
        await using var app = new GamifyApiFactory();
        var user = await app.SignIn();

        var response = await user.Client.SaveProfile("Pakeistas", [platformId], null, null,
            budget is null ? null : (decimal)budget.Value, experience);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(message, (await response.Json()).GetProperty("message").GetString());
        Assert.Equal("Jonas", await app.Database(db => db.Users.Select(item => item.Name).SingleAsync()));
    }

    [Fact(DisplayName = "TC-013 Ateities gimimo data atmetama")]
    public async Task AteitiesGimimoDataAtmetama()
    {
        await using var app = new GamifyApiFactory();
        var user = await app.SignIn();

        var response = await user.Client.SaveProfile("Jonas", [4], null, DateOnly.FromDateTime(DateTime.UtcNow).AddDays(2));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Įveskite galiojančią gimimo datą.", (await response.Json()).GetProperty("message").GetString());
    }

    [Theory(DisplayName = "TC-013 Netinkama rekomendacijų užklausa ir filtrai atmetami prieš kreipiantis į DI")]
    [InlineData("", null, null, "Aprašykite, kokio žaidimo ieškote.")]
    [InlineData("Ramus žaidimas", 0, null, "Žaidėjų skaičius turi būti nuo 1 iki 8.")]
    [InlineData("Ramus žaidimas", null, -5.0, "Didžiausia kaina negali būti neigiama.")]
    public async Task NetinkamaRekomendacijuUzklausaAtmetama(string text, int? players, double? price, string message)
    {
        await using var app = new GamifyApiFactory();
        var user = await app.SignIn();

        var response = await user.Client.PostAsJsonAsync("/api/recommendations", new
        {
            text,
            forGroup = false,
            filters = new { maxPriceEur = price, playerCount = players, platformIds = (int[]?)null, experience = (string?)null }
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(message, (await response.Json()).GetProperty("message").GetString());
        Assert.Empty(app.OpenAi.Requests);
    }
}
