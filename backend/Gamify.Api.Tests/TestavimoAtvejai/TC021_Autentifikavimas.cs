using System.IdentityModel.Tokens.Jwt;
using System.Net;
using Gamify.Api.Tests.Infrastructure;
using Xunit;

namespace Gamify.Api.Tests.TestavimoAtvejai;

public sealed class TC021_Autentifikavimas
{
    [Fact(DisplayName = "TC-021 Teisingi prisijungimo duomenys suteikia prieigą (JWT su sesijos identifikatoriumi)")]
    public async Task TeisingiDuomenysSuteikiaPrieiga()
    {
        await using var app = new GamifyApiFactory();
        var client = app.CreateClient();
        await client.Register("Jonas", "jonas@example.com", ApiTestExtensions.Password);

        var response = await client.Login("  JONAS@example.com ", ApiTestExtensions.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Json();
        var token = new JwtSecurityTokenHandler().ReadJwtToken(body.GetProperty("token").GetString());
        Assert.Equal("Gamify", token.Issuer);
        Assert.Contains("Gamify.Api", token.Audiences);
        Assert.False(string.IsNullOrWhiteSpace(token.Id));
        Assert.InRange(body.GetProperty("expiresAt").GetDateTime().ToUniversalTime(),
            DateTime.UtcNow.AddHours(7.9), DateTime.UtcNow.AddHours(8.1));
        Assert.Equal(HttpStatusCode.OK,
            (await app.Authorized(body.GetProperty("token").GetString()!).GetAsync("/api/profile")).StatusCode);
    }

    [Theory(DisplayName = "TC-021 Neteisingi prisijungimo duomenys atmetami vienodu pranešimu")]
    [InlineData("jonas@example.com", "Neteisingas123")]
    [InlineData("nera@example.com", "Slaptazodis123")]
    [InlineData("ne-el-pastas", "Slaptazodis123")]
    [InlineData("jonas@example.com", "")]
    public async Task NeteisingiDuomenysAtmetami(string email, string password)
    {
        await using var app = new GamifyApiFactory();
        var client = app.CreateClient();
        await client.Register("Jonas", "jonas@example.com", ApiTestExtensions.Password);

        var response = await client.Login(email, password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Neteisingi duomenys", (await response.Json()).GetProperty("message").GetString());
    }
}
