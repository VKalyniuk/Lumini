using System.Net;
using Kmg.Lumini.Platform.Web.Organizations;

namespace Kmg.Lumini.Platform.Web.UnitTests.Organizations;

// What the organization pages say on a failure: a read never tells a refusal from a missing
// organization, and a save or a delete shows what the service said.
public class OrganizationMessagesTests
{
    [Fact]
    public void ForList_Forbidden_SaysTheCallerMayNotSeeOrganizations()
    {
        OrganizationMessages.ForList(HttpStatusCode.Forbidden).ShouldBe("You may not see organizations here.");
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(null)]
    public void ForList_AnyOtherFailure_SaysTheyCouldNotBeLoaded(HttpStatusCode? status)
    {
        OrganizationMessages.ForList(status).ShouldBe("The organizations could not be loaded.");
    }

    [Fact]
    public void ForRead_ForbiddenOrNotFound_DoesNotSayWhich()
    {
        OrganizationMessages.ForRead(HttpStatusCode.Forbidden).ShouldBe(OrganizationMessages.ForRead(HttpStatusCode.NotFound));
        OrganizationMessages.ForRead(HttpStatusCode.NotFound).ShouldBe("This organization does not exist, or is not yours to see.");
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(null)]
    public void ForRead_AnyOtherFailure_SaysItCouldNotBeLoaded(HttpStatusCode? status)
    {
        OrganizationMessages.ForRead(status).ShouldBe("The organization could not be loaded.");
    }

    [Fact]
    public void ForSave_WithAServiceMessage_ShowsIt()
    {
        OrganizationMessages.ForSave("Organization name must not be empty.")
            .ShouldBe("Organization name must not be empty.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void ForSave_WithNoServiceMessage_SaysItCouldNotBeSaved(string? serviceMessage)
    {
        OrganizationMessages.ForSave(serviceMessage).ShouldBe("The organization could not be saved.");
    }

    [Fact]
    public void ForDelete_WithAServiceMessage_ShowsIt()
    {
        OrganizationMessages.ForDelete("An organization with child organizations cannot be deleted.")
            .ShouldBe("An organization with child organizations cannot be deleted.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void ForDelete_WithNoServiceMessage_SaysItCouldNotBeDeleted(string? serviceMessage)
    {
        OrganizationMessages.ForDelete(serviceMessage).ShouldBe("The organization could not be deleted.");
    }
}
