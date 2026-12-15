using Gamify.Api.Controllers;
using Gamify.Api.Data;
using Gamify.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;
using static Gamify.Api.Tests.Infrastructure.RecommendationTestContext;

namespace Gamify.Api.Tests.TestavimoAtvejai;

public static class PlaylistFixture
{
    public static SavedPlaylistGame[] Games(int count) => Enumerable.Range(1, count)
        .Select(id => new SavedPlaylistGame(id, $"Žaidimas {id}", null, 1000 + id, ["PC"], 100 - id, "Atitinka „rami“ nuotaiką.",
            4, 3, "E", null, "Steam", null, 1))
        .ToArray();

    public static async Task<SavedPlaylistResponse> Create(RecommendationTestContext test, int userId, string name, int games)
    {
        var token = test.Tickets.Create(userId, Games(games));
        var result = await test.Playlists(userId).Create(new SavePlaylistRequest(name, token), CancellationToken.None);
        return Assert.IsType<SavedPlaylistResponse>(Assert.IsType<CreatedAtActionResult>(result).Value);
    }

    public static async Task<SavedPlaylistResponse> Open(RecommendationTestContext test, int userId, int playlistId) =>
        Assert.IsType<SavedPlaylistResponse>(Assert.IsType<OkObjectResult>(
            await test.Playlists(userId).Get(playlistId, CancellationToken.None)).Value);
}

public sealed class TC037_ZaidimoPasalinimas
{
    [Fact(DisplayName = "TC-037 1–2. Pašalintas žaidimas neberodomas iš naujo atidarius išsaugotą sąrašą")]
    public async Task PasalintasZaidimasNeberodomas()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [Platform.PcId]);
        var playlist = await PlaylistFixture.Create(test, 1, "Savaitgaliui", 8);

        var result = await test.Playlists(1).RemoveGame(playlist.Id, 3, CancellationToken.None);
        var reopened = await PlaylistFixture.Open(test, 1, playlist.Id);

        Assert.IsType<NoContentResult>(result);
        Assert.Equal(7, reopened.Games.Length);
        Assert.DoesNotContain(reopened.Games, game => game.Id == 3);
    }

    [Fact(DisplayName = "TC-037 3. Pakartotinai šalinant jau pašalintą žaidimą jis negrąžinamas (HTTP 404)")]
    public async Task PasalintasZaidimasNegrazinamas()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [Platform.PcId]);
        var playlist = await PlaylistFixture.Create(test, 1, "Savaitgaliui", 8);
        await test.Playlists(1).RemoveGame(playlist.Id, 3, CancellationToken.None);

        var again = await test.Playlists(1).RemoveGame(playlist.Id, 3, CancellationToken.None);

        Assert.IsType<NotFoundResult>(again);
        Assert.Equal(7, (await PlaylistFixture.Open(test, 1, playlist.Id)).Games.Length);
    }

    [Fact(DisplayName = "TC-037 Kito naudotojo sąrašo žaidimų šalinti negalima")]
    public async Task KitoNaudotojoSarasoSalintiNegalima()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [Platform.PcId]);
        await test.AddUser(2, "Ona", new DateOnly(1995, 1, 1), [Platform.PcId]);
        var playlist = await PlaylistFixture.Create(test, 1, "Savaitgaliui", 8);

        Assert.IsType<NotFoundResult>(await test.Playlists(2).RemoveGame(playlist.Id, 1, CancellationToken.None));
        Assert.Equal(8, (await PlaylistFixture.Open(test, 1, playlist.Id)).Games.Length);
    }
}

