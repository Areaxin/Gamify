using Gamify.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;
using static Gamify.Api.Tests.Infrastructure.RecommendationTestContext;

namespace Gamify.Api.Tests.TestavimoAtvejai;

public sealed class TC035_PaieskuIstorija
{
    [Fact(DisplayName = "TC-035 Atliktos paieškos išsaugomos ir rodomos nuo naujausios iki seniausios")]
    public async Task IstorijaRodomaNuoNaujausios()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [1]);
        foreach (var _ in Enumerable.Range(0, 3))
            test.Offer(new AiFilters("relaxing"), RelaxingGames(5));

        await test.Search(1, "Pirma paieška");
        await Task.Delay(20);
        await test.Search(1, "Antra paieška");
        await Task.Delay(20);
        await test.Search(1, "Trečia paieška");

        var history = Body(await test.History(1).Get(CancellationToken.None), 200).EnumerateArray()
            .Select(entry => entry.GetProperty("text").GetString()!).ToArray();
        Assert.Equal(["Trečia paieška", "Antra paieška", "Pirma paieška"], history);
    }

    [Fact(DisplayName = "TC-035 Pakartota paieška atkuriama istorijos viršuje be dublikato")]
    public async Task PakartotaPaieskaBeDublikato()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [1]);
        foreach (var _ in Enumerable.Range(0, 3))
            test.Offer(new AiFilters("relaxing"), RelaxingGames(5));

        await test.Search(1, "Pirma paieška");
        await Task.Delay(20);
        await test.Search(1, "Antra paieška");
        await Task.Delay(20);
        await test.Search(1, "Pirma paieška");

        var history = Body(await test.History(1).Get(CancellationToken.None), 200).EnumerateArray()
            .Select(entry => entry.GetProperty("text").GetString()!).ToArray();
        Assert.Equal(["Pirma paieška", "Antra paieška"], history);
    }

    [Fact(DisplayName = "TC-035 Naudotojas gali ištrinti savo įrašą, o kiti naudotojai jo nemato ir negali ištrinti")]
    public async Task IrasaGaliValdytiTikSavininkas()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [1]);
        await test.AddUser(2, "Ona", new DateOnly(1995, 1, 1), [1]);
        test.Offer(new AiFilters("relaxing"), RelaxingGames(5));
        await test.Search(1, "Privati paieška");
        var entryId = await test.Db.QueryHistory.Where(entry => entry.UserId == 1).Select(entry => entry.Id).SingleAsync();

        Assert.Empty(Body(await test.History(2).Get(CancellationToken.None), 200).EnumerateArray());
        Assert.IsType<NotFoundResult>(await test.History(2).Delete(entryId, CancellationToken.None));
        Assert.True(await test.Db.QueryHistory.AnyAsync(entry => entry.Id == entryId));

        Assert.IsType<NoContentResult>(await test.History(1).Delete(entryId, CancellationToken.None));
        Assert.Empty(Body(await test.History(1).Get(CancellationToken.None), 200).EnumerateArray());
    }
}
