using System.Text.Json;
using Gamify.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Gamify.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/account")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccountController(GamifyDbContext db) : ControllerBase
{
    private static readonly JsonSerializerOptions ExportOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    [HttpGet("export")]
    public async Task<IActionResult> Export(CancellationToken cancellationToken)
    {
        if (!JwtSessions.TryReadClaims(User, out var userId, out _)) return Unauthorized();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var profile = await db.Users.Where(u => u.Id == userId)
            .Select(u => new
            {
                u.Id, u.Name, u.Email, u.RegisteredAt, u.Role, u.BirthDate, u.PcLevel,
                u.PreferredBudgetCents, u.PreferredExperience,
                Platforms = u.Platforms.Select(p => p.Name).ToArray()
            }).SingleOrDefaultAsync(cancellationToken);
        if (profile is null) return Unauthorized();

        var queries = await db.QueryHistory.Where(q => q.UserId == userId)
            .OrderByDescending(q => q.CreatedAt)
            .Select(q => new { q.Text, q.ForGroup, CreatedAt = DateTime.SpecifyKind(q.CreatedAt, DateTimeKind.Utc) })
            .ToListAsync(cancellationToken);
        var playlists = await db.SavedPlaylists.Where(p => p.UserId == userId)
            .Select(p => new { p.Name, p.CreatedAt, Shared = p.ShareToken != null, p.GamesJson })
            .ToListAsync(cancellationToken);
        var ratings = await db.GameRatings.Where(r => r.UserId == userId)
            .Select(r => new { r.Title, r.Score, r.Comment, UpdatedAt = DateTimeOffset.FromUnixTimeSeconds(r.UpdatedAt) })
            .ToListAsync(cancellationToken);
        var storeClicks = await db.StoreClicks.Where(c => c.UserId == userId)
            .Select(c => new { c.GameId, c.Store, c.StoreUrl, ClickedAt = DateTime.SpecifyKind(c.ClickedAt, DateTimeKind.Utc) })
            .ToListAsync(cancellationToken);
        var groups = await db.UserGroupMembers.Where(m => m.UserId == userId)
            .Select(m => new { m.Group.Name, m.AddedAt, Owner = m.Group.OwnerUserId == userId })
            .ToListAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var data = new
        {
            ExportedAt = DateTimeOffset.UtcNow, profile, queries,
            Playlists = playlists.Select(p => new
            {
                p.Name, p.CreatedAt, p.Shared,
                Games = JsonSerializer.Deserialize<SavedPlaylistGame[]>(p.GamesJson) ?? []
            }),
            ratings, storeClicks, groups
        };
        return File(JsonSerializer.SerializeToUtf8Bytes(data, ExportOptions), "application/json", "gamify.json");
    }

    [HttpDelete]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Delete(DeleteAccountRequest request, CancellationToken cancellationToken)
    {
        if (!JwtSessions.TryReadClaims(User, out var userId, out _)) return Unauthorized();
        var hash = await db.Users.Where(u => u.Id == userId)
            .Select(u => u.PasswordHash).SingleOrDefaultAsync(cancellationToken);
        if (hash is null) return Unauthorized();
        if (string.IsNullOrEmpty(request.Password) || !AuthController.FitsBcrypt(request.Password)
            || !BCrypt.Net.BCrypt.Verify(request.Password, hash))
            return BadRequest(new { message = "Neteisingas slaptažodis. Paskyra neištrinta." });

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        // Audit entries are the only references without cascading foreign keys.
        await db.AdminAuditLogs.Where(a => a.AdminUserId == userId || a.AccountId == userId)
            .ExecuteDeleteAsync(cancellationToken);
        var removed = await db.Users.Where(u => u.Id == userId && u.PasswordHash == hash)
            .ExecuteDeleteAsync(cancellationToken);
        if (removed == 0) return Unauthorized();
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }
}

public sealed record DeleteAccountRequest(string? Password);
