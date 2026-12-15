using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using Gamify.Api.Ai;
using Gamify.Api.Controllers;
using Gamify.Api.Data;
using Gamify.Api.PlayStation;
using Gamify.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;
using static Gamify.Api.Tests.Infrastructure.RecommendationTestContext;

namespace Gamify.Api.Tests.TestavimoAtvejai;

public sealed class TC017_ZurnaluRegistravimas
{
    [Fact(DisplayName = "TC-017 Nepavykęs paskyros ištrynimas užregistruojamas žurnale su klaida ir laiko žyma")]
    public async Task KlaidaUzregistruojamaZurnale()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new GamifyDbContext(new DbContextOptionsBuilder<GamifyDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        db.Users.Add(new User { Id = 202, Name = "Player", Email = "p@example.com", NormalizedEmail = "P@EXAMPLE.COM", PasswordHash = "x" });
        await db.SaveChangesAsync();
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE "AccountBlockers" ("UserId" INTEGER NOT NULL REFERENCES "Users" ("Id") ON DELETE RESTRICT);
            INSERT INTO "AccountBlockers" ("UserId") VALUES (202);
            """);
        var logger = new ListLogger<AdminUsersController>();
        var controller = new AdminUsersController(db, logger)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, "101")], "test"))
                }
            }
        };
        var before = DateTimeOffset.UtcNow;

        var result = await controller.Delete(202, CancellationToken.None);

        Assert.Equal(StatusCodes.Status500InternalServerError, Assert.IsType<ObjectResult>(result).StatusCode);
        var entry = Assert.Single(logger.Entries, item => item.Level == LogLevel.Error);
        Assert.NotNull(entry.Exception);
        Assert.Contains("101", entry.Message);
        Assert.Contains("202", entry.Message);
        Assert.InRange(entry.Timestamp, before, DateTimeOffset.UtcNow);
    }

    [Fact(DisplayName = "TC-017 Rekomendacijų paieškos įvykis užregistruojamas žurnale")]
    public async Task PaieskosIvykisUzregistruojamas()
    {
        await using var test = await Create();
        await test.AddUser(1, "Jonas", new DateOnly(1995, 1, 1), [1]);
        test.Offer(new AiFilters("relaxing"), RelaxingGames(5));

        await test.Search(1, "Ramus žaidimas");

        var entry = Assert.Single(test.SearchLog.Entries, item => item.Level == LogLevel.Information);
        Assert.Contains("Web search proposed 5 games", entry.Message);
        Assert.Contains("5 matched", entry.Message);
    }
}

public sealed class TC018_PriklausomybiuIvedimasIrStebesena
{
    [Fact(DisplayName = "TC-018 Priklausomybės registruojamos DI konteineryje ir gaunamos iš jo")]
    public async Task PriklausomybesGaunamosIsKonteinerio()
    {
        await using var app = new GamifyApiFactory();
        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;

        Assert.NotNull(services.GetRequiredService<GamifyDbContext>());
        Assert.NotNull(services.GetRequiredService<JwtSessions>());
        Assert.NotNull(services.GetRequiredService<OpenAiResponsesClient>());
        Assert.NotNull(services.GetRequiredService<LiveStoreClient>());
        Assert.NotNull(services.GetRequiredService<LiveRecommendations>());
        Assert.NotNull(services.GetRequiredService<RecommendationTickets>());
        Assert.NotNull(services.GetRequiredService<PsnHistoryClient>());
        Assert.NotNull(services.GetRequiredService<LocalGameRecommendations>());
        Assert.Same(services.GetRequiredService<JwtSessions>(), app.Services.GetRequiredService<JwtSessions>());
        Assert.NotSame(services.GetRequiredService<LiveRecommendations>(), services.GetRequiredService<LiveRecommendations>());
    }

    [Fact(DisplayName = "TC-018 Sistemos būsenos stebėsenos taškas /health veikia")]
    public async Task BusenosStebesenaVeikia()
    {
        await using var app = new GamifyApiFactory();

        var response = await app.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("ok", (await response.Json()).GetProperty("status").GetString());
    }
}

public sealed class TC020_SluoksniuAtskyrimas
{
    public static TheoryData<Type> Valdikliai()
    {
        var data = new TheoryData<Type>();
        foreach (var type in typeof(AuthController).Assembly.GetTypes()
                     .Where(type => typeof(ControllerBase).IsAssignableFrom(type) && !type.IsAbstract))
            data.Add(type);
        return data;
    }

    [Theory(DisplayName = "TC-020 Kiekvienas valdiklis sukuriamas iš DI konteinerio su visomis priklausomybėmis")]
    [MemberData(nameof(Valdikliai))]
    public async Task ValdiklisSukuriamasIsKonteinerio(Type controller)
    {
        await using var app = new GamifyApiFactory();
        using var scope = app.Services.CreateScope();

        var instance = ActivatorUtilities.CreateInstance(scope.ServiceProvider, controller);

        Assert.IsAssignableFrom<ControllerBase>(instance);
        Assert.All(controller.GetConstructors().Single().GetParameters(), parameter =>
            Assert.NotNull(scope.ServiceProvider.GetService(parameter.ParameterType)));
    }

    [Fact(DisplayName = "TC-020 Valdikliai nepriklauso nuo HttpClient tiesiogiai – išorinės paslaugos atskirtos klientų sluoksnyje")]
    public void ValdikliaiNeprklausoNuoHttpClient()
    {
        var parameters = typeof(AuthController).Assembly.GetTypes()
            .Where(type => typeof(ControllerBase).IsAssignableFrom(type))
            .SelectMany(type => type.GetConstructors().SelectMany(constructor => constructor.GetParameters()))
            .Select(parameter => parameter.ParameterType);

        Assert.DoesNotContain(typeof(HttpClient), parameters);
        Assert.Contains(typeof(GamifyDbContext), parameters);
    }
}
