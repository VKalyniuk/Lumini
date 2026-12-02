using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Domain.Users.Events;

namespace Kmg.Lumini.Access.Domain.UnitTests.Users;

// A membership is where a user stands in an application and the root of what they reach
// there. The invariant everything else leans on: at most one membership per user and
// application, so "where is this user in that application" always has one answer.
public class UserMembershipTests
{
    // root -> head office -> branch; elsewhere is a sibling of head office.
    private static readonly OrganizationId Root = new(new Guid("00000000-0000-0000-0000-000000000001"));
    private static readonly OrganizationId HeadOffice = new(new Guid("00000000-0000-0000-0000-00000000000a"));
    private static readonly OrganizationId Branch = new(new Guid("00000000-0000-0000-0000-00000000000b"));
    private static readonly OrganizationId Elsewhere = new(new Guid("00000000-0000-0000-0000-00000000000c"));

    private static readonly DateTimeOffset Monday = new(2026, 9, 21, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Tuesday = Monday.AddDays(1);

    private static readonly Application Platform =
        Application.Create(Root, ApplicationType.Platform, "Platform", null);

    private static readonly Application Billing =
        Application.Create(Root, ApplicationType.Platform, "Billing", null);

    // Installed in head office, so only head office and what lies below it qualify.
    private static readonly Application HeadOfficeApp =
        Application.Create(HeadOffice, ApplicationType.Platform, "Head office app", null);

    private static IReadOnlyCollection<OrganizationId> AncestryOf(OrganizationId organization)
    {
        if (organization == Root)
        {
            return [Root];
        }

        if (organization == HeadOffice)
        {
            return [HeadOffice, Root];
        }

        if (organization == Branch)
        {
            return [Branch, HeadOffice, Root];
        }

        return [organization, Root];
    }

    // A user is always a member of something: every user here starts as a member of the
    // Signup application at the root, and the tests look at the other applications.
    private static readonly Application Signup =
        Application.Create(Root, ApplicationType.Platform, "Signup", null);

    private static User NewUser()
    {
        var user = User.Register(Signup, Root, [Root], "Alice", "Johnson", "alice@example.com", "lumini:local", "alice", Monday);
        user.ClearDomainEvents();
        return user;
    }

    private static List<UserMembership> Others(User user) =>
        user.Memberships.Where(membership => membership.ApplicationId != Signup.Id).ToList();

    private static void Join(User user, Application application, OrganizationId organization, DateTimeOffset at) =>
        user.AddMembership(application, organization, AncestryOf(organization), at);

    [Fact]
    public void AddMembership_FirstInAnApplication_RecordsItAndRaisesUserJoinedOrganization()
    {
        var user = NewUser();

        Join(user, Platform, HeadOffice, Monday);

        var membership = Others(user).ShouldHaveSingleItem();
        membership.UserId.ShouldBe(user.Id);
        membership.ApplicationId.ShouldBe(Platform.Id);
        membership.OrganizationId.ShouldBe(HeadOffice);
        membership.JoinedAt.ShouldBe(Monday);

        var joined = user.DomainEvents.OfType<UserJoinedOrganizationDomainEvent>().ShouldHaveSingleItem();
        joined.UserId.ShouldBe(user.Id);
        joined.ApplicationId.ShouldBe(Platform.Id);
        joined.OrganizationId.ShouldBe(HeadOffice);
    }

    [Fact]
    public void AddMembership_AtTheApplicationsOrganization_IsAccepted()
    {
        var user = NewUser();

        Join(user, HeadOfficeApp, HeadOffice, Monday);

        Others(user).ShouldHaveSingleItem().OrganizationId.ShouldBe(HeadOffice);
    }

    [Fact]
    public void AddMembership_BelowTheApplicationsOrganization_IsAccepted()
    {
        var user = NewUser();

        Join(user, HeadOfficeApp, Branch, Monday);

        Others(user).ShouldHaveSingleItem().OrganizationId.ShouldBe(Branch);
    }

    [Fact]
    public void AddMembership_OutsideTheApplicationsOrganization_ThrowsBusinessRule()
    {
        var user = NewUser();

        Should.Throw<BusinessRuleException>(() => Join(user, HeadOfficeApp, Elsewhere, Monday));

        Others(user).ShouldBeEmpty();
        user.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void AddMembership_WhenItAddsOne_BumpsTheVersion()
    {
        var user = NewUser();
        var before = user.Version;

        Join(user, Platform, HeadOffice, Monday);

        user.Version.ShouldBeGreaterThan(before);
    }

    // Wherever the membership held is, and whichever organization is asked for: changing
    // where a user is in an application is a move, never a second add.
    [Fact]
    public void AddMembership_WhenTheUserIsAlreadyAMemberOfTheApplication_ThrowsBusinessRule()
    {
        var user = NewUser();
        Join(user, Platform, HeadOffice, Monday);
        user.ClearDomainEvents();
        var before = user.Version;

        var sameOrganization = Should.Throw<BusinessRuleException>(() => Join(user, Platform, HeadOffice, Tuesday));
        var otherOrganization = Should.Throw<BusinessRuleException>(() => Join(user, Platform, Elsewhere, Tuesday));

        sameOrganization.Message.ShouldBe("The user is already a member of this application.");
        otherOrganization.Message.ShouldBe("The user is already a member of this application.");
        Others(user).ShouldHaveSingleItem().OrganizationId.ShouldBe(HeadOffice);
        user.DomainEvents.ShouldBeEmpty();
        user.Version.ShouldBe(before);
    }

    [Fact]
    public void AddMembership_WhenDuplicateAndOutsideTheApplicationsOrganization_ThrowsForTheDuplicate()
    {
        var user = NewUser();
        Join(user, HeadOfficeApp, HeadOffice, Monday);

        var thrown = Should.Throw<BusinessRuleException>(() => Join(user, HeadOfficeApp, Elsewhere, Tuesday));

        thrown.Message.ShouldBe("The user is already a member of this application.");
    }

    [Fact]
    public void AddMembership_InAnotherApplication_AddsASecondMembership()
    {
        var user = NewUser();
        Join(user, Platform, HeadOffice, Monday);

        Join(user, Billing, Elsewhere, Tuesday);

        Others(user).Count.ShouldBe(2);
        user.Memberships.Single(membership => membership.ApplicationId == Platform.Id).OrganizationId.ShouldBe(HeadOffice);
        user.Memberships.Single(membership => membership.ApplicationId == Billing.Id).OrganizationId.ShouldBe(Elsewhere);
    }

    [Fact]
    public void RemoveMembership_WhenNotHeld_IsANoOpWithNoEvent()
    {
        var user = NewUser();
        Join(user, Platform, HeadOffice, Monday);
        user.ClearDomainEvents();
        var before = user.Version;

        user.RemoveMembership(Billing.Id);

        Others(user).ShouldHaveSingleItem();
        user.DomainEvents.ShouldBeEmpty();
        user.Version.ShouldBe(before);
    }

    [Fact]
    public void RemoveMembership_WhenHeld_RaisesUserLeftOrganizationAndBumpsTheVersion()
    {
        var user = NewUser();
        Join(user, Platform, HeadOffice, Monday);
        user.ClearDomainEvents();
        var before = user.Version;

        user.RemoveMembership(Platform.Id);

        Others(user).ShouldBeEmpty();
        var left = user.DomainEvents.OfType<UserLeftOrganizationDomainEvent>().ShouldHaveSingleItem();
        left.UserId.ShouldBe(user.Id);
        left.ApplicationId.ShouldBe(Platform.Id);
        left.OrganizationId.ShouldBe(HeadOffice);
        user.Version.ShouldBeGreaterThan(before);
    }

    [Fact]
    public void RemoveMembership_InOneApplication_LeavesAnotherApplicationUntouched()
    {
        var user = NewUser();
        Join(user, Platform, HeadOffice, Monday);
        Join(user, Billing, Elsewhere, Tuesday);

        user.RemoveMembership(Platform.Id);

        Others(user).ShouldHaveSingleItem().ApplicationId.ShouldBe(Billing.Id);
    }

    [Fact]
    public void Reaches_WhenAMembershipIsTheTarget_IsTrue()
    {
        var user = NewUser();
        Join(user, Platform, HeadOffice, Monday);

        user.Reaches(Platform.Id, AncestryOf(HeadOffice)).ShouldBeTrue();
    }

    [Fact]
    public void Reaches_WhenAMembershipIsAnAncestorOfTheTarget_IsTrue()
    {
        var user = NewUser();
        Join(user, Platform, HeadOffice, Monday);

        user.Reaches(Platform.Id, AncestryOf(Branch)).ShouldBeTrue();
    }

    [Fact]
    public void Reaches_WhenTheMembershipIsInAnotherApplication_IsFalse()
    {
        var user = NewUser();
        Join(user, Billing, HeadOffice, Monday);

        user.Reaches(Platform.Id, AncestryOf(Branch)).ShouldBeFalse();
    }

    [Fact]
    public void Reaches_WhenNoMembershipIsOnTheTargetsPath_IsFalse()
    {
        var user = NewUser();
        Join(user, Platform, Branch, Monday);

        // Reach runs down the tree, never up: a member of the branch does not reach head office.
        user.Reaches(Platform.Id, AncestryOf(HeadOffice)).ShouldBeFalse();
        user.Reaches(Platform.Id, AncestryOf(Elsewhere)).ShouldBeFalse();
    }

    private static void Assign(User user, Application application, Role role) =>
        user.AssignRole(
            application.Id,
            role,
            AncestryOf(role.OrganizationId),
            AncestryOf(user.Memberships.Single(membership => membership.ApplicationId == application.Id).OrganizationId));

    private static User MemberOfHeadOffice()
    {
        var user = NewUser();
        Join(user, Platform, HeadOffice, Monday);
        user.ClearDomainEvents();
        return user;
    }

    [Fact]
    public void AssignRole_FromTheMembershipOrganization_Assigns()
    {
        var user = MemberOfHeadOffice();
        var role = Role.Create(HeadOffice, "Auditor");

        Assign(user, Platform, role);

        var assignment = user.Roles.ShouldHaveSingleItem();
        assignment.UserId.ShouldBe(user.Id);
        assignment.ApplicationId.ShouldBe(Platform.Id);
        assignment.RoleId.ShouldBe(role.Id);
    }

    [Fact]
    public void AssignRole_FromAnAncestorOfTheMembershipOrganization_Assigns()
    {
        var user = MemberOfHeadOffice();
        var role = Role.Create(Root, "Auditor");

        Assign(user, Platform, role);

        user.Roles.ShouldHaveSingleItem().RoleId.ShouldBe(role.Id);
    }

    [Fact]
    public void AssignRole_FromADescendantOfTheMembershipOrganization_Assigns()
    {
        var user = MemberOfHeadOffice();
        var role = Role.Create(Branch, "Branch clerk");

        Assign(user, Platform, role);

        user.Roles.ShouldHaveSingleItem().RoleId.ShouldBe(role.Id);
    }

    [Fact]
    public void AssignRole_FromASibling_ThrowsBusinessRule()
    {
        // Elsewhere is neither above nor below head office: off the membership's line.
        var user = MemberOfHeadOffice();
        var role = Role.Create(Elsewhere, "Auditor");

        Should.Throw<BusinessRuleException>(() => Assign(user, Platform, role));

        user.Roles.ShouldBeEmpty();
        user.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void AssignRole_WithoutAMembershipInTheApplication_ThrowsBusinessRule()
    {
        var user = MemberOfHeadOffice();
        var role = Role.Create(HeadOffice, "Auditor");

        Should.Throw<BusinessRuleException>(
            () => user.AssignRole(Billing.Id, role, AncestryOf(HeadOffice), AncestryOf(HeadOffice)));

        user.Roles.ShouldBeEmpty();
    }

    [Fact]
    public void AssignRole_TheSameRoleOnTwoMemberships_HoldsItOnEach()
    {
        var user = MemberOfHeadOffice();
        Join(user, Billing, HeadOffice, Tuesday);
        var role = Role.Create(HeadOffice, "Auditor");

        Assign(user, Platform, role);
        Assign(user, Billing, role);
        Assign(user, Billing, role);

        user.Roles.Count.ShouldBe(2);
        user.Roles.Select(assignment => assignment.ApplicationId).ShouldBe([Platform.Id, Billing.Id], ignoreOrder: true);
    }

    [Fact]
    public void AssignRole_Always_RaisesAssignedWithTheApplication()
    {
        var user = MemberOfHeadOffice();
        var role = Role.Create(HeadOffice, "Auditor");

        Assign(user, Platform, role);

        var assigned = user.DomainEvents.OfType<RoleAssignedToUserDomainEvent>().ShouldHaveSingleItem();
        assigned.UserId.ShouldBe(user.Id);
        assigned.ApplicationId.ShouldBe(Platform.Id);
        assigned.RoleId.ShouldBe(role.Id);
    }

    // A role racing a move of its membership must not both commit: the version is what
    // makes the second of them fail.
    [Fact]
    public void AssignRole_WhenNotYetHeld_IncrementsVersion()
    {
        var user = MemberOfHeadOffice();
        var role = Role.Create(HeadOffice, "Auditor");
        var before = user.Version;

        Assign(user, Platform, role);
        var afterFirst = user.Version;
        Assign(user, Platform, role);

        afterFirst.ShouldBeGreaterThan(before);
        user.Version.ShouldBe(afterFirst);
    }

    [Fact]
    public void RemoveRole_WithTheRoleOnTwoMemberships_RemovesItFromThatMembershipOnly()
    {
        var user = MemberOfHeadOffice();
        Join(user, Billing, HeadOffice, Tuesday);
        var role = Role.Create(HeadOffice, "Auditor");
        Assign(user, Platform, role);
        Assign(user, Billing, role);

        user.RemoveRole(Platform.Id, role.Id);

        user.Roles.ShouldHaveSingleItem().ApplicationId.ShouldBe(Billing.Id);
    }

    [Fact]
    public void RemoveRole_WhenHeld_RaisesRemovedWithTheApplication()
    {
        var user = MemberOfHeadOffice();
        var role = Role.Create(HeadOffice, "Auditor");
        Assign(user, Platform, role);
        user.ClearDomainEvents();

        user.RemoveRole(Platform.Id, role.Id);

        var removed = user.DomainEvents.OfType<RoleRemovedFromUserDomainEvent>().ShouldHaveSingleItem();
        removed.UserId.ShouldBe(user.Id);
        removed.ApplicationId.ShouldBe(Platform.Id);
        removed.RoleId.ShouldBe(role.Id);
    }

    [Fact]
    public void RemoveRole_WhenNotHeld_IsANoOp()
    {
        var user = MemberOfHeadOffice();
        Assign(user, Platform, Role.Create(HeadOffice, "Auditor"));
        user.ClearDomainEvents();
        var before = user.Version;

        user.RemoveRole(Platform.Id, RoleId.New());

        user.Roles.ShouldHaveSingleItem();
        user.DomainEvents.ShouldBeEmpty();
        user.Version.ShouldBe(before);
    }

    [Fact]
    public void RemoveRole_WhenHeld_IncrementsVersion()
    {
        var user = MemberOfHeadOffice();
        var role = Role.Create(HeadOffice, "Auditor");
        Assign(user, Platform, role);
        var before = user.Version;

        user.RemoveRole(Platform.Id, role.Id);

        user.Version.ShouldBeGreaterThan(before);
    }

    // A role lives on its membership: ending the membership takes its roles with it, and
    // says so for each one.
    [Fact]
    public void RemoveMembership_WithRoles_RaisesRoleRemovedForEach()
    {
        var user = MemberOfHeadOffice();
        Join(user, Billing, HeadOffice, Tuesday);
        var auditor = Role.Create(HeadOffice, "Auditor");
        var clerk = Role.Create(Branch, "Clerk");
        Assign(user, Platform, auditor);
        Assign(user, Platform, clerk);
        Assign(user, Billing, auditor);
        user.ClearDomainEvents();

        user.RemoveMembership(Platform.Id);

        user.Roles.ShouldHaveSingleItem().ApplicationId.ShouldBe(Billing.Id);
        var removed = user.DomainEvents.OfType<RoleRemovedFromUserDomainEvent>().ToList();
        removed.Select(@event => @event.RoleId).ShouldBe([auditor.Id, clerk.Id], ignoreOrder: true);
        removed.ShouldAllBe(@event => @event.ApplicationId == Platform.Id);
    }

    private static Dictionary<RoleId, IReadOnlyCollection<OrganizationId>> Ancestries(params Role[] roles) =>
        roles.ToDictionary(role => role.Id, role => AncestryOf(role.OrganizationId));

    private static void Move(User user, OrganizationId target, params Role[] held) =>
        user.MoveMembership(Platform, target, AncestryOf(target), Ancestries(held));

    [Fact]
    public void MoveMembership_ToADifferentOrganization_ChangesTheOrganizationAndRaisesMoved()
    {
        var user = MemberOfHeadOffice();

        Move(user, Branch);

        Others(user).ShouldHaveSingleItem().OrganizationId.ShouldBe(Branch);
        var moved = user.DomainEvents.OfType<UserMembershipMovedDomainEvent>().ShouldHaveSingleItem();
        moved.UserId.ShouldBe(user.Id);
        moved.ApplicationId.ShouldBe(Platform.Id);
        moved.From.ShouldBe(HeadOffice);
        moved.To.ShouldBe(Branch);
    }

    [Fact]
    public void MoveMembership_ToTheSameOrganization_IsANoOp()
    {
        var user = MemberOfHeadOffice();
        var before = user.Version;

        Move(user, HeadOffice);

        Others(user).ShouldHaveSingleItem().OrganizationId.ShouldBe(HeadOffice);
        user.DomainEvents.ShouldBeEmpty();
        user.Version.ShouldBe(before);
    }

    [Fact]
    public void MoveMembership_ToADifferentOrganization_IncrementsVersion()
    {
        var user = MemberOfHeadOffice();
        var before = user.Version;

        Move(user, Elsewhere);

        user.Version.ShouldBeGreaterThan(before);
    }

    // Moving head office -> branch: Root is above the branch, head office above it, the
    // branch itself is the target. All three stay on its line.
    [Fact]
    public void MoveMembership_WithRolesOfAncestorsSelfAndDescendantsOfTheTarget_KeepsThem()
    {
        var user = NewUser();
        Join(user, Platform, Root, Monday);
        var above = Role.Create(Root, "Auditor");
        var target = Role.Create(HeadOffice, "Manager");
        var below = Role.Create(Branch, "Clerk");
        Assign(user, Platform, above);
        Assign(user, Platform, target);
        Assign(user, Platform, below);

        Move(user, HeadOffice, above, target, below);

        user.Roles.Select(assignment => assignment.RoleId).ShouldBe([above.Id, target.Id, below.Id], ignoreOrder: true);
    }

    [Fact]
    public void MoveMembership_WithRolesOffTheTargetsLine_RemovesThemAndRaisesRoleRemovedForEach()
    {
        var user = MemberOfHeadOffice();
        var manager = Role.Create(HeadOffice, "Manager");
        var clerk = Role.Create(Branch, "Clerk");
        var auditor = Role.Create(Root, "Auditor");
        Assign(user, Platform, manager);
        Assign(user, Platform, clerk);
        Assign(user, Platform, auditor);
        user.ClearDomainEvents();

        // Elsewhere is beside head office: only the root's role is on its line.
        Move(user, Elsewhere, manager, clerk, auditor);

        user.Roles.ShouldHaveSingleItem().RoleId.ShouldBe(auditor.Id);
        var removed = user.DomainEvents.OfType<RoleRemovedFromUserDomainEvent>().ToList();
        removed.Select(@event => @event.RoleId).ShouldBe([manager.Id, clerk.Id], ignoreOrder: true);
        removed.ShouldAllBe(@event => @event.ApplicationId == Platform.Id);
    }

    [Fact]
    public void MoveMembership_OutsideTheApplicationsOrganization_ThrowsBusinessRule()
    {
        var user = NewUser();
        Join(user, HeadOfficeApp, HeadOffice, Monday);
        user.ClearDomainEvents();

        Should.Throw<BusinessRuleException>(
            () => user.MoveMembership(HeadOfficeApp, Elsewhere, AncestryOf(Elsewhere), Ancestries()));

        Others(user).ShouldHaveSingleItem().OrganizationId.ShouldBe(HeadOffice);
        user.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void MoveMembership_WithoutAMembershipInTheApplication_ThrowsBusinessRule()
    {
        var user = MemberOfHeadOffice();

        Should.Throw<BusinessRuleException>(
            () => user.MoveMembership(Billing, Branch, AncestryOf(Branch), Ancestries()));
    }

    // The aggregate records only role ids. Told nothing about one of them, it cannot decide
    // whether it stays, and refuses to guess.
    [Fact]
    public void MoveMembership_WithAHeldRoleMissingFromTheAncestries_ThrowsArgumentAndChangesNothing()
    {
        var user = MemberOfHeadOffice();
        var manager = Role.Create(HeadOffice, "Manager");
        var clerk = Role.Create(Branch, "Clerk");
        Assign(user, Platform, manager);
        Assign(user, Platform, clerk);
        user.ClearDomainEvents();
        var before = user.Version;

        Should.Throw<ArgumentException>(() => Move(user, Elsewhere, manager));

        Others(user).ShouldHaveSingleItem().OrganizationId.ShouldBe(HeadOffice);
        user.Roles.Count.ShouldBe(2);
        user.DomainEvents.ShouldBeEmpty();
        user.Version.ShouldBe(before);
    }

    [Fact]
    public void RolesKeptOnMove_WithRolesOnAndOffTheTargetsLine_ReturnsOnlyThoseOnIt()
    {
        var root = Role.Create(Root, "Auditor");
        var headOffice = Role.Create(HeadOffice, "Manager");
        var branch = Role.Create(Branch, "Clerk");
        var elsewhere = Role.Create(Elsewhere, "Other");

        var kept = User.RolesKeptOnMove(AncestryOf(HeadOffice), Ancestries(root, headOffice, branch, elsewhere));

        kept.ShouldBe([root.Id, headOffice.Id, branch.Id], ignoreOrder: true);
    }

    [Fact]
    public void Register_WithAnApplicationAndOrganization_CreatesTheFirstMembership()
    {
        var user = User.Register(Platform, HeadOffice, AncestryOf(HeadOffice), "Bob", null, "bob@example.com", "lumini:local", "bob", Monday);

        var membership = user.Memberships.ShouldHaveSingleItem();
        membership.ApplicationId.ShouldBe(Platform.Id);
        membership.OrganizationId.ShouldBe(HeadOffice);
        membership.JoinedAt.ShouldBe(Monday);
    }

    [Fact]
    public void Register_Always_RaisesRegisteredWithoutAnOrganization()
    {
        var user = User.Register(Platform, HeadOffice, AncestryOf(HeadOffice), "Bob", null, "bob@example.com", "lumini:local", "bob", Monday);

        var registered = user.DomainEvents.OfType<UserRegisteredDomainEvent>().ShouldHaveSingleItem();
        registered.UserId.ShouldBe(user.Id);
        registered.FirstName.ShouldBe("Bob");
        typeof(UserRegisteredDomainEvent).GetProperty("OrganizationId").ShouldBeNull();
    }

    [Fact]
    public void Register_Always_RaisesJoinedOrganizationForTheFirstMembership()
    {
        var user = User.Register(Platform, HeadOffice, AncestryOf(HeadOffice), "Bob", null, "bob@example.com", "lumini:local", "bob", Monday);

        var joined = user.DomainEvents.OfType<UserJoinedOrganizationDomainEvent>().ShouldHaveSingleItem();
        joined.ApplicationId.ShouldBe(Platform.Id);
        joined.OrganizationId.ShouldBe(HeadOffice);
    }

    // Without a membership nobody can see the user or administer them.
    [Fact]
    public void RemoveMembership_WhenItIsTheLastOne_ThrowsBusinessRule()
    {
        var user = NewUser();
        var before = user.Version;

        Should.Throw<BusinessRuleException>(() => user.RemoveMembership(Signup.Id));

        user.Memberships.ShouldHaveSingleItem().ApplicationId.ShouldBe(Signup.Id);
        user.DomainEvents.ShouldBeEmpty();
        user.Version.ShouldBe(before);
    }

    [Fact]
    public void RemoveMembership_WhenAnotherApplicationRemains_RemovesItAndItsRoles()
    {
        var user = MemberOfHeadOffice();
        Assign(user, Platform, Role.Create(HeadOffice, "Auditor"));

        user.RemoveMembership(Platform.Id);

        user.Memberships.ShouldHaveSingleItem().ApplicationId.ShouldBe(Signup.Id);
        user.Roles.ShouldBeEmpty();
    }

    [Fact]
    public void FirstMembership_SeveralMemberships_IsTheEarliestJoined()
    {
        var user = User.Register(Billing, Branch, [Branch, HeadOffice, Root], "Dana", "Scully", "dana@example.com", "lumini:local", "dana", Tuesday);
        user.AddMembership(Platform, Elsewhere, [Elsewhere, Root], Tuesday.AddDays(1));

        user.FirstMembership.OrganizationId.ShouldBe(Branch);
    }

    [Fact]
    public void FirstMembership_SameJoinedAt_IsDecidedByTheApplicationId()
    {
        var user = User.Register(Billing, Branch, [Branch, HeadOffice, Root], "Dana", "Scully", "dana@example.com", "lumini:local", "dana", Monday);
        user.AddMembership(Platform, Elsewhere, [Elsewhere, Root], Monday);
        var expected = Billing.Id.Value.CompareTo(Platform.Id.Value) < 0 ? Branch : Elsewhere;

        user.FirstMembership.OrganizationId.ShouldBe(expected);
    }

    [Fact]
    public void FirstMembership_FirstRemoved_IsTheEarliestRemaining()
    {
        var user = User.Register(Billing, Branch, [Branch, HeadOffice, Root], "Dana", "Scully", "dana@example.com", "lumini:local", "dana", Monday);
        user.AddMembership(Platform, Elsewhere, [Elsewhere, Root], Tuesday);

        user.RemoveMembership(Billing.Id);

        user.FirstMembership.OrganizationId.ShouldBe(Elsewhere);
    }
}
