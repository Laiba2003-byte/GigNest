namespace WorkHive.Services;

public static class MarketplaceRules
{
    public static bool CanEditJob(string status) => status == "Open";
    public static bool CanDeleteJob(string status) => status is not "Assigned";
    public static bool CanApplyToJob(string status) => status == "Open";
    public static bool CanEditProposal(string status) => status == "Submitted";
    public static bool CanReviewProposal(string applicationStatus, string jobStatus) =>
        (applicationStatus is "Submitted" or "Shortlisted") && jobStatus == "Open";
    public static bool IsValidReviewStatus(string status) => status is "Shortlisted" or "Accepted" or "Rejected";
}
