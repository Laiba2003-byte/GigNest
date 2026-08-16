using Microsoft.AspNetCore.Mvc;
using WorkHive.Models;
using WorkHive.Models.Repositories;
using WorkHive.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace WorkHive.Controllers
{
    public class JobController : Controller
    {
        private readonly JobRepository _jobRepository;
        private readonly UserRepository _userRepository;
        public JobController(JobRepository jobRepository, UserRepository userRepository)
        {
            _jobRepository = jobRepository;
            _userRepository = userRepository;
        }
        public IActionResult Index()
        {
            return View();
        }
        [Authorize(Roles = "client"), HttpGet]
        public IActionResult PostJob()
        {
            return View();
          
        }
        [Authorize(Roles = "client"), HttpPost, ValidateAntiForgeryToken]
        public IActionResult PostJob(Job job, string skills)
        {
            if (ModelState.IsValid)
            {
                try
                { 
                    if (string.IsNullOrEmpty(skills))
                    {
                        ViewBag.Error = "Please select at least one skill!";
                        return View(job);
                    }
                    job.client_id=CurrentUserId;
                    // Split the comma-separated skills and add to the job's skillsRequired list
                    var skillList = skills.Split(',').Select(skill => new SkillRequired { skill_name = skill }).ToList();
                    job.skillsRequired = skillList;
                    _jobRepository.CreateJob(job);
                    
                    ViewBag.Success = "Job posted successfully!";
                    return RedirectToAction("ClientDashboard","User");
                }
                catch (Exception ex)
                {
                    ViewBag.Error = "An error occurred while posting the job: " + ex.Message;
                    return View(job);
                }
            }
            ViewBag.Error = "All fields are required!";
            return RedirectToAction("ClientDashboard", "User");
        }
       
        public IActionResult ViewJobs()
        {
            List<Job> jobs = new List<Job>();
            jobs=_jobRepository.GetAllJobs();
            return View(jobs);
        }
        [HttpGet]
        public IActionResult JobDetails(int id)
        {
            Job job1=_jobRepository.GetJobById(id);
            int? userid = job1.client_id;
            User user1 = _userRepository.GetUserById((int)userid);
            JobDetails model = new JobDetails()
            {
                job = job1,
                user = user1
            };
            return View(model);
        }
        [HttpGet]
        public IActionResult SearchJobs(string? query, decimal? minBudget, decimal? maxBudget, List<string>? skills, string skillMode="any", string sort="newest")
        {
            var jobs = _jobRepository.GetAllOpenJobs().AsEnumerable();
            if (!string.IsNullOrWhiteSpace(query)) jobs=jobs.Where(j=>j.title.Contains(query,StringComparison.OrdinalIgnoreCase)||j.description.Contains(query,StringComparison.OrdinalIgnoreCase));
            if (minBudget.HasValue) jobs=jobs.Where(j=>j.budget>=minBudget);
            if (maxBudget.HasValue) jobs=jobs.Where(j=>j.budget<=maxBudget);
            if (skills is { Count: > 0 }) jobs=jobs.Where(j=>skillMode=="all" ? skills.All(s=>j.skillsRequired.Any(x=>x.skill_name.Equals(s,StringComparison.OrdinalIgnoreCase))) : skills.Any(s=>j.skillsRequired.Any(x=>x.skill_name.Equals(s,StringComparison.OrdinalIgnoreCase))));
            jobs=sort switch { "budget_low"=>jobs.OrderBy(j=>j.budget), "budget_high"=>jobs.OrderByDescending(j=>j.budget), "oldest"=>jobs.OrderBy(j=>j.PostedAt), _=>jobs.OrderByDescending(j=>j.PostedAt) };
            return PartialView("_JobsList", jobs);
        }

        [Authorize(Roles="client"), HttpGet]
        public IActionResult Edit(int id)
        {
            var job=_jobRepository.GetJobById(id); if(job is null) return NotFound(); if(job.client_id!=CurrentUserId) return Forbid(); if(job.status!="Open") return BadRequest("Only open jobs can be edited."); return View(job);
        }

        [Authorize(Roles="client"), HttpPost, ValidateAntiForgeryToken]
        public IActionResult Edit(Job model, string skills)
        {
            var job=_jobRepository.GetJobById(model.job_id); if(job is null) return NotFound(); if(job.client_id!=CurrentUserId) return Forbid(); if(job.status!="Open") return BadRequest();
            job.title=model.title.Trim(); job.description=model.description.Trim(); job.budget=model.budget; _jobRepository.UpdateJob(job);
            _jobRepository.ReplaceSkills(job.job_id, skills.Split(',',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries)); return RedirectToAction("ClientDashboard","User");
        }

        [Authorize(Roles="client"), HttpPost, ValidateAntiForgeryToken]
        public IActionResult ChangeStatus(int id, string status)
        {
            var job=_jobRepository.GetJobById(id); if(job is null) return NotFound(); if(job.client_id!=CurrentUserId) return Forbid();
            if(status is not ("Open" or "Closed" or "Cancelled")) return BadRequest(); if(job.status=="Assigned") return BadRequest("Assigned jobs cannot be changed here.");
            _jobRepository.UpdateStatus(id,status); return RedirectToAction("ClientDashboard","User");
        }

        [Authorize(Roles="client"), HttpPost, ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var job=_jobRepository.GetJobById(id); if(job is null) return NotFound(); if(job.client_id!=CurrentUserId) return Forbid(); if(job.status=="Assigned") return BadRequest("Assigned jobs cannot be deleted.");
            _jobRepository.DeleteJob(id); return RedirectToAction("ClientDashboard","User");
        }

        public IActionResult GetAllJobs()
        {
            var jobs = _jobRepository.GetAllJobs();
            return View(jobs);
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}
