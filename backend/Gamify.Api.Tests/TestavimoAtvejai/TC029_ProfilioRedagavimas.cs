using System.Net;
using System.Net.Http.Json;
using Gamify.Api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Gamify.Api.Tests.TestavimoAtvejai;

public sealed class TC029_ProfilioRedagavimas
{
    [Fact(DisplayName = "TC-029 1–2, 5. Pakeistas vardas išsaugomas ir rodomas iš naujo atidarius profilį")]
    public async Task PakeistasVardasIssaugomas()
    {
        await using var app = new GamifyApiFactory();
        var user = await app.SignIn("demo", "demo@example.com");

        var update = await user.Client.SaveProfile("Demo Naujas", [1], "Vidutinis", null);
        var reopened = await (await user.Client.GetAsync("/api/profile")).Json();

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.Equal("Demo Naujas", reopened.GetProperty("name").GetString());
        Assert.Equal("demo@example.com", reopened.GetProperty("email").GetString());
    }

    [Theory(DisplayName = "TC-029 3–4. Tuščias arba per ilgas vardas atmetamas ir įrašas nekeičiamas")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(151)]
    public async Task NetinkamasVardasAtmetamas(object name)
    {
        await using var app = new GamifyApiFactory();
        var user = await app.SignIn("demo", "demo@example.com");
        var value = name is int length ? new string('a', length) : (string)name;

        var response = await user.Client.SaveProfile(value, [1], "Vidutinis", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Įveskite vardą (iki 80 simbolių).", (await response.Json()).GetProperty("message").GetString());
        Assert.Equal("demo", await app.Database(db => db.Users.Select(item => item.Name).SingleAsync()));
    }

    [Fact(DisplayName = "TC-029 6. Naudotojas per API gali keisti tik savo profilį")]
    public async Task GalimaKeistiTikSavoProfili()
    {
        await using var app = new GamifyApiFactory();
        var first = await app.SignIn("Pirmas", "pirmas@example.com");
        var second = await app.SignIn("Antras", "antras@example.com");

        await second.Client.SaveProfile("Antras pakeistas", [4], null, null);

        var firstProfile = await (await first.Client.GetAsync("/api/profile")).Json();
        Assert.Equal("Pirmas", firstProfile.GetProperty("name").GetString());
        Assert.Equal("pirmas@example.com", firstProfile.GetProperty("email").GetString());
        var otherProfile = await second.Client.PutAsJsonAsync("/api/profile/1", new { name = "Įsilaužėlis" });
        Assert.Contains(otherProfile.StatusCode, new[] { HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed });
        Assert.Equal("Pirmas", await app.Database(db => db.Users.Where(item => item.Email == "pirmas@example.com")
            .Select(item => item.Name).SingleAsync()));
    }
}
