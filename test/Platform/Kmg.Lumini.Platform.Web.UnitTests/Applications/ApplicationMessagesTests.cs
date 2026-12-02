using System.Net;
using Kmg.Lumini.Platform.Web.Applications;

namespace Kmg.Lumini.Platform.Web.UnitTests.Applications;

// What the application pages say on a failure: a read never tells a refusal from a missing
// application, and a save shows what the service said.
public class ApplicationMessagesTests
{
    [Fact]
    public void ForRead_ForbiddenOrNotFound_DoesNotSayWhich()
    {
        ApplicationMessages.ForRead(HttpStatusCode.Forbidden).ShouldBe(ApplicationMessages.ForRead(HttpStatusCode.NotFound));
        ApplicationMessages.ForRead(HttpStatusCode.NotFound).ShouldBe("This application does not exist, or is not yours to see.");
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(null)]
    public void ForRead_AnyOtherFailure_SaysItCouldNotBeLoaded(HttpStatusCode? status)
    {
        ApplicationMessages.ForRead(status).ShouldBe("The application could not be loaded.");
    }

    [Fact]
    public void ForSave_WithAServiceMessage_ShowsIt()
    {
        ApplicationMessages.ForSave("Application settings must be valid JSON.")
            .ShouldBe("Application settings must be valid JSON.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void ForSave_WithNoServiceMessage_SaysItCouldNotBeSaved(string? serviceMessage)
    {
        ApplicationMessages.ForSave(serviceMessage).ShouldBe("The application could not be saved.");
    }
}
