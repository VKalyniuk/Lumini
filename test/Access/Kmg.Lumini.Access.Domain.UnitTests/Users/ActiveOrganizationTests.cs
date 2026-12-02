using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Domain.Users.Events;

namespace Kmg.Lumini.Access.Domain.UnitTests.Users;

// Where a user stands is asked for, not assumed: at sign-in by the organization they last
// switched to, on every request by the one their session carries. Either request is honoured
// only while it is within reach, so a membership removed since cannot keep somebody standing
// in a branch they no longer belong to.
public class ActiveOrganizationTests
{
    // root -> head office -> branch; elsewhere is a sibling of head office.
    private static readonly OrganizationId Root = new(new Guid("00000000-0000-0000-0000-000000000001"));
    private static readonly OrganizationId HeadOffice = new(new Guid("00000000-0000-0000-0000-00000000000a"));
    private static readonly OrganizationId Branch = new(new Guid("00000000-0000-0000-0000-00000000000b"));
    private static readonly OrganizationId Elsewhere = new(new Guid("00000000-0000-0000-0000-00000000000c"));

    private static readonly IReadOnlyCollection<OrganizationId> HeadOfficeAncestry = [HeadOffice, Root];
    private static readonly IReadOnlyCollection<OrganizationId> BranchAncestry = [Branch, HeadOffice, Root];
    private static readonly IReadOnlyCollection<OrganizationId> ElsewhereAncestry = [Elsewhere, Root];

    private static readonly DateTimeOffset Monday = new(2026, 9, 21, 9, 0, 0, TimeSpan.Zero);

    private static readonly Application Platform =
        Application.Create(Root, ApplicationType.Platform, "Platform", null);

    private static readonly Application Billing =
        Application.Create(Root, ApplicationType.Platform, "Billing", null);

    private static User MemberOfHeadOffice()
    {
        var user = User.Register(Platform, HeadOffice, HeadOfficeAncestry, "Alice", "Johnson", "alice@example.com", "lumini:local", "alice", Monday);
        user.ClearDomainEvents();
        return user;
    }

    [Fact]
    public void ActivateOrganization_WithinReach_RemembersItAndRaisesTheEvent()
    {
        var user = MemberOfHeadOffice();

        user.ActivateOrganization(Platform.Id, HeadOffice, HeadOfficeAncestry);

        var remembered = user.LastActiveOrganizations.ShouldHaveSingleItem();
        remembered.UserId.ShouldBe(user.Id);
        remembered.ApplicationId.ShouldBe(Platform.Id);
        remembered.OrganizationId.ShouldBe(HeadOffice);

        var changed = user.DomainEvents.OfType<ActiveOrganizationChangedDomainEvent>().ShouldHaveSingleItem();
        changed.ApplicationId.ShouldBe(Platform.Id);
        changed.OrganizationId.ShouldBe(HeadOffice);
    }

    [Fact]
    public void ActivateOrganization_ADescendantThatIsNotAMembership_IsAccepted()
    {
        // A member of head office reaches the branch below it without being a member there.
        var user = MemberOfHeadOffice();

        user.ActivateOrganization(Platform.Id, Branch, BranchAncestry);

        user.LastActiveOrganizations.ShouldHaveSingleItem().OrganizationId.ShouldBe(Branch);
    }

    [Fact]
    public void ActivateOrganization_OutsideReach_ThrowsBusinessRule()
    {
        var user = MemberOfHeadOffice();

        Should.Throw<BusinessRuleException>(() => user.ActivateOrganization(Platform.Id, Elsewhere, ElsewhereAncestry));
        Should.Throw<BusinessRuleException>(() => user.ActivateOrganization(Platform.Id, Root, [Root]));

        user.LastActiveOrganizations.ShouldBeEmpty();
        user.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void ActivateOrganization_WhenAlreadyRemembered_IsANoOpWithNoEvent()
    {
        var user = MemberOfHeadOffice();
        user.ActivateOrganization(Platform.Id, Branch, BranchAncestry);
        user.ClearDomainEvents();
        var before = user.Version;

        user.ActivateOrganization(Platform.Id, Branch, BranchAncestry);

        user.DomainEvents.ShouldBeEmpty();
        user.Version.ShouldBe(before);
    }

    [Fact]
    public void ActivateOrganization_InOneApplication_LeavesAnotherApplicationsUntouched()
    {
        var user = MemberOfHeadOffice();
        user.AddMembership(Billing, Elsewhere, ElsewhereAncestry, Monday);
        user.ActivateOrganization(Billing.Id, Elsewhere, ElsewhereAncestry);

        user.ActivateOrganization(Platform.Id, Branch, BranchAncestry);

        user.LastActiveOrganizations.Count.ShouldBe(2);
        user.LastActiveOrganizations.Single(active => active.ApplicationId == Billing.Id)
            .OrganizationId.ShouldBe(Elsewhere);
        user.LastActiveOrganizations.Single(active => active.ApplicationId == Platform.Id)
            .OrganizationId.ShouldBe(Branch);
    }

    [Fact]
    public void ActivateOrganization_WhenItRemembersANewOne_BumpsTheVersion()
    {
        var user = MemberOfHeadOffice();
        user.ActivateOrganization(Platform.Id, HeadOffice, HeadOfficeAncestry);
        var before = user.Version;

        user.ActivateOrganization(Platform.Id, Branch, BranchAncestry);

        user.Version.ShouldBeGreaterThan(before);
        user.LastActiveOrganizations.ShouldHaveSingleItem().OrganizationId.ShouldBe(Branch);
    }
}
