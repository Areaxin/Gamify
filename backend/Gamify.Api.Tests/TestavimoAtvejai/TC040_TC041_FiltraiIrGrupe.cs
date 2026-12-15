using Gamify.Api.Controllers;
using Gamify.Api.Data;
using Gamify.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;
using static Gamify.Api.Tests.Infrastructure.RecommendationTestContext;

namespace Gamify.Api.Tests.TestavimoAtvejai;

public sealed class TC040_Filtrai
{
    [Theory(DisplayName = "TC-040 2. Žaidėjų skaičiaus ribinės reikšmės: 0 ir 9 atmetamos, 1 ir 8 priimamos")]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(8, true)]
    [InlineData(9, false)]
    public void ZaidejuSkaiciausRibinesReiksmes(int players, bool valid)
    {
        var error = new RecommendationFilters(null, players, null, null).Validate();

        if (valid)
            Assert.Null(error);
        else
            Assert.Equal("Žaidėjų skaičius turi būti nuo 1 iki 8.", error);
    }

    [Theory(DisplayName = "TC-040 Kainos ir patirties filtrų ribinės reikšmės")]
    [InlineData(-0.01, "Didžiausia kaina negali būti neigiama.")]
    [InlineData(1000.01, "Didžiausia kaina negali viršyti 1000 €.")]
    [InlineData(9.999, "Kainą nurodykite ne daugiau kaip dviejų skaitmenų po kablelio tikslumu.")]
    [InlineData(0.0, null)]
    [InlineData(1000.0, null)]
    public void KainosRibinesReiksmes(double price, string? message)
    {
        Assert.Equal(message, new RecommendationFilters((decimal)price, null, null, null).Validate());
        Assert.Equal("Pasirinktas nežinomas patirties lygis.", new RecommendationFilters(null, null, null, "Expert").Validate());
        Assert.Null(new RecommendationFilters(null, null, null, "beginner").Validate());
    }

    [Fact(DisplayName = "TC-040 1. Filtras 10 € turi pirmenybę prieš tekste nurodytą „iki 50 €“")]
    public async Task FiltrasTuriPirmenybePriesTeksta()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [Platform.PcId]);
        test.Offer(new AiFilters("relaxing", 5000),
            new WebGameStub(7001, "Iki 10 €", 999),
            new WebGameStub(7002, "Tiksliai 10 €", 1000),
            new WebGameStub(7003, "Už 15 €", 1500),
            new WebGameStub(7004, "Už 45 €", 4500));

        var body = Body(await test.Search(1, "Ramus žaidimas iki 50 €", new RecommendationFilters(10m, null, null, null)), 200);

        Assert.Equal(["Iki 10 €", "Tiksliai 10 €"], Titles(body));
        Assert.All(body.GetProperty("games").EnumerateArray(), game => Assert.True(game.GetProperty("priceCents").GetInt32() <= 1000));
        Assert.Equal(1000, test.OpenAi.LastSearchInput.GetProperty("filters").GetProperty("maxBudgetCents").GetInt32());
    }

    [Fact(DisplayName = "TC-040 Žaidėjų skaičiaus, platformos ir patirties filtrai taikomi kaip privalomi apribojimai")]
    public async Task VisiFiltraiTaikomi()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [Platform.PcId, Platform.SwitchId]);
        test.Offer(new AiFilters("relaxing", null, 1, "experienced"),
            new WebGameStub(7101, "Keturiems žaidėjams", 999, MaxPlayers: 4),
            new WebGameStub(7102, "Dviem žaidėjams", 999, MaxPlayers: 2));

        var body = Body(await test.Search(1, "Ramus žaidimas vienam",
            new RecommendationFilters(null, 4, [Platform.PcId], "Beginner")), 200);

        Assert.Equal(["Keturiems žaidėjams"], Titles(body));
        var input = test.OpenAi.LastSearchInput;
        Assert.Equal(["PC"], input.GetProperty("platforms").EnumerateArray().Select(item => item.GetString()!));
        Assert.Equal(4, input.GetProperty("minimumPlayers").GetInt32());
        Assert.Equal(4, input.GetProperty("filters").GetProperty("playerCount").GetInt32());
        Assert.Equal("beginner", input.GetProperty("filters").GetProperty("experience").GetString());
    }

    [Fact(DisplayName = "TC-040 Netinkamas filtras atmetamas su HTTP 400 nekviečiant DI")]
    public async Task NetinkamasFiltrasAtmetamas()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [Platform.PcId]);

        var body = Body(await test.Search(1, "Ramus žaidimas", new RecommendationFilters(null, 9, null, null)), 400);

        Assert.Equal("Žaidėjų skaičius turi būti nuo 1 iki 8.", body.GetProperty("message").GetString());
        Assert.Empty(test.OpenAi.Requests);
    }
}

public sealed class TC041_ZaidejuGrupe
{
    private static async Task<GroupResponse> CreateGroup(RecommendationTestContext test, int ownerId, params int[] memberIds)
    {
        var created = Assert.IsType<ObjectResult>(await test.Groups(ownerId).Create(new CreateGroupRequest("Draugai"), CancellationToken.None));
        var group = Assert.IsType<GroupResponse>(created.Value);
        foreach (var memberId in memberIds)
            Assert.IsType<NoContentResult>(await test.Groups(ownerId).AddMember(group.Id, new AddGroupMemberRequest(memberId), CancellationToken.None));
        return group;
    }

