using Game.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Game.Controllers;

public class GameController : Controller
{
    private readonly AppDbContext _db;

    public GameController(AppDbContext db) { _db = db; }

    public async Task<IActionResult> Play(string code)
    {
        var name = HttpContext.Session.GetString("player_name");
        if (string.IsNullOrWhiteSpace(name))
            return RedirectToAction("Index", "Home");

        var session = await _db.GameSessions.FirstOrDefaultAsync(g => g.Code == code);
        if (session == null) return RedirectToAction("Index", "Lobby");

        ViewBag.PlayerName = name;
        ViewBag.Code = code;
        return View();
    }
}
