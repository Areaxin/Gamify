using System.Net;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Gamify.Api.Tests.Infrastructure;
using Xunit;

namespace Gamify.Api.Tests.TestavimoAtvejai;

public sealed class TC019_PakartotinisNaudojimas
{
    private static readonly string[] Sources = SourceTree.Files(Path.Combine("backend", "Gamify.Api"), ".cs")
        .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}Migrations{Path.DirectorySeparatorChar}"))
        .ToArray();

    [Theory(DisplayName = "TC-019 Bendros funkcijos realizuotos viename komponente ir naudojamos keliose sistemos dalyse")]
    [InlineData("JwtSessions.TryReadClaims", 8)]
    [InlineData("StoreLinks.Resolve", 3)]
    [InlineData("AgeRatings.", 4)]
    [InlineData("PcSpecs.", 3)]
    public void BendraFunkcijaNaudojamaKeliuoseFailuose(string usage, int minimumFiles)
    {
        var users = Sources.Where(file => File.ReadAllText(file).Contains(usage)).ToArray();

        Assert.True(users.Length >= minimumFiles,
            $"{usage} naudojamas {users.Length} failuose: {string.Join(", ", users.Select(Path.GetFileName))}");
    }

    [Theory(DisplayName = "TC-019 Bendri komponentai apibrėžti tik vieną kartą (nedubliuojami)")]
    [InlineData("class JwtSessions")]
    [InlineData("class StoreLinks")]
    [InlineData("record AgeRatings")]
    [InlineData("class RecommendationScoring")]
    [InlineData("class PcSpecs")]
    public void KomponentasApibreztasVienaKarta(string declaration)
    {
        Assert.Single(Sources, file => File.ReadAllText(file).Contains(declaration));
    }
}

public sealed class TC023_SlaptiDuomenys
{
    private static readonly Regex OpenAiKey = new(@"sk-(proj-)?[A-Za-z0-9_-]{20,}", RegexOptions.Compiled);

    [Fact(DisplayName = "TC-023 Viešai pasiekiamame kode nėra API raktų")]
    public void KodeNeraApiRaktu()
    {
        var files = SourceTree.Files("backend", ".cs", ".json", ".example")
            .Concat(SourceTree.Files("frontend", ".js", ".jsx", ".json", ".example"))
            .Where(file => !file.EndsWith("package-lock.json"));

        var leaked = files.Where(file => OpenAiKey.IsMatch(File.ReadAllText(file))).ToArray();

        Assert.Empty(leaked);
    }

    [Fact(DisplayName = "TC-023 Raktai saugomi aplinkos kintamuosiuose arba .env, kuris neįtraukiamas į repozitoriją")]
    public void RaktaiSaugomiAplinkosKintamuosiuose()
    {
        var gitignore = SourceTree.Read(".gitignore").Split('\n').Select(line => line.Trim());
        var example = SourceTree.Read("backend", "Gamify.Api", ".env.example");
        var options = SourceTree.Read("backend", "Gamify.Api", "Ai", "AiOptions.cs");

        Assert.Contains(".env", gitignore);
        Assert.Matches(new Regex(@"^OPENAI_API_KEY=\s*$", RegexOptions.Multiline), example);
        Assert.Contains("Environment.GetEnvironmentVariable(key)", options);
        Assert.Contains("\".env\"", options);
        Assert.DoesNotContain("OPENAI", string.Join("\n", SourceTree.Files("frontend/src", ".js", ".jsx").Select(File.ReadAllText)));
    }

    [Fact(DisplayName = "TC-023 API raktas negrąžinamas klientui")]
    public async Task RaktasNegrazinamasKlientui()
    {
        await using var app = new GamifyApiFactory();
        var user = await app.SignIn();

        var responses = new[]
        {
            await user.Client.GetStringAsync("/api/profile"),
            await user.Client.GetStringAsync("/api/profile/options"),
            await user.Client.GetStringAsync("/api/query-templates"),
            await app.CreateClient().GetStringAsync("/swagger/v1/swagger.json")
        };

        Assert.All(responses, body => Assert.DoesNotContain(GamifyApiFactory.OpenAiKey, body));
    }
}

public sealed class TC025_Licencijos
{
    private static readonly Dictionary<string, string> KnownLicenses = new(StringComparer.OrdinalIgnoreCase)
    {
        ["AngleSharp"] = "MIT",
        ["BCrypt.Net-Next"] = "MIT",
        ["JsonSchema.Net"] = "MIT",
        ["Microsoft.AspNetCore.Authentication.JwtBearer"] = "MIT",
        ["Microsoft.EntityFrameworkCore.Sqlite"] = "MIT",
        ["Microsoft.EntityFrameworkCore.Design"] = "MIT",
        ["Swashbuckle.AspNetCore"] = "MIT",
        ["Microsoft.AspNetCore.Mvc.Testing"] = "MIT",
        ["Microsoft.NET.Test.Sdk"] = "MIT",
        ["xunit"] = "Apache-2.0",
        ["xunit.runner.visualstudio"] = "Apache-2.0"
    };

    private static readonly string[] Allowed = ["MIT", "Apache-2.0", "BSD-3-Clause"];

    [Fact(DisplayName = "TC-025 Visų serverio NuGet bibliotekų licencijos identifikuotos ir leidžia naudoti projekte")]
    public void NuGetLicencijosIdentifikuotos()
    {
        var packages = SourceTree.Files("backend", ".csproj")
            .SelectMany(project => XDocument.Load(project).Descendants("PackageReference"))
            .Select(reference => reference.Attribute("Include")!.Value)
            .Distinct()
            .ToArray();

        Assert.NotEmpty(packages);
        Assert.All(packages, package =>
        {
            Assert.True(KnownLicenses.TryGetValue(package, out var license), $"Nežinoma {package} licencija");
            Assert.Contains(license, Allowed);
        });
    }
}

public sealed class TC026_DuomenuSaltiniai
{
    [Fact(DisplayName = "TC-026 Žaidimų nuorodos ir duomenys imami tik iš oficialių parduotuvių")]
    public void NaudojamosTikOficialiosParduotuves()
    {
        Assert.Equal(
            ["store.epicgames.com", "store.playstation.com", "store.steampowered.com", "www.microsoft.com", "www.nintendo.com", "www.xbox.com"],
            StoreLinks.AllowedHosts.Keys.Order(StringComparer.Ordinal));
    }

    [Fact(DisplayName = "TC-026 Išorinių duomenų šaltiniai ir perduodama informacija dokumentuoti README")]
    public void DuomenuSaltiniaiDokumentuoti()
    {
        var readme = SourceTree.Read("README.md");

        Assert.Contains("PS Playtime", readme);
        Assert.Contains("The only profile information sent to PS Playtime is the Online ID", readme);
        Assert.Contains("Ollama", readme);
    }
}
