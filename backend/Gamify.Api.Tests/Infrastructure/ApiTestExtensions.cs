using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Gamify.Api.Data;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Gamify.Api.Tests.Infrastructure;

internal sealed record SignedInUser(HttpClient Client, string Token, string Email, string Password);

internal static class ApiTestExtensions
{
    public const string Password = "Slaptazodis123";

    public static Task<HttpResponseMessage> Register(this HttpClient client, string? name, string? email, string? password) =>
        client.PostAsJsonAsync("/api/auth/register", new { name, email, password });

    public static Task<HttpResponseMessage> Login(this HttpClient client, string? email, string? password) =>
        client.PostAsJsonAsync("/api/auth/login", new { email, password });

    public static async Task<string> LoginToken(this HttpClient client, string email, string password = Password)
    {
        var response = await client.Login(email, password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Json()).GetProperty("token").GetString()!;
    }

    public static HttpClient Authorized(this GamifyApiFactory factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public static async Task<SignedInUser> SignIn(
        this GamifyApiFactory factory, string name = "Jonas", string email = "jonas@example.com", string password = Password)
    {
        var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Created, (await anonymous.Register(name, email, password)).StatusCode);
        var token = await anonymous.LoginToken(email, password);
        return new SignedInUser(factory.Authorized(token), token, email, password);
    }

    public static Task<HttpResponseMessage> SaveProfile(
        this HttpClient client, string name, int[] platformIds, string? pcLevel, DateOnly? birthDate,
        decimal? preferredBudgetEur = null, string? preferredExperience = null) =>
        client.PutAsJsonAsync("/api/profile",
            new { name, platformIds, pcLevel, birthDate, preferredBudgetEur, preferredExperience });

    public static async Task<JsonElement> Json(this HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    public static async Task<T> Database<T>(this GamifyApiFactory factory, Func<GamifyDbContext, Task<T>> action)
    {
        using var scope = factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<GamifyDbContext>());
    }
}
