using System.Reflection;
using System.Runtime.Versioning;
using Gamify.Api.Tests.Infrastructure;
using Xunit;

namespace Gamify.Api.Tests.TestavimoAtvejai;

public sealed class TC005_DotNetVersija
{
    [Fact(DisplayName = "TC-005 Serverio projektas sukurtas ir paleidžiamas su .NET (ne žemesne nei 8 versija)")]
    public void ServerioProjektasNaudojaDotNet()
    {
        var framework = typeof(Gamify.Api.JwtSessions).Assembly.GetCustomAttribute<TargetFrameworkAttribute>()!.FrameworkName;
        var name = new FrameworkName(framework);

        Assert.Equal(".NETCoreApp", name.Identifier);
        Assert.True(name.Version.Major >= 8, $"Naudojama versija: {name.Version}");
        Assert.True(Environment.Version.Major >= 8);
        Assert.Contains("<TargetFramework>net", SourceTree.Read("backend", "Gamify.Api", "Gamify.Api.csproj"));
    }
}
