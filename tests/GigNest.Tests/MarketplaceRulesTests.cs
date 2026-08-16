using WorkHive.Services;
using Xunit;

namespace GigNest.Tests;

public class MarketplaceRulesTests
{
    [Theory]
    [InlineData("Open", true)] [InlineData("Closed", false)] [InlineData("Assigned", false)]
    public void OnlyOpenJobsCanBeEdited(string status, bool expected) => Assert.Equal(expected, MarketplaceRules.CanEditJob(status));

    [Theory]
    [InlineData("Open", true)] [InlineData("Closed", false)] [InlineData("Assigned", false)]
    public void ApplicationsRequireOpenJobs(string status, bool expected) => Assert.Equal(expected, MarketplaceRules.CanApplyToJob(status));

    [Theory]
    [InlineData("Submitted", true)] [InlineData("Shortlisted", false)] [InlineData("Accepted", false)]
    public void OnlySubmittedProposalsCanBeEdited(string status, bool expected) => Assert.Equal(expected, MarketplaceRules.CanEditProposal(status));

    [Theory]
    [InlineData("Submitted", "Open", true)] [InlineData("Shortlisted", "Open", true)] [InlineData("Rejected", "Open", false)] [InlineData("Submitted", "Closed", false)]
    public void ProposalReviewRequiresReviewableProposalAndOpenJob(string appStatus, string jobStatus, bool expected) => Assert.Equal(expected, MarketplaceRules.CanReviewProposal(appStatus,jobStatus));

    [Fact]
    public void AssignedJobsCannotBeDeleted() => Assert.False(MarketplaceRules.CanDeleteJob("Assigned"));

    [Theory]
    [InlineData("Pending",true)] [InlineData("RevisionRequested",true)] [InlineData("Approved",false)]
    public void DeliverablesFollowMilestoneState(string status,bool expected)=>Assert.Equal(expected,WorkflowRules.CanSubmit(status));

    [Fact]
    public void ContractCompletesOnlyWhenEveryMilestoneIsApproved()=>Assert.True(WorkflowRules.CanComplete(new[]{"Approved","Approved"}));

    [Fact]
    public void EmptyContractCannotComplete()=>Assert.False(WorkflowRules.CanComplete(Array.Empty<string>()));

    [Theory]
    [InlineData(1,1,2,true)] [InlineData(2,1,2,true)] [InlineData(3,1,2,false)]
    public void OnlyParticipantsCanAccessContract(int user,int client,int freelancer,bool expected)=>Assert.Equal(expected,WorkflowRules.CanAccessContract(user,client,freelancer));
}
