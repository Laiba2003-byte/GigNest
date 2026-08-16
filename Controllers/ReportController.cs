using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkHive.Models;
using WorkHive.Models.Repositories;

namespace WorkHive.Controllers;
[Authorize]
public class ReportController:Controller
{
    private readonly AdminRepository _admin;public ReportController(AdminRepository admin)=>_admin=admin;
    [HttpGet]public IActionResult Create(int? userId,int? jobId){return View(new Report{ReportedUserId=userId,JobId=jobId});}
    [HttpPost,ValidateAntiForgeryToken]public IActionResult Create(Report report){if(report.ReportedUserId is null&&report.JobId is null)return BadRequest();if(string.IsNullOrWhiteSpace(report.Reason)||report.Reason.Length>2000)return BadRequest();report.ReporterId=int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);_admin.CreateReport(report);TempData["Message"]="Report submitted for review.";return RedirectToAction("Index","Home");}
}
