using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkHive.Models;
using WorkHive.Models.Repositories;
using WorkHive.Models.ViewModels;

namespace WorkHive.Controllers;

[Authorize]
public class ApplicationController : Controller
{
    private readonly ApplicationRepository _applications;
    private readonly JobRepository _jobs;
    private readonly FreelancerRepository _freelancers;
    private readonly MarketplaceRepository _marketplace;
    private readonly WorkflowRepository _workflow;

    public ApplicationController(ApplicationRepository applications, JobRepository jobs, FreelancerRepository freelancers, MarketplaceRepository marketplace, WorkflowRepository workflow)
    {
        _applications = applications;
        _jobs = jobs;
        _freelancers = freelancers;
        _marketplace = marketplace;
        _workflow = workflow;
    }

    [Authorize(Roles = "freelancer"), HttpGet]
    public IActionResult SubmitApplication(int jobID)
    {
        var job = _jobs.GetJobById(jobID);
        if (job is null) return NotFound();
        if (!string.Equals(job.status, "Open", StringComparison.OrdinalIgnoreCase)) return BadRequest("This job is not accepting proposals.");
        if (_applications.HasFreelancerApplied(CurrentUserId, jobID))
        {
            TempData["Message"] = "You have already applied to this job.";
            return RedirectToAction(nameof(ViewApplicationsByFreelancer));
        }
        return View(jobID);
    }

    [Authorize(Roles = "freelancer"), HttpPost, ValidateAntiForgeryToken]
    public IActionResult SubmitApplication(Application app)
    {
        var job = _jobs.GetJobById(app.job_id);
        if (job is null) return NotFound();
        if (!string.Equals(job.status, "Open", StringComparison.OrdinalIgnoreCase)) return BadRequest("This job is not accepting proposals.");
        if (_applications.HasFreelancerApplied(CurrentUserId, app.job_id)) return Conflict("You have already applied to this job.");
        app.freelancer_id = CurrentUserId;
        app.status = "Submitted";
        _applications.CreateApplication(app);
        _marketplace.AddNotification(job.client_id!.Value, $"New proposal received for {job.title}.", Url.Action(nameof(ViewApplicationsForJob), "Application", new { jobId=job.job_id }));
        return RedirectToAction(nameof(ViewApplicationsByFreelancer));
    }

    [Authorize(Roles = "freelancer")]
    public IActionResult ViewApplicationsByFreelancer()
    {
        var models = _applications.GetAppsByFreelancerId(CurrentUserId)
            .Select(app => new ApplicationDetails { application = app, Job = _jobs.GetJobById(app.job_id) })
            .ToList();
        return View(models);
    }

    [Authorize(Roles = "freelancer"), HttpPost, ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        var app = _applications.GetApplicationById(id);
        if (app is null) return NotFound();
        if (app.freelancer_id != CurrentUserId) return Forbid();
        if (!string.Equals(app.status, "Submitted", StringComparison.OrdinalIgnoreCase)) return BadRequest("Only submitted proposals can be withdrawn.");
        _applications.DeleteApplication(id);
        return RedirectToAction("FreelancerDashboard", "Freelancer");
    }

    [Authorize(Roles="freelancer"), HttpGet]
    public IActionResult UpdateApplication(int id)
    {
        var app=_applications.GetApplicationById(id); if(app is null) return NotFound(); if(app.freelancer_id!=CurrentUserId) return Forbid(); if(app.status!="Submitted") return BadRequest(); return View(app);
    }

    [Authorize(Roles="freelancer"), HttpPost, ValidateAntiForgeryToken]
    public IActionResult UpdateApplication(Application model)
    {
        var app=_applications.GetApplicationById(model.app_id); if(app is null) return NotFound(); if(app.freelancer_id!=CurrentUserId) return Forbid(); if(app.status!="Submitted") return BadRequest();
        app.proposal=model.proposal.Trim(); _applications.UpdateApplication(app); return RedirectToAction(nameof(ViewApplicationsByFreelancer));
    }

    [Authorize(Roles = "client"), HttpGet]
    public IActionResult ViewApplicationsForJob(int jobId)
    {
        var job = _jobs.GetJobById(jobId);
        if (job is null) return NotFound();
        if (job.client_id != CurrentUserId) return Forbid();
        var models = _applications.GetAppsByJobId(jobId)
            .Where(app => app.status is "Submitted" or "Shortlisted")
            .Select(app => new FreelancerApplication { app = app, freelancer = _freelancers.GetFreelancerById(app.freelancer_id) })
            .ToList();
        return View(models);
    }

    [Authorize(Roles = "client"), HttpPost, ValidateAntiForgeryToken]
    public IActionResult Reject(int appId) => ChangeStatus(appId, "Rejected");

    [Authorize(Roles = "client"), HttpPost, ValidateAntiForgeryToken]
    public IActionResult Shortlist(int appId) => ChangeStatus(appId, "Shortlisted");

    [Authorize(Roles = "client"), HttpPost, ValidateAntiForgeryToken]
    public IActionResult Accept(int appId) => ChangeStatus(appId, "Accepted");

    [Authorize(Roles = "client"), HttpGet]
    public IActionResult ViewApplicationDetails(int appId)
    {
        var app = _applications.GetApplicationById(appId);
        if (app is null) return NotFound();
        var job = _jobs.GetJobById(app.job_id);
        if (job?.client_id != CurrentUserId) return Forbid();
        return View(new FreelancerApplication { app = app, freelancer = _freelancers.GetFreelancerById(app.freelancer_id) });
    }

    private IActionResult ChangeStatus(int appId, string newStatus)
    {
        var app = _applications.GetApplicationById(appId);
        if (app is null) return NotFound();
        var job = _jobs.GetJobById(app.job_id);
        if (job?.client_id != CurrentUserId) return Forbid();
        if (app.status is not ("Submitted" or "Shortlisted") ||
            !string.Equals(job.status, "Open", StringComparison.OrdinalIgnoreCase))
            return BadRequest("This proposal can no longer be changed.");
        _applications.UpdateStatus(appId, newStatus);
        _marketplace.AddNotification(app.freelancer_id, $"Your proposal for {job.title} was {newStatus.ToLowerInvariant()}.", Url.Action(nameof(ViewApplicationsByFreelancer), "Application"));
        if (newStatus == "Accepted")
        {
            _applications.RejectOtherApplications(app.job_id, appId);
            _jobs.UpdateStatus(app.job_id, "Assigned");
            var contractId = _workflow.CreateContract(app, job);
            _marketplace.AddNotification(app.freelancer_id, $"A contract for {job.title} is ready.", Url.Action("Details", "Contract", new { id=contractId }));
            return RedirectToAction("ClientDashboard", "User");
        }
        return RedirectToAction(nameof(ViewApplicationsForJob), new { jobId = app.job_id });
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
