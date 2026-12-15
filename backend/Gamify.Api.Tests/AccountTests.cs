using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using Gamify.Api.Controllers;
using Gamify.Api.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Gamify.Api.Tests;

public sealed class AccountTests
{
    [Fact]
    public async Task ExportAndDeleteAreScopedToTheAuthenticatedUser()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();
        await using var db = new GamifyDbContext(
            new DbContextOptionsBuilder<GamifyDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        var session = Guid.NewGuid();
        const string password = "test-password-123";
        var user = new User { Id = 1, Name = "Owner", Email = "me@example.test", NormalizedEmail = "ME",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password, 4), Platforms = [await db.Platforms.FirstAsync()] };
        db.Users.AddRange(user, new User { Id = 2, Email = "other@example.test", NormalizedEmail = "OTHER" });
        db.UserSessions.Add(new UserSession { Id = session, UserId = 1 });
        db.QueryHistory.AddRange(new QueryHistoryEntry { UserId = 1, Text = "Puzzle" },
            new QueryHistoryEntry { UserId = 2, Text = "Other query" });
        db.SavedPlaylists.Add(new SavedPlaylist { UserId = 1, ShareToken = "private-link", Name = "Favorites",
            GamesJson = """[{"Id":1,"Title":"Portal","Platforms":["PC"]}]""" });
        db.GameRatings.Add(new GameRating { UserId = 1, Title = "Portal", GameKey = "PORTAL", Score = 5 });
        db.StoreClicks.Add(new StoreClick { UserId = 1, Store = "Steam" });
        db.AdminAuditLogs.Add(new AdminAuditLog { AdminUserId = 1, AccountId = 7 });
        db.UserGroups.AddRange(
            new UserGroup { OwnerUserId = 1, Name = "Mine", Members = [new() { UserId = 1 }, new() { UserId = 2 }] },
            new UserGroup { OwnerUserId = 2, Name = "Joined", Members = [new() { UserId = 1 }, new() { UserId = 2 }] });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var controller = new AccountController(db)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        Assert.IsType<UnauthorizedResult>(await controller.Export(default));
        Assert.IsType<UnauthorizedResult>(await controller.Delete(new(password), default));
        controller.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity([
            new Claim(JwtRegisteredClaimNames.Sub, "1"), new Claim(JwtRegisteredClaimNames.Jti, session.ToString())
        ], "test"));
        var file = Assert.IsType<FileContentResult>(await controller.Export(default));
        Assert.Equal("application/json", file.ContentType);
        using var document = JsonDocument.Parse(file.FileContents);
        var data = document.RootElement;
        Assert.Equal(user.Email, data.GetProperty("profile").GetProperty("email").GetString());
        Assert.Equal("Puzzle", data.GetProperty("queries")[0].GetProperty("text").GetString());
        Assert.Equal("Portal", data.GetProperty("playlists")[0].GetProperty("games")[0].GetProperty("title").GetString());
        Assert.Equal(2, data.GetProperty("groups").GetArrayLength());
        foreach (var secret in new[] { "other@example.test", "Other query", "private-link", "passwordHash", session.ToString() })
            Assert.DoesNotContain(secret, data.GetRawText());

        foreach (var invalid in new[] { null, "", "wrong", password + "\0" })
            Assert.IsType<BadRequestObjectResult>(await controller.Delete(new(invalid), default));
        Assert.Equal(2, await db.Users.CountAsync());
        Assert.True(await db.UserSessions.AnyAsync());
        Assert.IsType<NoContentResult>(await controller.Delete(new(password), default));
        Assert.Equal(2, (await db.Users.SingleAsync()).Id);
        Assert.Equal(2, (await db.QueryHistory.SingleAsync()).UserId);
        Assert.Equal(2, (await db.UserGroups.SingleAsync()).OwnerUserId);
        Assert.Equal(2, (await db.UserGroupMembers.SingleAsync()).UserId);
        Assert.False(await db.UserSessions.AnyAsync());
        Assert.False(await db.GameRatings.AnyAsync());
        Assert.False(await db.StoreClicks.AnyAsync());
        Assert.False(await db.SavedPlaylists.AnyAsync());
        Assert.False(await db.AdminAuditLogs.AnyAsync());
        Assert.IsType<UnauthorizedResult>(await controller.Export(default));
    }
}
