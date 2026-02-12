using Microsoft.AspNetCore.Mvc;

namespace Game.Controllers;

public class LobbyController : Controller
{
    public IActionResult Index()
    {
        var name = HttpContext.Session.GetString("player_name");
        if (string.IsNullOrWhiteSpace(name))
            return RedirectToAction("Index", "Home");

        ViewBag.PlayerName = name;
        return View();
    }
}
