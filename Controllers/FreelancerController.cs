using Microsoft.AspNetCore.Mvc;
using WorkHive.Models.Repositories;
using WorkHive.Models;
using System.Reflection;
using WorkHive.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace WorkHive.Controllers
{
    public class FreelancerController : Controller
    {
        private readonly FreelancerRepository _freelancerRepository;
        private readonly ApplicationRepository _applicationRepository;
        private readonly JobRepository _jobRepository;
       private readonly IWebHostEnvironment Environment;

         public FreelancerController(IWebHostEnvironment environment, FreelancerRepository freelancerRepository, ApplicationRepository applicationRepository, JobRepository jobRepository)
         {
             Environment = environment;
             _freelancerRepository = freelancerRepository;
             _applicationRepository = applicationRepository;
             _jobRepository = jobRepository;
         }

        public IActionResult Index()
        {
            return View();
        }

        private List<ApplicationDetails> getApplicationsByFreelancer()
        {
            List<ApplicationDetails> applications = new List<ApplicationDetails>();
            List<Application> apps = new List<Application>();
            int freelancer_id = CurrentUserId;
            apps = _applicationRepository.GetAppsByFreelancerId(freelancer_id);

            foreach (Application app in apps)
            {
                Job job = _jobRepository.GetJobById(app.job_id);
                ApplicationDetails applicationDetails = new ApplicationDetails()
                {
                    application = app,
                    Job = job
                };
                applications.Add(applicationDetails);
            }
            return applications;
        }
        private List<Job> getJobsForFreelancer()
        {
            int freelancer_id = CurrentUserId;
            List<string> freelancerSkills=_freelancerRepository.GetSkillNamesByFreelancerId(freelancer_id).ToList();
            List<Job> jobs=_jobRepository.SearchJobsByAnyOfSkills(freelancerSkills);
            return jobs;
        }
        [Authorize(Roles = "freelancer")]
        public IActionResult FreelancerDashboard()
        {
            List<ApplicationDetails>applications=getApplicationsByFreelancer(); 
            ViewBag.Model1 = applications;
            List<Job> jobs=getJobsForFreelancer();
            ViewBag.Model2 = jobs;
            return View();
        }
        [Authorize(Roles = "freelancer")]
         public IActionResult Profile()
        {
            int id = CurrentUserId;
            Freelancer freelancer = new Freelancer();
            freelancer = _freelancerRepository.GetFreelancerById(id);
            return View(freelancer);
        }
       
        [Authorize(Roles = "freelancer")]
        public IActionResult CreateFreelancer()
        {
            return View();
        }

        //[HttpPost]
        //public IActionResult CreateFreelancer(Freelancer model)
        //{
        //    if (model.skills == null || model.skills.Count < 2 || model.skills.Count > 5)
        //    {
        //        ViewBag.Error = "Please add between 2 and 5 skills.";
        //        return View("CreateFreelancer", model);
        //    }

        //    foreach (var skill in model.skills)
        //    {
        //        skill.freelancer_id = model.FreelancerId; // Assign the freelancer ID to each skill
        //    }

        //    _freelancerRepository.CreateFreelancer(model);
        //    ViewBag.Success = "Freelancer profile created successfully!";
        //    return RedirectToAction("Index","Home");
        //}

        [Authorize(Roles = "freelancer"), HttpPost, ValidateAntiForgeryToken]
        public IActionResult CreateFreelancer(IFormFile ProfilePic, string Name, string Description, string Language, string LanguageLevel, string PortfolioLink, string Phone, List<Skill> skills)
        {
            if (skills == null || skills.Count < 1 || skills.Count > 5)
            {
                ViewBag.Error = "Please add between 1 and 5 skills.";
                return View("CreateFreelancer");
            }
            string wwwPath = this.Environment.WebRootPath;
            string path = Path.Combine(wwwPath, "Uploads");

            // Ensure the Uploads folder exists
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }

            string? uploadedFilePath = null;
            if (ProfilePic != null)
            {
                const long maxFileSize = 5 * 1024 * 1024;
                var allowedTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["image/jpeg"] = ".jpg", ["image/png"] = ".png", ["image/webp"] = ".webp"
                };
                if (ProfilePic.Length <= 0 || ProfilePic.Length > maxFileSize ||
                    !allowedTypes.TryGetValue(ProfilePic.ContentType, out var extension) ||
                    !HasValidImageSignature(ProfilePic, extension))
                {
                    ViewBag.Error = "Profile picture must be a JPG, PNG, or WebP image no larger than 5 MB.";
                    return View("CreateFreelancer");
                }
                var fileName = $"{Guid.NewGuid():N}{extension}";

                // Save using absolute path but store a relative path with a leading '/'
                string absoluteFilePath = Path.Combine(path, fileName);
                uploadedFilePath = Path.Combine("/Uploads", fileName); // Added leading '/'

                using (var stream = new FileStream(absoluteFilePath, FileMode.Create))
                {
                    ProfilePic.CopyTo(stream);
                }
            }

            Freelancer model = new Freelancer();
            model.FreelancerId = CurrentUserId;
            model.Name = Name;
            model.Description = Description;
            model.Language = Language;
            model.LanguageLevel = LanguageLevel;
            model.PortfolioLink = PortfolioLink;
            model.Phone = Phone;
            model.ProfilePic = uploadedFilePath;
            foreach (Skill skill in skills)
            {
                model.skills.Add(skill);
            }
            _freelancerRepository.CreateFreelancer(model);
            ViewBag.Success = "Freelancer profile created successfully!";
            return RedirectToAction("Index", "Home");
        }
        [HttpGet]
        public IActionResult Search(string? searchQuery, string? language, string? level, string sort="name")
        {
            var freelancers = _freelancerRepository.GetAllFreelancers().AsEnumerable();
            if(!string.IsNullOrWhiteSpace(searchQuery)) freelancers=freelancers.Where(f=>f.Name.Contains(searchQuery,StringComparison.OrdinalIgnoreCase)||(f.Description?.Contains(searchQuery,StringComparison.OrdinalIgnoreCase)??false)||f.skills.Any(s=>s.skill_name.Contains(searchQuery,StringComparison.OrdinalIgnoreCase)));
            if(!string.IsNullOrWhiteSpace(language)) freelancers=freelancers.Where(f=>f.Language.Equals(language,StringComparison.OrdinalIgnoreCase));
            if(!string.IsNullOrWhiteSpace(level)) freelancers=freelancers.Where(f=>f.skills.Any(s=>s.experience_level.Equals(level,StringComparison.OrdinalIgnoreCase)));
            freelancers=sort=="experience" ? freelancers.OrderByDescending(f=>f.skills.Count(s=>s.experience_level.Equals("Expert",StringComparison.OrdinalIgnoreCase))) : freelancers.OrderBy(f=>f.Name);
            return PartialView("_FreelancersList", freelancers.ToList());
        }
        [HttpGet]
        public IActionResult SearchFreelancers(string searchQuery)
        {
            var freelancers = string.IsNullOrWhiteSpace(searchQuery) ? _freelancerRepository.GetAllFreelancers() : _freelancerRepository.GetFreelancersBySkill(searchQuery);
            return View(freelancers);
        }

        [HttpGet]
        public IActionResult FreelancerDetails(int freelancerId)
        {
           Freelancer freelancer = _freelancerRepository.GetFreelancerById(freelancerId);
           return View(freelancer);
        }
        public IActionResult ViewFreelancers()
        {
           List<Freelancer>frees= _freelancerRepository.GetAllFreelancers();
            return View(frees);
        }
        [Authorize(Roles = "freelancer"), HttpGet]
        public IActionResult UpdateProfile()
        {
            int id = CurrentUserId;
            Freelancer freelancer = new Freelancer();
            freelancer = _freelancerRepository.GetFreelancerById((int)id);
            return View(freelancer);
        } 
        [Authorize(Roles = "freelancer"), HttpPost, ValidateAntiForgeryToken]
        public IActionResult UpdateProfile(Freelancer freelancer)
        {
            freelancer.FreelancerId = CurrentUserId;
            _freelancerRepository.UpdateFreelancer(freelancer);
            return RedirectToAction("Profile");  
        }
        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        private static bool HasValidImageSignature(IFormFile file, string extension)
        {
            Span<byte> header = stackalloc byte[12];
            using var stream = file.OpenReadStream();
            var bytesRead = stream.Read(header);
            if (bytesRead < 4) return false;
            return extension switch
            {
                ".jpg" => header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
                ".png" => header[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
                ".webp" => bytesRead >= 12 && header[..4].SequenceEqual("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8),
                _ => false
            };
        }
    }
}
