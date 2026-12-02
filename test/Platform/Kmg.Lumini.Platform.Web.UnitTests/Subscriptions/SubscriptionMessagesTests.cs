using System.Net;
using Kmg.Lumini.Platform.Web.Subscriptions;

namespace Kmg.Lumini.Platform.Web.UnitTests.Subscriptions;

// What the subscription pages say on a failure: a read never tells a refusal from a missing
// subscription, and a save or a delete shows what the service said.
public class SubscriptionMessagesTests
{
    [Fact]
    public void ForList_Forbidden_SaysTheCallerMayNotSeeSubscriptions()
    {
        SubscriptionMessages.ForList(HttpStatusCode.Forbidden).ShouldBe("You may not see subscriptions here.");
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(null)]
    public void ForList_AnyOtherFailure_SaysTheyCouldNotBeLoaded(HttpStatusCode? status)
    {
        SubscriptionMessages.ForList(status).ShouldBe("The subscriptions could not be loaded.");
    }

    [Fact]
    public void ForRead_ForbiddenOrNotFound_DoesNotSayWhich()
    {
        SubscriptionMessages.ForRead(HttpStatusCode.Forbidden).ShouldBe(SubscriptionMessages.ForRead(HttpStatusCode.NotFound));
        SubscriptionMessages.ForRead(HttpStatusCode.NotFound).ShouldBe("This subscription does not exist, or is not yours to see.");
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(null)]
    public void ForRead_AnyOtherFailure_SaysItCouldNotBeLoaded(HttpStatusCode? status)
    {
        SubscriptionMessages.ForRead(status).ShouldBe("The subscription could not be loaded.");
    }

    [Fact]
    public void ForSave_WithAServiceMessage_ShowsIt()
    {
        SubscriptionMessages.ForSave("Subscription name must not be empty.").ShouldBe("Subscription name must not be empty.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void ForSave_WithNoServiceMessage_SaysItCouldNotBeSaved(string? serviceMessage)
    {
        SubscriptionMessages.ForSave(serviceMessage).ShouldBe("The subscription could not be saved.");
    }

    [Fact]
    public void ForDelete_WithAServiceMessage_ShowsIt()
    {
        SubscriptionMessages.ForDelete("Write access over Subscription is required.")
            .ShouldBe("Write access over Subscription is required.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void ForDelete_WithNoServiceMessage_SaysItCouldNotBeDeleted(string? serviceMessage)
    {
        SubscriptionMessages.ForDelete(serviceMessage).ShouldBe("The subscription could not be deleted.");
    }
}
