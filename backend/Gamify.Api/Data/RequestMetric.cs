namespace Gamify.Api.Data;

public sealed class RequestMetric
{
    public long Second { get; set; }
    public required string Source { get; set; }
    public long Requests { get; set; }
    public long Errors { get; set; }
    public double TotalMs { get; set; }
}
