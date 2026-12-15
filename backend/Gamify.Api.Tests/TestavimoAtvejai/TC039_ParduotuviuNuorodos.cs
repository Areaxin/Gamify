using Gamify.Api.Controllers;
using Gamify.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;
using static Gamify.Api.Tests.Infrastructure.RecommendationTestContext;

namespace Gamify.Api.Tests.TestavimoAtvejai;

public sealed class TC039_ParduotuviuNuorodos
{
    [Theory(DisplayName = "TC-039 Leidžiamos tik HTTPS nuorodos į leidžiamų parduotuvių domenus")]
    [InlineData("https://store.steampowered.com/app/413150/Stardew_Valley/", "https://store.steampowered.com/app/413150/", "Steam")]
    [InlineData("https://store.epicgames.com/p/fall-guys", "https://store.epicgames.com/en-US/p/fall-guys", "Epic Games")]
    [InlineData("https://store.playstation.com/en-ie/concept/10005673", "https://store.playstation.com/en-ie/concept/10005673", "PlayStation Store")]
    [InlineData("https://www.xbox.com/lt-LT/games/store/minecraft/9MVXMVT8ZKWC", "https://www.xbox.com/lt-LT/games/store/minecraft/9MVXMVT8ZKWC", "Xbox Store")]
    [InlineData("https://www.nintendo.com/us/store/products/stardew-valley-switch/", "https://www.nintendo.com/us/store/products/stardew-valley-switch", "Nintendo eShop")]
    public void LeidziamaNuoroda(string url, string canonical, string store)
    {
        var link = StoreLinks.Resolve(url);

        Assert.NotNull(link);
        Assert.Equal(canonical, link.Url);
        Assert.Equal(store, link.Store);
    }

    [Theory(DisplayName = "TC-039 Neleistino domeno, ne HTTPS ar įtartina nuoroda atmetama")]
    [InlineData("http://store.steampowered.com/app/413150/")]
    [InlineData("https://store.steampowered.com.evil.example/app/413150/")]
    [InlineData("https://evil.example/store.steampowered.com/app/413150/")]
    [InlineData("https://sub.store.steampowered.com/app/413150/")]
    [InlineData("https://store.steampowered.com:8443/app/413150/")]
    [InlineData("https://user:pass@store.steampowered.com/app/413150/")]
    [InlineData("https://store.steampowered.com/news/")]
    [InlineData("javascript:alert(1)")]
    [InlineData("")]
    [InlineData(null)]
    public void NeleistinaNuorodaAtmetama(string? url)
    {
        Assert.Null(StoreLinks.Resolve(url));
    }

    [Fact(DisplayName = "TC-039 Parduotuvės nuorodos paspaudimas užfiksuojamas tik patvirtintai nuorodai")]
    public async Task PaspaudimasUzfiksuojamasTikPatvirtintaiNuorodai()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [1]);
        var controller = new StoreClicksController(test.Db) { ControllerContext = ControllerContext(1) };

        var valid = await controller.Record(new StoreClickRequest("https://store.steampowered.com/app/413150/Stardew_Valley/"), CancellationToken.None);
        var invalid = await controller.Record(new StoreClickRequest("https://evil.example/app/1/"), CancellationToken.None);

        Assert.IsType<NoContentResult>(valid);
        Assert.Equal("Šis žaidimas neturi patvirtintos parduotuvės nuorodos.", Body(invalid, 404).GetProperty("message").GetString());
        var click = await test.Db.StoreClicks.SingleAsync();
        Assert.Equal("https://store.steampowered.com/app/413150/", click.StoreUrl);
        Assert.Equal("Steam", click.Store);
    }
}
