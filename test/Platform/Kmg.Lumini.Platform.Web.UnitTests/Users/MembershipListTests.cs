using Kmg.Lumini.Access.Sdk.Roles;
using Kmg.Lumini.Access.Sdk.Users;
using Kmg.Lumini.Platform.Web.Users;

namespace Kmg.Lumini.Platform.Web.UnitTests.Users;

// What the user page offers in its Memberships section. Controls follow the caller's grants
// only: the page does not know their reach, and the server decides either way.
public class MembershipListTests
{
    private static readonly Guid PlatformApp = new("a2000000-0000-0000-0000-000000000001");
    private static readonly Guid BillingApp = new("a2000000-0000-0000-0000-000000000002");
    private static readonly Guid PayrollApp = new("a2000000-0000-0000-0000-000000000003");
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid Root = new("00000000-0000-0000-0000-000000000001");

    private static readonly UserMembershipDto Billing = new(BillingApp, "Billing", Acme, "Acme");
    private static readonly UserMembershipDto Platform = new(PlatformApp, "Platform", Acme, "Acme");

    private static MembershipList List(bool canWriteUser = true, bool canWriteRole = true, params UserMembershipDto[] memberships) =>
        new(memberships.Length == 0 ? [Billing, Platform] : memberships, canWriteUser, canWriteRole);

    [Fact]
    public void MembershipList_ApplicationsToAdd_LeaveOutTheOnesTheUserIsAlreadyIn()
    {
        var available = new[]
        {
            new MembershipApplicationDto(BillingApp, "Billing"),
            new MembershipApplicationDto(PayrollApp, "Payroll"),
            new MembershipApplicationDto(PlatformApp, "Platform")
        };

        List().ApplicationsToAdd(available).ShouldBe([new MembershipApplicationDto(PayrollApp, "Payroll")]);
    }

    [Fact]
    public void MembershipList_Memberships_KeepTheServersOrder()
    {
        var list = List(memberships: [Platform, Billing]);

        list.Memberships.ShouldBe([Platform, Billing]);
    }

    [Fact]
    public void MembershipList_WithUserWrite_ShowsMembershipActions()
    {
        var list = List(canWriteUser: true, canWriteRole: false);

        list.CanAddMembership.ShouldBeTrue();
        list.CanMove(Billing).ShouldBeTrue();
        list.CanRemove(Billing).ShouldBeTrue();
    }

    [Fact]
    public void MembershipList_WithoutUserWrite_HidesMembershipActions()
    {
        var list = List(canWriteUser: false, canWriteRole: true);

        list.CanAddMembership.ShouldBeFalse();
        list.CanMove(Billing).ShouldBeFalse();
        list.CanRemove(Billing).ShouldBeFalse();
    }

    [Fact]
    public void MembershipList_WithRoleWrite_ShowsRoleActions()
    {
        var list = List(canWriteUser: false, canWriteRole: true);
        var auditor = new RoleDto(Guid.NewGuid(), Acme, "Auditor", []);

        list.CanAddRole(Billing).ShouldBeTrue();
        list.CanRemoveRole(Billing, auditor).ShouldBeTrue();
    }

    [Fact]
    public void MembershipList_WithoutRoleWrite_HidesRoleActions()
    {
        var list = List(canWriteUser: true, canWriteRole: false);
        var auditor = new RoleDto(Guid.NewGuid(), Acme, "Auditor", []);

        list.CanAddRole(Billing).ShouldBeFalse();
        list.CanRemoveRole(Billing, auditor).ShouldBeFalse();
    }

    // The user may have memberships outside the caller's reach, which the list leaves out: only
    // the server knows whether this one is the last.
    [Fact]
    public void MembershipList_LastListedMembership_StillOffersRemove()
    {
        var list = List(memberships: [Billing]);

        list.CanRemove(Billing).ShouldBeTrue();
    }

    // The page does not know the caller's reach; the server answers 403 if it is beyond it.
    [Fact]
    public void MembershipList_RoleFromAboveTheCallersReach_StillOffersRemove()
    {
        var chief = new RoleDto(Guid.NewGuid(), Root, "Chief", []);

        List().CanRemoveRole(Billing, chief).ShouldBeTrue();
    }
}
