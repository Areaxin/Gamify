using System.Net;
using Gamify.Api.Tests.Infrastructure;
using Xunit;

namespace Gamify.Api.Tests.TestavimoAtvejai;

public sealed class TC007_Swagger
{
    [Fact(DisplayName = "TC-007 Swagger dokumentacija pasiekiama ir joje pateikiami API metodai")]
    public async Task SwaggerDokumentacijaPasiekiama()
    {
        await using var app = new GamifyApiFactory();
        var client = app.CreateClient();

        var ui = await client.GetAsync("/swagger/index.html");
        var document = await client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, ui.StatusCode);
        Assert.Equal(HttpStatusCode.OK, document.StatusCode);
        var paths = (await document.Json()).GetProperty("paths").EnumerateObject().Select(path => path.Name).ToArray();
        Assert.Contains("/api/auth/register", paths);
        Assert.Contains("/api/auth/login", paths);
        Assert.Contains("/api/profile", paths);
        Assert.Contains("/api/recommendations", paths);
        Assert.Contains("/api/saved-playlists", paths);
        Assert.Contains("/api/profile/query-history", paths);
        Assert.Contains("/api/admin/users", paths);
    }

    [Fact(DisplayName = "TC-007 Swagger aprašo metodų parametrus ir JWT autentifikaciją")]
    public async Task SwaggerAprasoParametrusIrAutentifikacija()
    {
        await using var app = new GamifyApiFactory();

        var document = await (await app.CreateClient().GetAsync("/swagger/v1/swagger.json")).Json();

        var scheme = document.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("bearer", scheme.GetProperty("scheme").GetString());
        var rename = document.GetProperty("paths").GetProperty("/api/saved-playlists/{id}").GetProperty("put");
        Assert.Contains(rename.GetProperty("parameters").EnumerateArray(),
            parameter => parameter.GetProperty("name").GetString() == "id");
        Assert.True(rename.TryGetProperty("requestBody", out _));
    }
}
