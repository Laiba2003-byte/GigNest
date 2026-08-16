using Microsoft.AspNetCore.Mvc;
using WorkHive.Models;
using WorkHive.Models.Repositories;

namespace WorkHive.Services
{
    public class ApplicationService
    {
        private readonly ApplicationRepository _applicationRepository;
        private readonly JobRepository _jobRepository;
        private readonly WorkflowRepository _workflowRepository;
        private readonly MarketplaceRepository _marketplaceRepository;

        public ApplicationService(ApplicationRepository applicationRepository, JobRepository jobRepository, WorkflowRepository workflowRepository, MarketplaceRepository marketplaceRepository)
        {
            _applicationRepository = applicationRepository;
            _jobRepository = jobRepository;
            _workflowRepository = workflowRepository;
            _marketplaceRepository = marketplaceRepository;
        }
        public async Task UpdateAppStatus(int appId, string newStatus, int clientId)
        {
            await Task.Run(() =>
            {
                Application application = _applicationRepository.GetApplicationById(appId);
                if (application == null)
                {
                    Console.WriteLine($"Application with ID {appId} not found!");
                    return;
                }
                var job = _jobRepository.GetJobById(application.job_id);
                if (job?.client_id != clientId || application.status != "Submitted" || job.status != "Open" ||
                    newStatus is not ("Accepted" or "Rejected"))
                    throw new UnauthorizedAccessException("The application cannot be updated by this user.");
                _applicationRepository.UpdateStatus(appId, newStatus);

                if (newStatus.Equals("Accepted"))
                {
                    _applicationRepository.RejectOtherApplications(application.job_id, appId);
                    _jobRepository.UpdateStatus(application.job_id, "Assigned");
                    var contractId = _workflowRepository.CreateContract(application, job);
                    _marketplaceRepository.AddNotification(application.freelancer_id, $"A contract for {job.title} is ready.", $"/Contract/Details/{contractId}");
                }
            });
        }
    }
}
