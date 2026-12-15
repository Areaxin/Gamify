using System.Net;
using System.Net.Http.Json;
using Gamify.Api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Gamify.Api.Tests.TestavimoAtvejai;

public sealed class TC024_AsmensDuomenuApsauga
{
    [Fact(DisplayName = "TC-024 Asmens duomenys prieinami tik jų savininkui")]
    public async Task DuomenysPrieinamiTikSavininkui()
    {
        await using var app = new GamifyApiFactory();
        var first = await app.SignIn("Pirmas", "pirmas@example.com");
        var second = await app.SignIn("Antras", "antras@example.com");
        var firstId = await app.Database(db => db.Users.Where(user => user.Email == "pirmas@example.com").Select(user => user.Id).SingleAsync());
        await app.Database(async db =>
        {
            db.QueryHistory.Add(new Gamify.Api.Data.QueryHistoryEntry { UserId = firstId, Text = "Privati paieška", CreatedAt = DateTime.UtcNow });
            db.SavedPlaylists.Add(new Gamify.Api.Data.SavedPlaylist { UserId = firstId, Name = "Privatus", CreatedAt = DateTimeOffset.UtcNow });
            return await db.SaveChangesAsync();
        });
        var (historyId, playlistId) = await app.Database(async db => (
            await db.QueryHistory.Select(entry => entry.Id).SingleAsync(),
            await db.SavedPlaylists.Select(playlist => playlist.Id).SingleAsync()));

        Assert.Equal("[]", await second.Client.GetStringAsync("/api/profile/query-history"));
        Assert.Equal("[]", await second.Client.GetStringAsync("/api/saved-playlists"));
        Assert.Equal(HttpStatusCode.NotFound, (await second.Client.GetAsync($"/api/saved-playlists/{playlistId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await second.Client.DeleteAsync($"/api/profile/query-history/{historyId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await second.Client.GetAsync("/api/admin/users")).StatusCode);
        Assert.Contains("Privati paieška", await first.Client.GetStringAsync("/api/profile/query-history"));
    }

    [Fact(DisplayName = "TC-024 Slaptažodis nesaugomas atviru tekstu ir negrąžinamas API atsakymuose")]
    public async Task SlaptazodisNesaugomasAtviruTekstu()
    {
        await using var app = new GamifyApiFactory();
        var user = await app.SignIn();

        var hash = await app.Database(db => db.Users.Select(item => item.PasswordHash).SingleAsync());
        var profile = await user.Client.GetStringAsync("/api/profile");

        Assert.DoesNotContain(ApiTestExtensions.Password, hash);
        Assert.DoesNotContain(hash, profile);
        Assert.DoesNotContain("password", profile, StringComparison.OrdinalIgnoreCase);
    }

    [Fact(DisplayName = "TC-024 Paieškos grupės nariai ieškomi be slaptų duomenų – grąžinamas tik vardas ir el. paštas")]
    public async Task NariuPaieskaGrazinaMinimaliusDuomenis()
    {
        await using var app = new GamifyApiFactory();
        var owner = await app.SignIn("Jonas", "jonas@example.com");
        await app.SignIn("Aistė", "aiste@example.com");

        var found = (await (await owner.Client.GetAsync("/api/groups/users?query=Aist")).Json()).EnumerateArray().Single();

        Assert.Equal(["id", "name", "email"], found.EnumerateObject().Select(property => property.Name));
    }
}

public sealed class TC045_NaudotojuTrinimas
{
    private static async Task<HttpClient> Administrator(GamifyApiFactory app)
    {
        await app.SignIn("Admin", "admin@example.com");
        await app.Database(db => db.Users.Where(user => user.Email == "admin@example.com")
            .ExecuteUpdateAsync(setters => setters.SetProperty(user => user.Role, "Administrator")));
        return app.Authorized(await app.CreateClient().LoginToken("admin@example.com"));
    }

    [Fact(DisplayName = "TC-045 Administratorius peržiūri naudotojus ir ištrina paskyrą su susietais duomenimis")]
    public async Task AdministratoriusIstrinaPaskyra()
    {
        await using var app = new GamifyApiFactory();
        var admin = await Administrator(app);
        var player = await app.SignIn("Žaidėjas", "player@example.com");
        await player.Client.SaveProfile("Žaidėjas", [1], "Vidutinis", new DateOnly(2000, 1, 1));
        var players = (await (await admin.GetAsync("/api/admin/users")).Json()).EnumerateArray().ToArray();
        var playerId = players.Single(user => user.GetProperty("email").GetString() == "player@example.com").GetProperty("id").GetInt32();

        var response = await admin.DeleteAsync($"/api/admin/users/{playerId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(await app.Database(db => db.Users.AnyAsync(user => user.Id == playerId)));
        Assert.False(await app.Database(db => db.UserSessions.AnyAsync(session => session.UserId == playerId)));
        Assert.DoesNotContain("player@example.com", await admin.GetStringAsync("/api/admin/users"));
    }

    [Fact(DisplayName = "TC-045 Ištrynus paskyrą jos sesijos nebegalioja")]
    public async Task IstrynusSesijosNebegalioja()
    {
        await using var app = new GamifyApiFactory();
        var admin = await Administrator(app);
        var player = await app.SignIn("Žaidėjas", "player@example.com");
        var playerId = await app.Database(db => db.Users.Where(user => user.Email == "player@example.com").Select(user => user.Id).SingleAsync());

        await admin.DeleteAsync($"/api/admin/users/{playerId}");

        Assert.Equal(HttpStatusCode.Unauthorized, (await player.Client.GetAsync("/api/profile")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.CreateClient().Login(player.Email, player.Password)).StatusCode);
    }

    [Fact(DisplayName = "TC-045 Audito žurnale įrašas be el. pašto ir slapyvardžio")]
    public async Task AuditoIrasasBeAsmensDuomenu()
    {
        await using var app = new GamifyApiFactory();
        var admin = await Administrator(app);
        await app.SignIn("Žaidėjas", "player@example.com");
        var (adminId, playerId) = await app.Database(async db => (
            await db.Users.Where(user => user.Email == "admin@example.com").Select(user => user.Id).SingleAsync(),
            await db.Users.Where(user => user.Email == "player@example.com").Select(user => user.Id).SingleAsync()));

        await admin.DeleteAsync($"/api/admin/users/{playerId}");

        var audit = await app.Database(db => db.AdminAuditLogs.SingleAsync());
        Assert.Equal(adminId, audit.AdminUserId);
        Assert.Equal(playerId, audit.AccountId);
        Assert.InRange(audit.OccurredAt, DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow);
        Assert.Equal(["Id", "AdminUserId", "OccurredAt", "AccountId"],
            typeof(Gamify.Api.Data.AdminAuditLog).GetProperties().Select(property => property.Name));
    }

    [Fact(DisplayName = "TC-045 Neegzistuojančios paskyros trynimas grąžina HTTP 404")]
    public async Task NeegzistuojanciosPaskyrosTrynimas()
    {
        await using var app = new GamifyApiFactory();
        var admin = await Administrator(app);

        var response = await admin.DeleteAsync("/api/admin/users/99999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(await app.Database(db => db.AdminAuditLogs.ToListAsync()));
    }
}
