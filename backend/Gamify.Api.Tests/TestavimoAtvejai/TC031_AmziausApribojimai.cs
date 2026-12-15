using Gamify.Api.Controllers;
using Gamify.Api.Data;
using Gamify.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Xunit;
using static Gamify.Api.Tests.Infrastructure.RecommendationTestContext;

namespace Gamify.Api.Tests.TestavimoAtvejai;

public sealed class TC031_AmziausApribojimai
{
    private static DateOnly Age(int years) => AgeRatings.Today.AddYears(-years).AddDays(-10);

    [Fact(DisplayName = "TC-031 1. 15 m. naudotojui nerodomi PEGI 18 ir nežinomo reitingo žaidimai")]
    public async Task NepilnamečiuiNerodomiNetinkamiZaidimai()
    {
        await using var test = await Create();
        await test.AddUser(1, "vaikas", Age(15), [Platform.PcId]);
        test.Offer(new AiFilters("action"),
            new WebGameStub(4001, "PEGI 18 šaudyklė", 999, Pegi: 18, Esrb: 17, Moods: ["action"]),
            new WebGameStub(4002, "PEGI 12 šaudyklė", 999, Pegi: 12, Esrb: 10, Moods: ["action"]),
            new WebGameStub(4003, "Nežinomo reitingo šaudyklė", 999, Pegi: null, Esrb: null, Moods: ["action"]),
            new WebGameStub(4004, "PEGI 3 veiksmo žaidimas", 999, Pegi: 3, Esrb: 0, Moods: ["action"]),
            new WebGameStub(4005, "Steam 18+ žaidimas", 999, Pegi: 12, Esrb: 10, Moods: ["action"], RequiredAge: 18));

        var body = Body(await test.Search(1, "kruvinas šaudyklė"), 200);

        Assert.Equal(["PEGI 12 šaudyklė", "PEGI 3 veiksmo žaidimas"], Titles(body).Order(StringComparer.Ordinal));
        Assert.All(body.GetProperty("games").EnumerateArray(), game => Assert.True(game.GetProperty("pegi").GetInt32() <= 15));
        var input = test.OpenAi.LastSearchInput;
        Assert.Equal(12, input.GetProperty("maxPegi").GetInt32());
        Assert.True(input.GetProperty("requireAgeRating").GetBoolean());
    }

    [Fact(DisplayName = "TC-031 2. Nepilnametis negali išjungti amžiaus filtro pakeisdamas gimimo datą")]
    public async Task AmziausFiltroIsjungtiNegalima()
    {
        await using var test = await Create();
        await test.AddUser(1, "vaikas", Age(15), [Platform.SwitchId]);

        var result = await test.Profile(1).Update(
            new UpdateProfileRequest("vaikas", [Platform.SwitchId], null, new DateOnly(1990, 1, 1), null, null),
            CancellationToken.None);

        Assert.Equal("Išsaugotos gimimo datos pakeisti negalima.", Body(result, 400).GetProperty("message").GetString());
        Assert.Equal(Age(15), test.Db.Users.Single(user => user.Id == 1).BirthDate);
    }

    [Fact(DisplayName = "TC-031 3. Grupėje su 28 m. ir 15 m. nariais taikoma jauniausio nario (15 m.) riba")]
    public async Task GrupejeTaikomaJauniausioNarioRiba()
    {
        await using var test = await Create();
        await test.AddUser(1, "Organizatorius", Age(28), [Platform.PcId]);
        await test.AddUser(2, "Paauglys", Age(15), [Platform.PcId]);
        var group = Assert.IsType<GroupResponse>(Assert.IsType<ObjectResult>(
            await test.Groups(1).Create(new CreateGroupRequest("Draugai"), CancellationToken.None)).Value);
        Assert.IsType<NoContentResult>(await test.Groups(1).AddMember(group.Id, new AddGroupMemberRequest(2), CancellationToken.None));
        test.Offer(new AiFilters("action"),
            new WebGameStub(4101, "PEGI 18 kooperacinis", 999, Pegi: 18, Esrb: 17, Moods: ["action"]),
            new WebGameStub(4102, "PEGI 12 kooperacinis", 999, Pegi: 12, Esrb: 10, Moods: ["action"]));

        var body = Body(await test.Search(1, "Kooperacinis veiksmo žaidimas", forGroup: true, groupId: group.Id), 200);

        Assert.Equal(["PEGI 12 kooperacinis"], Titles(body));
        Assert.Equal(12, test.OpenAi.LastSearchInput.GetProperty("maxPegi").GetInt32());
        Assert.Equal(15, GroupRecommendationProfile.FromMembers(
            test.Db.Users.Where(user => user.Id <= 2).ToList(), 1, AgeRatings.Today).Age);
    }

    [Theory(DisplayName = "TC-031 Amžius paverčiamas leidžiamu PEGI / ESRB reitingu")]
    [InlineData(5, 3, "E")]
    [InlineData(10, 7, "E10+")]
    [InlineData(15, 12, "T")]
    [InlineData(17, 16, "M")]
    [InlineData(28, 18, "AO")]
    public void AmziusPaverciamasReitingu(int age, int pegi, string esrb)
    {
        Assert.Equal(new AgeRatings(pegi, esrb), AgeRatings.ForAge(age));
    }
}
