using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using WorkHive.Models.Repositories;

namespace WorkHive.Hubs;

[Authorize]
public class ContractChatHub : Hub
{
    private readonly WorkflowRepository _workflow;
    public ContractChatHub(WorkflowRepository workflow)=>_workflow=workflow;
    private int UserId=>int.Parse(Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private static string Group(int id)=>$"contract-{id}";
    public async Task JoinContract(int contractId){if(!_workflow.IsParticipant(contractId,UserId))throw new HubException("Access denied.");await Groups.AddToGroupAsync(Context.ConnectionId,Group(contractId));}
    public async Task SendMessage(int contractId,string message){message=message?.Trim()??string.Empty;if(message.Length is 0 or >2000)throw new HubException("Invalid message.");if(!_workflow.IsParticipant(contractId,UserId))throw new HubException("Access denied.");_workflow.SaveMessage(contractId,UserId,message);var name=Context.User!.Identity!.Name??"User";await Clients.Group(Group(contractId)).SendAsync("ReceiveMessage",name,message,DateTime.UtcNow);}
}
