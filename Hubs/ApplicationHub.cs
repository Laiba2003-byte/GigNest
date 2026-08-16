using Microsoft.AspNetCore.SignalR;
using WorkHive.Services;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
namespace WorkHive.Hubs
{
    [Authorize(Roles = "client")]
    public class ApplicationHub:Hub
    {
        private readonly ApplicationService _applicationService;

        public ApplicationHub(ApplicationService applicationService)
        {
            _applicationService = applicationService;
        }
       
        public async Task UpdateApplicationStatus(int appID, string newStatus)
        {
            try
            {
                var clientId = int.Parse(Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!);
                await _applicationService.UpdateAppStatus(appID, newStatus, clientId);
                await Clients.User(clientId.ToString()).SendAsync("ReceiveUpdate", appID, newStatus);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in UpdateApplicationStatus: {ex.Message}");
                throw; // This will help debug the exact cause
            }
        }

    }
}
