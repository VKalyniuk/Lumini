using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.Access.Sdk.Roles;
using Kmg.Lumini.Platform.Web.Roles;

namespace Kmg.Lumini.Platform.Web.UnitTests.Roles;

// The role page's fields: the level shown per catalog type, and the grants sent from them.
public class RoleFormTests
{
    private const int User = 2;
    private const int Role = 4;

    private static readonly Guid Id = new("b1000000-0000-0000-0000-000000000001");
    private static readonly Guid OrganizationId = new("0a000000-0000-0000-0000-000000000001");

    private static readonly EntityTypeAccessDto[] Catalog =
    [
        new(1, "Organization"),
        new(User, "User"),
        new(3, "Application"),
        new(Role, "Role")
    ];

    private static RoleDto Auditor() =>
        new(Id, OrganizationId, "Auditor",
        [
            new RoleAccessDto(User, "User", AccessType.Read),
            new RoleAccessDto(Role, "Role", AccessType.Write)
        ]);

    [Fact]
    public void FromRole_Always_CopiesTheNameAndEachGrantsLevel()
    {
        var form = RoleForm.FromRole(Auditor(), Catalog);

        form.Name.ShouldBe("Auditor");
        form.Levels[User].ShouldBe((int)AccessType.Read);
        form.Levels[Role].ShouldBe((int)AccessType.Write);
    }

    [Fact]
    public void FromRole_ForACatalogTypeWithNoGrant_IsNone()
    {
        var form = RoleForm.FromRole(Auditor(), Catalog);

        form.Levels[1].ShouldBe(RoleForm.None);
        form.Levels[3].ShouldBe(RoleForm.None);
    }

    [Fact]
    public void ToCreateCommand_Always_NamesNoOrganization()
    {
        var form = RoleForm.New(Catalog);
        form.Name = "Auditor";

        form.ToCreateCommand().OrganizationId.ShouldBeNull();
    }

    [Fact]
    public void ToCreateCommand_Always_TrimsTheName()
    {
        var form = RoleForm.New(Catalog);
        form.Name = "  Auditor ";

        form.ToCreateCommand().Name.ShouldBe("Auditor");
    }

    [Fact]
    public void ToCreateCommand_LeavesOutTypesSetToNone()
    {
        var form = RoleForm.New(Catalog);
        form.Name = "Auditor";
        form.Levels[User] = (int)AccessType.Read;

        form.ToCreateCommand().Accesses
            .Select(access => (access.EntityTypeAccessId, access.Access))
            .ShouldBe([(User, AccessType.Read)]);
    }

    // The update reconciles to exactly what it sends, so a type set back to None is revoked by
    // being left out.
    [Fact]
    public void ToUpdateCommand_LeavesOutTypesSetToNone()
    {
        var form = RoleForm.FromRole(Auditor(), Catalog);
        form.Levels[Role] = RoleForm.None;

        var command = form.ToUpdateCommand(Id);

        command.Id.ShouldBe(Id);
        command.Accesses
            .Select(access => (access.EntityTypeAccessId, access.Access))
            .ShouldBe([(User, AccessType.Read)]);
    }

    [Fact]
    public void CanSave_Always_RequiresAName()
    {
        new RoleForm { Name = "Auditor" }.CanSave().ShouldBeTrue();
        new RoleForm { Name = "   " }.CanSave().ShouldBeFalse();
    }
}
