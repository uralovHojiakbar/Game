using Microsoft.AspNetCore.Mvc;

namespace Game.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        var name = HttpContext.Session.GetString("player_name");
        if (!string.IsNullOrWhiteSpace(name))
            return RedirectToAction("Index", "Lobby");

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SetName(string name)
    {
        name = (name ?? "").Trim();

        if (name.Length < 2 || name.Length > 20)
        {
            TempData["err"] = "Name must be 2-20 characters.";
            return RedirectToAction(nameof(Index));
        }

        HttpContext.Session.SetString("player_name", name);
        return RedirectToAction("Index", "Lobby");
    }

    public IActionResult Logout()
    {
        HttpContext.Session.Remove("player_name");
        return RedirectToAction(nameof(Index));
    }
}
