using System.Net;
using Gamify.Api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Gamify.Api.Tests.TestavimoAtvejai;

public sealed class TC022_Vaidmenys
{
    [Fact(DisplayName = "TC-022 Paprastas naudotojas negali naudoti administratoriaus funkcijų (HTTP 403)")]
    public async Task NaudotojasNegaliNaudotiAdministravimo()
    {
        await using var app = new GamifyApiFactory();
        var user = await app.SignIn();

        var list = await user.Client.GetAsync("/api/admin/users");
        var delete = await user.Client.DeleteAsync("/api/admin/users/1");
        var profile = await (await user.Client.GetAsync("/api/profile")).Json();

        Assert.Equal(HttpStatusCode.Forbidden, list.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
        Assert.False(profile.GetProperty("isAdmin").GetBoolean());
        Assert.Equal(1, await app.Database(db => db.Users.CountAsync()));
    }

    [Fact(DisplayName = "TC-022 Administratorius gali naudoti administravimo funkcijas")]
    public async Task AdministratoriusGaliNaudotiAdministravima()
    {
        await using var app = new GamifyApiFactory();
        await app.SignIn("Admin", "admin@example.com");
        await app.Database(db => db.Users.Where(user => user.Email == "admin@example.com")
            .ExecuteUpdateAsync(setters => setters.SetProperty(user => user.Role, "Administrator")));
        var admin = app.Authorized(await app.CreateClient().LoginToken("admin@example.com"));

        var list = await admin.GetAsync("/api/admin/users");
        var profile = await (await admin.GetAsync("/api/profile")).Json();

        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        Assert.True(profile.GetProperty("isAdmin").GetBoolean());
    }

    [Fact(DisplayName = "TC-022 Vaidmuo tikrinamas kiekvienai užklausai, todėl atimtos teisės galioja iškart")]
    public async Task AtimtosTeisesGaliojaIskart()
    {
        await using var app = new GamifyApiFactory();
        await app.SignIn("Admin", "admin@example.com");
        await app.Database(db => db.Users.ExecuteUpdateAsync(setters => setters.SetProperty(user => user.Role, "Administrator")));
        var admin = app.Authorized(await app.CreateClient().LoginToken("admin@example.com"));
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/users")).StatusCode);

        await app.Database(db => db.Users.ExecuteUpdateAsync(setters => setters.SetProperty(user => user.Role, "User")));

        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync("/api/admin/users")).StatusCode);
    }
}
