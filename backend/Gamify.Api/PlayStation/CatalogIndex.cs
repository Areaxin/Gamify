namespace Gamify.Api.PlayStation;

public sealed record CatalogSync(DateTimeOffset CompletedAt, bool Success, int Games);

public sealed class CatalogIndex
{
    internal IReadOnlyDictionary<string, CatalogGame> ByTitle { get; } = new Dictionary<string, CatalogGame>();
    internal string[] Genres { get; } = [];
    public CatalogSync LastSync { get; }

    public CatalogIndex(TimeProvider clock, ILogger<CatalogIndex> logger)
    {
        try
        {
            var games = PlayStationCatalog.Games;
            if (games.Count == 0 || games.DistinctBy(g => g.Id).Count() != games.Count)
                throw new InvalidDataException("Invalid PSN catalog.");
            var index = games.ToDictionary(g => LocalGameRecommendations.NormalizeTitle(g.Title), StringComparer.Ordinal);
            Genres = games.SelectMany(g => g.Genres).Distinct().Order(StringComparer.Ordinal).ToArray();
            ByTitle = index;
            LastSync = new(clock.GetUtcNow(), true, index.Count);
        }
        catch (Exception ex)
        {
            LastSync = new(clock.GetUtcNow(), false, 0);
            logger.LogError(ex, "PSN catalog synchronization failed");
        }
    }
}
