using System.Net;
using Kmg.Lumini.Platform.Web.Roles;

namespace Kmg.Lumini.Platform.Web.UnitTests.Roles;

// What the role pages say on a failure: a read never tells a refusal from a missing role,
// and a save shows what the service said.
public class RoleMessagesTests
{
    [Fact]
    public void ForRead_ForbiddenOrNotFound_DoesNotSayWhich()
    {
        RoleMessages.ForRead(HttpStatusCode.Forbidden).ShouldBe(RoleMessages.ForRead(HttpStatusCode.NotFound));
        RoleMessages.ForRead(HttpStatusCode.NotFound).ShouldBe("This role does not exist, or is not yours to see.");
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(null)]
    public void ForRead_AnyOtherFailure_SaysItCouldNotBeLoaded(HttpStatusCode? status)
    {
        RoleMessages.ForRead(status).ShouldBe("The role could not be loaded.");
    }

    [Fact]
    public void ForSave_WithAServiceMessage_ShowsIt()
    {
        RoleMessages.ForSave("A role cannot grant access the caller does not hold.")
            .ShouldBe("A role cannot grant access the caller does not hold.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void ForSave_WithNoServiceMessage_SaysItCouldNotBeSaved(string? serviceMessage)
    {
        RoleMessages.ForSave(serviceMessage).ShouldBe("The role could not be saved.");
    }
}
