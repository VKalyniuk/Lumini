using Kmg.Lumini.Customer.Domain.Subscriptions;
using Kmg.Lumini.Customer.Domain.Subscriptions.Events;

namespace Kmg.Lumini.Customer.Domain.UnitTests.Subscriptions;

public class SubscriptionTests
{
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");

    [Fact]
    public void Create_WithOrganizationAndName_SetsBothAndRaisesSubscriptionCreated()
    {
        var subscription = Subscription.Create(Acme, "Gold");

        subscription.OrganizationId.ShouldBe(Acme);
        subscription.Name.ShouldBe("Gold");
        var created = subscription.DomainEvents.OfType<SubscriptionCreatedDomainEvent>().ShouldHaveSingleItem();
        created.SubscriptionId.ShouldBe(subscription.Id);
        created.OrganizationId.ShouldBe(Acme);
        created.Name.ShouldBe("Gold");
    }

    [Fact]
    public void Create_TrimsTheName()
    {
        Subscription.Create(Acme, "  Gold  ").Name.ShouldBe("Gold");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithEmptyOrWhitespaceName_Throws(string? name)
    {
        Should.Throw<ArgumentException>(() => Subscription.Create(Acme, name!));
    }

    [Fact]
    public void Create_WithNameLongerThanMax_Throws()
    {
        Should.Throw<ArgumentException>(() => Subscription.Create(Acme, new string('a', Subscription.NameMaxLength + 1)));
    }

    [Fact]
    public void Create_WithEmptyOrganizationId_Throws()
    {
        // The organization is Access's and held by value: an empty one would be a subscription
        // that belongs nowhere, which no gate could ever reach.
        Should.Throw<ArgumentException>(() => Subscription.Create(Guid.Empty, "Gold"));
    }

    [Fact]
    public void Create_AssignsANewId()
    {
        var first = Subscription.Create(Acme, "Gold");
        var second = Subscription.Create(Acme, "Gold");

        first.Id.Value.ShouldNotBe(Guid.Empty);
        second.Id.ShouldNotBe(first.Id);
    }

    [Fact]
    public void Rename_WithANewName_ChangesItAndRaisesSubscriptionRenamed()
    {
        var subscription = Subscription.Create(Acme, "Gold");
        subscription.ClearDomainEvents();

        subscription.Rename("Platinum");

        subscription.Name.ShouldBe("Platinum");
        var renamed = subscription.DomainEvents.OfType<SubscriptionRenamedDomainEvent>().ShouldHaveSingleItem();
        renamed.SubscriptionId.ShouldBe(subscription.Id);
        renamed.PreviousName.ShouldBe("Gold");
        renamed.Name.ShouldBe("Platinum");
    }

    [Fact]
    public void Rename_ToTheSameTrimmedName_IsANoOpAndRaisesNothing()
    {
        var subscription = Subscription.Create(Acme, "Gold");
        subscription.ClearDomainEvents();

        subscription.Rename("  Gold ");

        subscription.Name.ShouldBe("Gold");
        subscription.DomainEvents.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Rename_WithEmptyName_Throws(string name)
    {
        var subscription = Subscription.Create(Acme, "Gold");

        Should.Throw<ArgumentException>(() => subscription.Rename(name));
        subscription.Name.ShouldBe("Gold");
    }

    [Fact]
    public void Rename_WithNameLongerThanMax_Throws()
    {
        var subscription = Subscription.Create(Acme, "Gold");

        Should.Throw<ArgumentException>(() => subscription.Rename(new string('a', Subscription.NameMaxLength + 1)));
    }

    [Fact]
    public void Rename_TrimsTheName()
    {
        var subscription = Subscription.Create(Acme, "Gold");

        subscription.Rename("  Platinum  ");

        subscription.Name.ShouldBe("Platinum");
    }

    [Fact]
    public void MarkDeleted_RaisesSubscriptionDeleted()
    {
        var subscription = Subscription.Create(Acme, "Gold");
        subscription.ClearDomainEvents();

        subscription.MarkDeleted();

        var deleted = subscription.DomainEvents.OfType<SubscriptionDeletedDomainEvent>().ShouldHaveSingleItem();
        deleted.SubscriptionId.ShouldBe(subscription.Id);
        deleted.OrganizationId.ShouldBe(Acme);
    }
}
