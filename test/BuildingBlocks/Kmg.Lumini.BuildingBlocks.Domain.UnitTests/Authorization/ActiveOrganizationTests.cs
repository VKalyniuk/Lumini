using Kmg.Lumini.BuildingBlocks.Domain.Authorization;

namespace Kmg.Lumini.BuildingBlocks.Domain.UnitTests.Authorization;

// Where a user stands is asked for, not assumed: at sign-in by the organization they last
// switched to, on every request by the one their session carries. Either request is honoured
// only while it is within reach, so a membership removed since cannot keep somebody standing
// in a branch they no longer belong to.
public class ActiveOrganizationTests
{
    // root -> head office -> branch; elsewhere is a sibling of head office.
    private static readonly Guid Root = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid HeadOffice = new("00000000-0000-0000-0000-00000000000a");
    private static readonly Guid Branch = new("00000000-0000-0000-0000-00000000000b");
    private static readonly Guid Elsewhere = new("00000000-0000-0000-0000-00000000000c");

    private static readonly IReadOnlyCollection<Guid> HeadOfficeAncestry = [HeadOffice, Root];
    private static readonly IReadOnlyCollection<Guid> BranchAncestry = [Branch, HeadOffice, Root];
    private static readonly IReadOnlyCollection<Guid> ElsewhereAncestry = [Elsewhere, Root];

    [Fact]
    public void Resolve_WhenRequestedIsWithinReach_IsTheRequested()
    {
        ActiveOrganization.Resolve(HeadOffice, Branch, BranchAncestry).ShouldBe(Branch);
        ActiveOrganization.Resolve(HeadOffice, HeadOffice, HeadOfficeAncestry).ShouldBe(HeadOffice);
    }

    [Fact]
    public void Resolve_WhenRequestedIsOutOfReach_IsTheMembership()
    {
        // Root lies above the membership and Elsewhere beside it: asked for, either quietly
        // falls back rather than being honoured.
        ActiveOrganization.Resolve(HeadOffice, Root, [Root]).ShouldBe(HeadOffice);
        ActiveOrganization.Resolve(HeadOffice, Elsewhere, ElsewhereAncestry).ShouldBe(HeadOffice);
    }

    [Fact]
    public void Resolve_WithNoRequest_IsTheMembership()
    {
        ActiveOrganization.Resolve(HeadOffice, requested: null, []).ShouldBe(HeadOffice);
    }

    [Fact]
    public void Resolve_WithNoMembership_IsNull()
    {
        ActiveOrganization.Resolve(membership: null, HeadOffice, HeadOfficeAncestry).ShouldBeNull();
    }

    [Fact]
    public void Resolve_WhenTheRequestedNoLongerExists_IsTheMembership()
    {
        // A deleted organization has no closure rows, so its ancestry comes back empty.
        ActiveOrganization.Resolve(HeadOffice, Branch, []).ShouldBe(HeadOffice);
    }

    [Fact]
    public void Resolve_WhenTheAncestryDoesNotContainTheRequested_IsTheMembership()
    {
        // The ancestry handed in is head office's, not the branch's: the membership sits on it,
        // but it says nothing about where the branch is, so the branch is not honoured.
        ActiveOrganization.Resolve(HeadOffice, Branch, HeadOfficeAncestry).ShouldBe(HeadOffice);
    }
}
