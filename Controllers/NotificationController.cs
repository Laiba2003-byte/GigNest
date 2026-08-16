using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkHive.Models.Repositories;

namespace WorkHive.Controllers;

[Authorize]
public class NotificationController : Controller
{
    private readonly MarketplaceRepository _marketplace;
    public NotificationController(MarketplaceRepository marketplace) => _marketplace=marketplace;
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    public IActionResult Index() => View(_marketplace.GetNotifications(UserId));
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult MarkAllRead() { _marketplace.MarkAllRead(UserId); return RedirectToAction(nameof(Index)); }
}
