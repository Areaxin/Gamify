using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using Gamify.Api.Controllers;
using Gamify.Api.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Gamify.Api.Tests;

public sealed class PlaylistSharingTests
{
    [Fact]
    public async Task OnlyOwnerCanShareAndRevokedLinksStayInvalidAfterResharing()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new GamifyDbContext(
            new DbContextOptionsBuilder<GamifyDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        db.Users.Add(new User { Id = 1, Name = "Private", Email = "owner@example.test",
            NormalizedEmail = "OWNER@EXAMPLE.TEST", PasswordHash = "x" });
        var game = new SavedPlaylistGame(1, "Minecraft", "data:image/svg+xml,test", 0, ["PC"], 95, "Private reason",
            2, null, null, null, null);
        db.SavedPlaylists.Add(new SavedPlaylist { Id = 5, UserId = 1, Name = "Weekend",
            GamesJson = JsonSerializer.Serialize(new[] { game }), CreatedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync();

        using var http = new HttpClient();
        SavedPlaylistsController AsUser(string id) => new(db,
            new RecommendationTickets(new EphemeralDataProtectionProvider()), new LiveStoreClient(http))
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity([
                        new Claim(JwtRegisteredClaimNames.Sub, id),
                        new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
                    ], "test"))
                }
            }
        };
        var owner = AsUser("1");
        var other = AsUser("2");
        async Task<string> Share()
        {
            var result = Assert.IsType<OkObjectResult>(await owner.Share(5, default));
            return JsonSerializer.SerializeToElement(result.Value).GetProperty("shareToken").GetString()!;
        }
        var guest = new SharedPlaylistController(db)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        Assert.IsType<NotFoundResult>(await other.Share(5, default));
        var token = await Share();
        Assert.Matches("^[a-f0-9]{64}$", token);
        Assert.Equal(token, await Share());
        Assert.IsType<NotFoundResult>(await other.RevokeShare(5, default));
        var view = Assert.IsType<ViewResult>(await guest.Show(token, default));
        var playlist = Assert.IsType<PublicPlaylist>(view.Model);
        Assert.Equal("Weekend", playlist.Name);
        var shared = Assert.Single(playlist.Games);
        Assert.Equal(game.Title, shared.Title);
        Assert.StartsWith("https://image.api.playstation.com/", shared.Cover);
        Assert.StartsWith("https://www.xbox.com/", shared.Store?.Url);
        Assert.DoesNotContain("Private", JsonSerializer.Serialize(playlist));

        Assert.IsType<NoContentResult>(await owner.RevokeShare(5, default));
        Assert.NotEqual(token, await Share());
        var revokedGuest = new SharedPlaylistController(db)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        await revokedGuest.Show(token, default);
        Assert.Equal(404, revokedGuest.Response.StatusCode);
    }
}
