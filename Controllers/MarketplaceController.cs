using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkHive.Models.Repositories;

namespace WorkHive.Controllers;

[Authorize]
public class MarketplaceController : Controller
{
    private readonly MarketplaceRepository _marketplace;
    private readonly FreelancerRepository _freelancers;
    public MarketplaceController(MarketplaceRepository marketplace, FreelancerRepository freelancers) { _marketplace=marketplace; _freelancers=freelancers; }
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult ToggleJob(int jobId, string? returnUrl=null) { _marketplace.ToggleSavedJob(UserId,jobId); return RedirectBack(returnUrl); }
    [Authorize(Roles="client"), HttpPost, ValidateAntiForgeryToken]
    public IActionResult ToggleFreelancer(int freelancerId, string? returnUrl=null) { _marketplace.ToggleSavedFreelancer(UserId,freelancerId); return RedirectBack(returnUrl); }
    public IActionResult Saved()
    {
        ViewBag.SavedJobs=_marketplace.GetSavedJobs(UserId);
        ViewBag.SavedFreelancers=_marketplace.GetSavedFreelancers(UserId,_freelancers);
        return View();
    }
    private IActionResult RedirectBack(string? returnUrl) => !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Saved));
}
