namespace WorkHive.Services;

public static class WorkflowRules
{
    public static bool CanSubmit(string milestoneStatus)=>milestoneStatus is "Pending" or "RevisionRequested" or "Submitted";
    public static bool CanReviewSubmission(string milestoneStatus)=>milestoneStatus=="Submitted";
    public static bool CanComplete(IEnumerable<string> milestoneStatuses)=>milestoneStatuses.Any()&&milestoneStatuses.All(s=>s=="Approved");
    public static bool CanReviewContract(string contractStatus,bool alreadyReviewed)=>contractStatus=="Completed"&&!alreadyReviewed;
    public static bool CanAccessContract(int userId,int clientId,int freelancerId)=>userId==clientId||userId==freelancerId;
}
