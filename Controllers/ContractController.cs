using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkHive.Models;
using WorkHive.Models.Repositories;

namespace WorkHive.Controllers;

[Authorize]
public class ContractController : Controller
{
    private readonly WorkflowRepository _workflow; private readonly MarketplaceRepository _marketplace; private readonly IWebHostEnvironment _environment;
    public ContractController(WorkflowRepository workflow,MarketplaceRepository marketplace,IWebHostEnvironment environment){_workflow=workflow;_marketplace=marketplace;_environment=environment;}
    private int UserId=>int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    public IActionResult Index()=>View(_workflow.GetContracts(UserId));
    public IActionResult Details(int id){var c=_workflow.GetContract(id);if(c is null)return NotFound();if(!_workflow.IsParticipant(id,UserId))return Forbid();ViewBag.Milestones=_workflow.GetMilestones(id);ViewBag.Messages=_workflow.GetMessages(id);ViewBag.Reviews=_workflow.GetReviews(id);return View(c);}
    [Authorize(Roles="client"),HttpPost,ValidateAntiForgeryToken]
    public IActionResult AddMilestone(int contractId,string title,string description,decimal amount,DateTime dueDate){var c=_workflow.GetContract(contractId);if(c is null)return NotFound();if(c.ClientId!=UserId)return Forbid();if(c.Status!="Active"||amount<0||dueDate.Date<DateTime.UtcNow.Date)return BadRequest();_workflow.AddMilestone(contractId,title.Trim(),description.Trim(),amount,dueDate);_marketplace.AddNotification(c.FreelancerId,$"A milestone was added to {c.JobTitle}.",Url.Action(nameof(Details),new{id=contractId}));return RedirectToAction(nameof(Details),new{id=contractId});}
    [Authorize(Roles="freelancer"),HttpPost,ValidateAntiForgeryToken,RequestSizeLimit(10*1024*1024)]
    public IActionResult SubmitDeliverable(int milestoneId,string message,IFormFile? file){var m=_workflow.GetMilestone(milestoneId);if(m is null)return NotFound();var c=_workflow.GetContract(m.ContractId);if(c?.FreelancerId!=UserId)return Forbid();if(m.Status is "Approved")return BadRequest();string? path=null;if(file is not null){var allowed=new[]{".pdf",".zip",".png",".jpg",".webp",".txt"};var ext=Path.GetExtension(file.FileName).ToLowerInvariant();if(file.Length<=0||file.Length>10*1024*1024||!allowed.Contains(ext))return BadRequest("Unsupported deliverable file.");var dir=Path.Combine(_environment.WebRootPath,"Deliverables");Directory.CreateDirectory(dir);var name=$"{Guid.NewGuid():N}{ext}";using var stream=System.IO.File.Create(Path.Combine(dir,name));file.CopyTo(stream);path=$"/Deliverables/{name}";}_workflow.SubmitDeliverable(milestoneId,message.Trim(),path);_marketplace.AddNotification(c.ClientId,$"Work was submitted for {m.Title}.",Url.Action(nameof(Details),new{id=c.ContractId}));return RedirectToAction(nameof(Details),new{id=c.ContractId});}
    [Authorize(Roles="client"),HttpPost,ValidateAntiForgeryToken]
    public IActionResult RequestRevision(int milestoneId,string message){var m=_workflow.GetMilestone(milestoneId);if(m is null)return NotFound();var c=_workflow.GetContract(m.ContractId);if(c?.ClientId!=UserId)return Forbid();if(m.Status!="Submitted")return BadRequest();_workflow.RequestRevision(milestoneId,message.Trim());_marketplace.AddNotification(c.FreelancerId,$"A revision was requested for {m.Title}.",Url.Action(nameof(Details),new{id=c.ContractId}));return RedirectToAction(nameof(Details),new{id=c.ContractId});}
    [Authorize(Roles="client"),HttpPost,ValidateAntiForgeryToken]
    public IActionResult ApproveMilestone(int milestoneId){var m=_workflow.GetMilestone(milestoneId);if(m is null)return NotFound();var c=_workflow.GetContract(m.ContractId);if(c?.ClientId!=UserId)return Forbid();if(m.Status!="Submitted")return BadRequest();_workflow.ApproveMilestone(milestoneId);var complete=_workflow.CompleteContractIfReady(c.ContractId);_marketplace.AddNotification(c.FreelancerId,complete?$"Contract {c.JobTitle} was completed.":$"Milestone {m.Title} was approved.",Url.Action(nameof(Details),new{id=c.ContractId}));return RedirectToAction(nameof(Details),new{id=c.ContractId});}
    [HttpPost,ValidateAntiForgeryToken]
    public IActionResult Review(Review review){var c=_workflow.GetContract(review.ContractId);if(c is null)return NotFound();if(c.Status!="Completed"||!_workflow.IsParticipant(c.ContractId,UserId)||review.Rating is <1 or >5)return BadRequest();if(_workflow.GetReviews(c.ContractId).Any(r=>r.ReviewerId==UserId))return Conflict("You already reviewed this contract.");review.ReviewerId=UserId;review.RevieweeId=UserId==c.ClientId?c.FreelancerId:c.ClientId;_workflow.AddReview(review);_marketplace.AddNotification(review.RevieweeId,$"You received a {review.Rating}-star review.",Url.Action(nameof(Details),new{id=c.ContractId}));return RedirectToAction(nameof(Details),new{id=c.ContractId});}
}
