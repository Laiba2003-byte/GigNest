using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkHive.Models.Repositories;

namespace WorkHive.Controllers;
[Authorize(Roles="admin")]
public class AdminController:Controller
{
    private readonly AdminRepository _admin;public AdminController(AdminRepository admin)=>_admin=admin;
    public IActionResult Index(){ViewBag.Metrics=_admin.GetMetrics();return View(_admin.GetReports());}
    [HttpPost,ValidateAntiForgeryToken]
    public IActionResult ResolveReport(int id,string status){if(status is not("Resolved" or "Dismissed"))return BadRequest();_admin.UpdateReport(id,status);return RedirectToAction(nameof(Index));}
}
