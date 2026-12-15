using System.Net;
using Gamify.Api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Gamify.Api.Tests.TestavimoAtvejai;

public sealed class TC028_RegistracijaPrisijungimasAtsijungimas
{
    [Fact(DisplayName = "TC-028 1. Registracija sukuria paskyrą, o DB saugoma bcrypt maiša")]
    public async Task RegistracijaSukuriaPaskyraSuBcryptMaisa()
    {
        await using var app = new GamifyApiFactory();

        var response = await app.CreateClient().Register("Jonas", "jonas@example.com", "Slaptazodis123");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var user = await app.Database(db => db.Users.SingleAsync());
        Assert.Equal("Jonas", user.Name);
        Assert.Equal("jonas@example.com", user.Email);
        Assert.StartsWith("$2", user.PasswordHash);
        Assert.NotEqual("Slaptazodis123", user.PasswordHash);
        Assert.True(BCrypt.Net.BCrypt.Verify("Slaptazodis123", user.PasswordHash));
        Assert.Equal("User", user.Role);
    }

    [Fact(DisplayName = "TC-028 2. Pakartotinė registracija su tuo pačiu el. paštu atmetama")]
    public async Task PakartotineRegistracijaAtmetama()
    {
        await using var app = new GamifyApiFactory();
        var client = app.CreateClient();
        await client.Register("Jonas", "jonas@example.com", "Slaptazodis123");

        var response = await client.Register("Jonas", "JONAS@example.com", "Slaptazodis123");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Šis el. paštas jau naudojamas.", (await response.Json()).GetProperty("message").GetString());
        Assert.Equal(1, await app.Database(db => db.Users.CountAsync()));
    }

    [Fact(DisplayName = "TC-028 3. Septynių simbolių slaptažodis atmetamas ir paskyra nekuriama")]
    public async Task PerTrumpasSlaptazodisAtmetamas()
    {
        await using var app = new GamifyApiFactory();

        var response = await app.CreateClient().Register("Jonas", "jonas@example.com", "abc1234");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Slaptažodis turi būti bent 8 simbolių.", (await response.Json()).GetProperty("message").GetString());
        Assert.Equal(0, await app.Database(db => db.Users.CountAsync()));
    }

    [Fact(DisplayName = "TC-028 4. Prisijungus teisingais duomenimis gaunamas JWT ir pasiekiamas profilis")]
    public async Task PrisijungusGaunamasJwt()
    {
        await using var app = new GamifyApiFactory();
        var client = app.CreateClient();
        await client.Register("Jonas", "jonas@example.com", "Slaptazodis123");

        var token = await client.LoginToken("jonas@example.com", "Slaptazodis123");

        Assert.Equal(3, token.Split('.').Length);
        var profile = await app.Authorized(token).GetAsync("/api/profile");
        Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
        Assert.Equal("Jonas", (await profile.Json()).GetProperty("name").GetString());
    }

    [Fact(DisplayName = "TC-028 5. Prisijungus neteisingu slaptažodžiu rodoma „Neteisingi duomenys“")]
    public async Task NeteisingasSlaptazodisAtmetamas()
    {
        await using var app = new GamifyApiFactory();
        var client = app.CreateClient();
        await client.Register("Jonas", "jonas@example.com", "Slaptazodis123");

        var response = await client.Login("jonas@example.com", "Neteisingas123");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Neteisingi duomenys", (await response.Json()).GetProperty("message").GetString());
    }

    [Fact(DisplayName = "TC-028 6. Atsijungus sesija nutraukiama ir profilis nebepasiekiamas")]
    public async Task AtsijungusSesijaNutraukiama()
    {
        await using var app = new GamifyApiFactory();
        var user = await app.SignIn();

        var logout = await user.Client.PostAsync("/api/auth/logout", null);
        var profile = await user.Client.GetAsync("/api/profile");

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, profile.StatusCode);
        Assert.Equal(0, await app.Database(db => db.UserSessions.CountAsync()));
    }
}
