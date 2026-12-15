using System.Net;
using System.Net.Http.Headers;
using Gamify.Api.Tests.Infrastructure;
using Xunit;

namespace Gamify.Api.Tests.TestavimoAtvejai;

public sealed class TC014_NeautorizuotaPrieiga
{
    public static TheoryData<string, string> ApsaugotiMetodai => new()
    {
        { "GET", "/api/profile" },
        { "PUT", "/api/profile" },
        { "GET", "/api/profile/options" },
        { "GET", "/api/profile/query-history" },
        { "GET", "/api/query-templates" },
        { "POST", "/api/recommendations" },
        { "GET", "/api/saved-playlists" },
        { "DELETE", "/api/saved-playlists/1" },
        { "GET", "/api/groups" },
        { "POST", "/api/store-clicks" },
        { "GET", "/api/admin/users" },
        { "POST", "/api/auth/logout" }
    };

    [Theory(DisplayName = "TC-014 Apsaugoti API metodai be prisijungimo grąžina HTTP 401")]
    [MemberData(nameof(ApsaugotiMetodai))]
    public async Task BePrisijungimoGrazinama401(string method, string path)
    {
        await using var app = new GamifyApiFactory();

        var response = await app.CreateClient().SendAsync(Request(method, path));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory(DisplayName = "TC-014 Suklastotas arba pasibaigęs žetonas atmetamas")]
    [InlineData("ne-jwt")]
    [InlineData("eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxIiwianRpIjoiMDAwMDAwMDAtMDAwMC0wMDAwLTAwMDAtMDAwMDAwMDAwMDAwIn0.c2lnbmF0dXJl")]
    public async Task SuklastotasZetonasAtmetamas(string token)
    {
        await using var app = new GamifyApiFactory();
        var request = Request("GET", "/api/profile");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await app.CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact(DisplayName = "TC-014 Viešai pasiekiami tik registracijos, prisijungimo ir būsenos metodai")]
    public async Task ViesiMetodaiPasiekiami()
    {
        await using var app = new GamifyApiFactory();
        var client = app.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.Register("Jonas", "jonas@example.com", ApiTestExtensions.Password)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.Login("jonas@example.com", ApiTestExtensions.Password)).StatusCode);
    }

    private static HttpRequestMessage Request(string method, string path) => new(new HttpMethod(method), path)
    {
        Content = method is "POST" or "PUT" ? JsonContent("{}") : null
    };

    private static StringContent JsonContent(string json) => new(json, System.Text.Encoding.UTF8, "application/json");
}
