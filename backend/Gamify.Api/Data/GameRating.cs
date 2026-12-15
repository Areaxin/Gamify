namespace Gamify.Api.Data;

public sealed class GameRating
{
    public int UserId { get; set; }
    public required string GameKey { get; set; }
    public required string Title { get; set; }
    public int Score { get; set; }
    public string? Comment { get; set; }
    public long UpdatedAt { get; set; }
}
