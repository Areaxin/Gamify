using System.Net;
using System.Net.Http.Json;
using System.Text;
using Gamify.Api.Tests.Infrastructure;
using Xunit;

namespace Gamify.Api.Tests.TestavimoAtvejai;

public sealed class TC004_RestJson
{
    [Fact(DisplayName = "TC-004 API atsakymai perduodami JSON formatu")]
    public async Task AtsakymaiPerduodamiJsonFormatu()
    {
        await using var app = new GamifyApiFactory();
        var anonymous = app.CreateClient();
        await anonymous.Register("Jonas", "jonas@example.com", ApiTestExtensions.Password);

        var login = await anonymous.Login("jonas@example.com", ApiTestExtensions.Password);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal("application/json", login.Content.Headers.ContentType?.MediaType);
        var body = await login.Json();
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("token").GetString()));
        Assert.True(body.TryGetProperty("expiresAt", out _));

        var health = await anonymous.GetAsync("/health");
        Assert.Equal("application/json", health.Content.Headers.ContentType?.MediaType);
        Assert.Equal("ok", (await health.Json()).GetProperty("status").GetString());
    }

    [Fact(DisplayName = "TC-004 API naudoja REST principus: HTTP metodai ir būsenos kodai atitinka veiksmą")]
    public async Task ApiNaudojaRestPrincipus()
    {
        await using var app = new GamifyApiFactory();
        var anonymous = app.CreateClient();

        var created = await anonymous.Register("Jonas", "jonas@example.com", ApiTestExtensions.Password);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var user = app.Authorized(await anonymous.LoginToken("jonas@example.com"));
        Assert.Equal(HttpStatusCode.OK, (await user.GetAsync("/api/profile")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await user.SaveProfile("Jonas", [1], "Vidutinis", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await user.DeleteAsync("/api/saved-playlists/999")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await user.PostAsync("/api/auth/logout", null)).StatusCode);
    }

    [Fact(DisplayName = "TC-004 Netinkamas JSON užklausos kūnas atmetamas su HTTP 400")]
    public async Task NetinkamasJsonAtmetamas()
    {
        await using var app = new GamifyApiFactory();
        var anonymous = app.CreateClient();

        var response = await anonymous.PostAsync("/api/auth/register",
            new StringContent("{ ne json", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("json", response.Content.Headers.ContentType?.MediaType);
    }
}