    [Fact(DisplayName = "TC-041 1. Taikomas mažiausias biudžetas (20 €), bendra platforma (PC) ir jauniausio nario riba")]
    public async Task TaikomiVisuNariuApribojimai()
    {
        await using var test = await Create();
        await test.AddUser(1, "Organizatorius", new DateOnly(1990, 1, 1), [Platform.PcId, Platform.SwitchId], "Aukštas", 3000);
        await test.AddUser(2, "Narys", new DateOnly(1995, 1, 1), [Platform.PcId], "Vidutinis", 2000);
        await test.AddUser(3, "Paauglys", AgeRatings.Today.AddYears(-15).AddDays(-10), [Platform.PcId], "Aukštas");
        var group = await CreateGroup(test, 1, 2, 3);
        test.Offer(new AiFilters("relaxing"),
            new WebGameStub(8001, "Tinka visiems", 1500, Pegi: 12, Esrb: 10, MinimumPcLevel: 2),
            new WebGameStub(8002, "Per brangus nariui", 2500, Pegi: 12, Esrb: 10, MinimumPcLevel: 1),
            new WebGameStub(8003, "Per reiklus kompiuteriui", 1000, Pegi: 12, Esrb: 10, MinimumPcLevel: 3),
            new WebGameStub(8004, "Netinka paaugliui", 1000, Pegi: 18, Esrb: 17, MinimumPcLevel: 1));

        var body = Body(await test.Search(1, "Žaidimas grupei", forGroup: true, groupId: group.Id), 200);

        Assert.Equal(["Tinka visiems"], Titles(body));
        var input = test.OpenAi.LastSearchInput;
        Assert.Equal(["PC"], input.GetProperty("platforms").EnumerateArray().Select(item => item.GetString()!));
        Assert.Equal(2, input.GetProperty("pcLevel").GetInt32());
        Assert.Equal(12, input.GetProperty("maxPegi").GetInt32());
        Assert.Equal(3, input.GetProperty("minimumPlayers").GetInt32());
    }

    [Fact(DisplayName = "TC-041 Grupės organizatorius įtraukiamas automatiškai")]
    public async Task OrganizatoriusItraukiamasAutomatiskai()
    {
        await using var test = await Create();
        await test.AddUser(1, "Organizatorius", new DateOnly(1990, 1, 1), [Platform.PcId]);

        var group = await CreateGroup(test, 1);

        Assert.Equal(1, Assert.Single(group.Members).Id);
    }

    [Fact(DisplayName = "TC-041 2. Viršijus grupės dydį (5 nariai su organizatoriumi) naujo nario pridėti neleidžiama")]
    public async Task ViršijusDydiNarioPridetiNeleidziama()
    {
        await using var test = await Create();
        for (var id = 1; id <= 6; id++)
            await test.AddUser(id, $"Naudotojas {id}", new DateOnly(1990, 1, 1), [Platform.PcId]);
        var group = await CreateGroup(test, 1, 2, 3, 4, 5);

        var result = await test.Groups(1).AddMember(group.Id, new AddGroupMemberRequest(6), CancellationToken.None);

        Assert.IsType<ConflictObjectResult>(result);
        Assert.Equal(5, await test.Db.UserGroupMembers.CountAsync(member => member.GroupId == group.Id));
    }

    [Fact(DisplayName = "TC-041 3. Nesant bendrų platformų pateikiamas paaiškinimas, kurie nariai riboja paiešką")]
    public async Task NesantBendruPlatformuPateikiamasPaaiskinimas()
    {
        await using var test = await Create();
        await test.AddUser(1, "Organizatorius", new DateOnly(1990, 1, 1), [Platform.PcId]);
        await test.AddUser(2, "Aistė", new DateOnly(1990, 1, 1), [Platform.PlayStationId]);
        var group = await CreateGroup(test, 1, 2);

        var body = Body(await test.Search(1, "Žaidimas grupei", forGroup: true, groupId: group.Id), 200);

        Assert.Empty(Titles(body));
        Assert.StartsWith("Nėra bendros platformos", body.GetProperty("message").GetString());
        Assert.Equal(["Jūs", "Aistė"], body.GetProperty("blockingMembers").EnumerateArray()
            .Select(member => member.GetProperty("name").GetString()!));
        Assert.Empty(test.OpenAi.Requests);
    }

    [Fact(DisplayName = "TC-041 Kito naudotojo grupės naudoti paieškai negalima")]
    public async Task SvetimosGrupesNaudotiNegalima()
    {
        await using var test = await Create();
        await test.AddUser(1, "Organizatorius", new DateOnly(1990, 1, 1), [Platform.PcId]);
        await test.AddUser(2, "Kitas", new DateOnly(1990, 1, 1), [Platform.PcId]);
        var group = await CreateGroup(test, 1);

        var result = await test.Search(2, "Žaidimas grupei", forGroup: true, groupId: group.Id);

        Assert.Equal("Grupė nerasta.", Body(result, 404).GetProperty("message").GetString());
    }
}
