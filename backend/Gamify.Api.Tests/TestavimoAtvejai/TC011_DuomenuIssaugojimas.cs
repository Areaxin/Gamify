using System.Net;
using Gamify.Api.Tests.Infrastructure;
using Xunit;

namespace Gamify.Api.Tests.TestavimoAtvejai;

public sealed class TC011_DuomenuIssaugojimas
{
    [Fact(DisplayName = "TC-011 Išsaugoti naudotojo duomenys pasiekiami po atsijungimo ir pakartotinio prisijungimo")]
    public async Task DuomenysIssilaikoTarpPrisijungimu()
    {
        await using var app = new GamifyApiFactory();
        var user = await app.SignIn();
        await user.Client.SaveProfile("Jonas", [1, 2], "Aukštas", new DateOnly(1998, 5, 20), 25.50m, "Intermediate");

        Assert.Equal(HttpStatusCode.NoContent, (await user.Client.PostAsync("/api/auth/logout", null)).StatusCode);
        var again = app.Authorized(await app.CreateClient().LoginToken(user.Email));
        var profile = await (await again.GetAsync("/api/profile")).Json();

        Assert.Equal("Jonas", profile.GetProperty("name").GetString());
        Assert.Equal([1, 2], profile.GetProperty("platformIds").EnumerateArray().Select(item => item.GetInt32()));
        Assert.Equal("Aukštas", profile.GetProperty("pcLevel").GetString());
        Assert.Equal("1998-05-20", profile.GetProperty("birthDate").GetString());
        Assert.Equal(25.50m, profile.GetProperty("preferredBudgetEur").GetDecimal());
        Assert.Equal("Intermediate", profile.GetProperty("preferredExperience").GetString());
    }
}
