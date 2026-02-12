using Game.Data;
using Game.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Game.Controllers;

[Route("api")]
public class ApiController : Controller
{
    private readonly AppDbContext _db;
    public ApiController(AppDbContext db) { _db = db; }

    private string? PlayerName => HttpContext.Session.GetString("player_name");

    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        if (string.IsNullOrWhiteSpace(PlayerName))
            return Unauthorized(new { error = "No name set." });

        var name = PlayerName!;
        var p = await _db.Players.FirstOrDefaultAsync(x => x.Name == name);
        if (p == null)
        {
            p = new Player { Name = name };
            _db.Players.Add(p);
            await _db.SaveChangesAsync();
        }

        p.LastSeenUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Ok(new { name = p.Name, p.Wins, p.Losses, p.Draws });
    }

    [HttpGet("sessions")]
    public async Task<IActionResult> Sessions()
    {
        if (string.IsNullOrWhiteSpace(PlayerName))
            return Unauthorized(new { error = "No name set." });

        var open = await _db.GameSessions
            .Where(g => g.Status == GameStatus.Waiting)
            .OrderByDescending(g => g.CreatedAtUtc)
            .Take(50)
            .Select(g => new LobbySessionDto(
                g.Code,
                g.HostName,
                g.GuestName,
                g.Status.ToString(),
                g.CreatedAtUtc
            ))
            .ToListAsync();

        return Ok(open);
    }

    [HttpPost("sessions/create")]
    public async Task<IActionResult> Create()
    {
        if (string.IsNullOrWhiteSpace(PlayerName))
            return Unauthorized(new { error = "No name set." });

        var code = GenerateCode();

        var session = new GameSession
        {
            Code = code,
            HostName = PlayerName!,
            Status = GameStatus.Waiting,
            Board = "---------",
            Turn = 'X',
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.GameSessions.Add(session);
        await _db.SaveChangesAsync();

        return Ok(new CreateSessionResponse(code));
    }

    [HttpPost("sessions/join")]
    public async Task<IActionResult> Join([FromBody] JoinSessionRequest req)
    {
        if (string.IsNullOrWhiteSpace(PlayerName))
            return Unauthorized(new { error = "No name set." });

        var code = (req.Code ?? "").Trim().ToUpperInvariant();
        var session = await _db.GameSessions.FirstOrDefaultAsync(g => g.Code == code);

        if (session == null)
            return NotFound(new { error = "Session not found." });

        if (session.Status != GameStatus.Waiting)
            return BadRequest(new { error = "Session is not available." });

        if (string.Equals(session.HostName, PlayerName, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "You can't join your own session from the same name." });

        session.GuestName = PlayerName!;
        session.Status = GameStatus.InProgress;
        session.StartedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return Ok(new { ok = true, code = session.Code });
    }

    private static string GenerateCode()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var rng = Random.Shared;
        return new string(Enumerable.Range(0, 6).Select(_ => chars[rng.Next(chars.Length)]).ToArray());
    }
}
