using System.Net;
using Kmg.Lumini.Platform.Web.EmailTemplates;

namespace Kmg.Lumini.Platform.Web.UnitTests.EmailTemplates;

public class EmailTemplateMessagesTests
{
    [Fact]
    public void ForList_Forbidden_SaysTheCallerMayNotSeeTemplates()
    {
        EmailTemplateMessages.ForList(HttpStatusCode.Forbidden).ShouldStartWith("You may not see the email templates");
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(null)]
    public void ForList_AnyOtherFailure_SaysTheyCouldNotBeLoaded(HttpStatusCode? status)
    {
        EmailTemplateMessages.ForList(status).ShouldBe("The email templates could not be loaded.");
    }

    [Fact]
    public void ForRead_ForbiddenOrNotFound_DoesNotSayWhich()
    {
        EmailTemplateMessages.ForRead(HttpStatusCode.Forbidden)
            .ShouldBe(EmailTemplateMessages.ForRead(HttpStatusCode.NotFound));
    }

    [Fact]
    public void ForSave_WithAServiceMessage_ShowsIt()
    {
        const string reason = "The plain-text body must hold {{Link}}: an email without its link is no use.";

        EmailTemplateMessages.ForSave(reason).ShouldBe(reason);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ForSave_WithNoServiceMessage_SaysItCouldNotBeSaved(string? serviceMessage)
    {
        EmailTemplateMessages.ForSave(serviceMessage).ShouldBe("The email template could not be saved.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void ForRemoveOverride_WithNoServiceMessage_SaysItCouldNotBeRemoved(string? serviceMessage)
    {
        EmailTemplateMessages.ForRemoveOverride(serviceMessage).ShouldBe("The override could not be removed.");
    }
}
