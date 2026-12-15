using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Gamify.Api.Controllers;
using Gamify.Api.Data;
using Gamify.Api.PlayStation;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Gamify.Api.Tests;

public sealed class GameRatingsTests
{
    [Fact]
    public async Task RatingsArePerUserValidatedSanitizedAndCountedOnce()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new GamifyDbContext(
            new DbContextOptionsBuilder<GamifyDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        foreach (var id in new[] { 1, 2 })
            db.Users.Add(new User { Id = id, NormalizedEmail = $"USER{id}@EXAMPLE.TEST" });
        await db.SaveChangesAsync();
        var tickets = new RecommendationTickets(new EphemeralDataProtectionProvider());
        var controller = new GameRatingsController(db, tickets, TimeProvider.System)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        void SignIn(int id) => controller.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity([
            new Claim(JwtRegisteredClaimNames.Sub, id.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        ], "test"));

        var ticket = tickets.CreateRating(1, "Split Fiction™");
        var request = new RatingRequest(ticket, 2, null);
        Assert.IsType<UnauthorizedResult>(await controller.Save(request, default));
        SignIn(1);
        foreach (var score in new[] { 0, 6 })
            Assert.IsType<BadRequestObjectResult>(await controller.Save(request with { Score = score }, default));
        var limit = string.Concat(Enumerable.Repeat("🎮", 300));
        Assert.IsType<BadRequestObjectResult>(await controller.Save(request with { Comment = limit + "a" }, default));
        Assert.IsType<OkObjectResult>(await controller.Save(request with { Comment = limit }, default));
        Assert.Equal(limit, (await db.GameRatings.AsNoTracking().SingleAsync()).Comment);
        var edit = new RatingRequest(tickets.CreateRating(1, "split fiction"), 5, "<img onerror=alert(1)>Puiku!");
        Assert.IsType<OkObjectResult>(await controller.Save(edit, default));
        var saved = await db.GameRatings.AsNoTracking().SingleAsync();
        Assert.Equal("Puiku!", saved.Comment);
        Assert.Equal(5, saved.Score);

        SignIn(2);
        Assert.IsType<BadRequestObjectResult>(await controller.Save(request, default));
        Assert.IsType<OkObjectResult>(await controller.Save(request with {
            Ticket = tickets.CreateRating(2, "Split Fiction") }, default));
        var stats = new AdminStatisticsController(db, TimeProvider.System,
            new CatalogIndex(TimeProvider.System, NullLogger<CatalogIndex>.Instance));
        var report = (await stats.Get(default)).Value!.Ratings;
        Assert.Equal(2, report.Count);
        Assert.Equal(3.5, report.Average);
        Assert.Contains(report.Latest, rating => rating.Comment == "Puiku!");
        await db.Users.Where(u => u.Id == 1).ExecuteDeleteAsync();
        Assert.Equal(2, (await db.GameRatings.SingleAsync()).UserId);
    }
}