public sealed class TC038_SarasuValdymas
{
    [Fact(DisplayName = "TC-038 Sąrašas sukuriamas, atidaromas, pervadinamas ir ištrinamas")]
    public async Task SarasoGyvavimoCiklas()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [Platform.PcId]);

        var created = await PlaylistFixture.Create(test, 1, "  Savaitgaliui  ", 5);
        Assert.Equal("Savaitgaliui", created.Name);

        var list = Assert.IsType<List<SavedPlaylistSummary>>(
            Assert.IsType<OkObjectResult>(await test.Playlists(1).List(CancellationToken.None)).Value);
        Assert.Equal(created.Id, Assert.Single(list).Id);

        var opened = await PlaylistFixture.Open(test, 1, created.Id);
        Assert.Equal(5, opened.Games.Length);

        var renamed = Assert.IsType<SavedPlaylistSummary>(Assert.IsType<OkObjectResult>(
            await test.Playlists(1).Rename(created.Id, new RenamePlaylistRequest("Vakarui"), CancellationToken.None)).Value);
        Assert.Equal("Vakarui", renamed.Name);
        Assert.Equal("Vakarui", (await PlaylistFixture.Open(test, 1, created.Id)).Name);

        Assert.IsType<NoContentResult>(await test.Playlists(1).Delete(created.Id, CancellationToken.None));
        Assert.IsType<NotFoundResult>(await test.Playlists(1).Get(created.Id, CancellationToken.None));
        Assert.Empty(Assert.IsType<List<SavedPlaylistSummary>>(
            Assert.IsType<OkObjectResult>(await test.Playlists(1).List(CancellationToken.None)).Value));
    }

    [Theory(DisplayName = "TC-038 Netinkamas sąrašo pavadinimas atmetamas")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task NetinkamasPavadinimasAtmetamas(string? name)
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [Platform.PcId]);

        var result = await test.Playlists(1).Create(
            new SavePlaylistRequest(name, test.Tickets.Create(1, PlaylistFixture.Games(3))), CancellationToken.None);

        Assert.Equal("Įveskite grojaraščio pavadinimą (iki 100 simbolių).", Body(result, 400).GetProperty("message").GetString());
        Assert.Empty(test.Db.SavedPlaylists);
    }

    [Fact(DisplayName = "TC-038 101 simbolio pavadinimas atmetamas, 100 simbolių – priimamas")]
    public async Task PavadinimoIlgioRiba()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [Platform.PcId]);

        var tooLong = await test.Playlists(1).Create(
            new SavePlaylistRequest(new string('a', 101), test.Tickets.Create(1, PlaylistFixture.Games(3))), CancellationToken.None);
        var maximum = await PlaylistFixture.Create(test, 1, new string('a', 100), 3);

        Body(tooLong, 400);
        Assert.Equal(100, maximum.Name.Length);
    }

    [Fact(DisplayName = "TC-038 Sąrašas pasiekiamas tik savininkui")]
    public async Task SarasasPasiekiamasTikSavininkui()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [Platform.PcId]);
        await test.AddUser(2, "Ona", new DateOnly(1995, 1, 1), [Platform.PcId]);
        var playlist = await PlaylistFixture.Create(test, 1, "Privatus", 3);

        Assert.Empty(Assert.IsType<List<SavedPlaylistSummary>>(
            Assert.IsType<OkObjectResult>(await test.Playlists(2).List(CancellationToken.None)).Value));
        Assert.IsType<NotFoundResult>(await test.Playlists(2).Get(playlist.Id, CancellationToken.None));
        Assert.IsType<NotFoundResult>(await test.Playlists(2).Rename(playlist.Id, new RenamePlaylistRequest("Pavogtas"), CancellationToken.None));
        Assert.IsType<NotFoundResult>(await test.Playlists(2).Delete(playlist.Id, CancellationToken.None));
        Assert.Equal("Privatus", await test.Db.SavedPlaylists.Select(item => item.Name).SingleAsync());
    }

    [Fact(DisplayName = "TC-038 Kito naudotojo paieškos rezultatų išsaugoti negalima")]
    public async Task SvetimuRezultatuIssaugotiNegalima()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [Platform.PcId]);
        await test.AddUser(2, "Ona", new DateOnly(1995, 1, 1), [Platform.PcId]);

        var result = await test.Playlists(2).Create(
            new SavePlaylistRequest("Svetimas", test.Tickets.Create(1, PlaylistFixture.Games(3))), CancellationToken.None);

        Assert.Equal("Paieškos rezultatai nebegalioja. Ieškokite dar kartą.", Body(result, 400).GetProperty("message").GetString());
    }

    [Fact(DisplayName = "TC-038 Paieškos rezultatai išsaugomi su paieškos grąžintu žetonu")]
    public async Task PaieskosRezultataiIssaugomi()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [Platform.PcId]);
        test.Offer(new AiFilters("relaxing"), RelaxingGames(5));
        var search = Body(await test.Search(1, "Ramus žaidimas"), 200);

        var result = await test.Playlists(1).Create(
            new SavePlaylistRequest("Iš paieškos", search.GetProperty("recommendationToken").GetString()), CancellationToken.None);

        var saved = Assert.IsType<SavedPlaylistResponse>(Assert.IsType<CreatedAtActionResult>(result).Value);
        Assert.Equal(Titles(search), saved.Games.Select(game => game.Title));
    }
}
