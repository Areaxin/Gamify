using Gamify.Api.Tests.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Gamify.Api.Tests.TestavimoAtvejai;

public sealed class TC002_DuomenuBaze
{
    [Fact(DisplayName = "TC-002 Duomenys saugomi SQLite duomenų bazėje per Entity Framework Core")]
    public async Task DuomenysSaugomiSqliteDuomenuBazejePerEntityFrameworkCore()
    {
        await using var app = new GamifyApiFactory();

        var (provider, connectionType, tables) = await app.Database(async db =>
        {
            var names = await db.Database.SqlQueryRaw<string>(
                "SELECT name AS Value FROM sqlite_master WHERE type = 'table'").ToListAsync();
            return (db.Database.ProviderName, db.Database.GetDbConnection().GetType(), names);
        });

        Assert.Equal("Microsoft.EntityFrameworkCore.Sqlite", provider);
        Assert.Equal(typeof(SqliteConnection), connectionType);
        Assert.Contains("Users", tables);
        Assert.Contains("SavedPlaylists", tables);
        Assert.Contains("QueryHistory", tables);
    }

    [Fact(DisplayName = "TC-002 Serverio projektas naudoja EF Core SQLite paketą ir duomenų bazės migracijas")]
    public void ProjektasNaudojaEfCoreSqlitePaketaIrMigracijas()
    {
        var project = SourceTree.Read("backend", "Gamify.Api", "Gamify.Api.csproj");

        Assert.Contains("Microsoft.EntityFrameworkCore.Sqlite", project);
        Assert.NotEmpty(SourceTree.Files(Path.Combine("backend", "Gamify.Api", "Migrations"), ".cs"));
    }
}
