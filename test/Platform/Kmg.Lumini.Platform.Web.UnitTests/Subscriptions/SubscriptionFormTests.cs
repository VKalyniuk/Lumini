using Kmg.Lumini.Customer.Sdk.Subscriptions;
using Kmg.Lumini.Platform.Web.Subscriptions;

namespace Kmg.Lumini.Platform.Web.UnitTests.Subscriptions;

// The subscription page's field: what is sent from what was typed, and when Save can be pressed.
public class SubscriptionFormTests
{
    private static readonly Guid Id = new("51000000-0000-0000-0000-000000000001");
    private static readonly Guid OrganizationId = new("0a000000-0000-0000-0000-000000000001");

    [Fact]
    public void FromSubscription_Always_CopiesTheName()
    {
        SubscriptionForm.FromSubscription(new SubscriptionDto(Id, OrganizationId, "Gold")).Name.ShouldBe("Gold");
    }

    [Fact]
    public void ToCreateCommand_Always_NamesNoOrganization()
    {
        // Created where the caller stands: the service resolves null to the active organization.
        new SubscriptionForm { Name = "Gold" }.ToCreateCommand().OrganizationId.ShouldBeNull();
    }

    [Fact]
    public void ToCreateCommand_Always_TrimsTheName()
    {
        new SubscriptionForm { Name = "  Gold  " }.ToCreateCommand().Name.ShouldBe("Gold");
    }

    [Fact]
    public void ToUpdateCommand_Always_TrimsTheName()
    {
        var command = new SubscriptionForm { Name = "  Platinum " }.ToUpdateCommand(Id);

        command.Id.ShouldBe(Id);
        command.Name.ShouldBe("Platinum");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CanSave_WithABlankName_IsFalse(string name)
    {
        new SubscriptionForm { Name = name }.CanSave().ShouldBeFalse();
    }

    [Fact]
    public void CanSave_WithAName_IsTrue()
    {
        new SubscriptionForm { Name = "Gold" }.CanSave().ShouldBeTrue();
    }
}
