using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;

namespace Kmg.Lumini.Access.Domain.UnitTests.Roles;

// The ladder itself is EffectivePermissions' and is tested in BuildingBlocks; this pins only
// that loading it from Role aggregates feeds every grant of every role into it.
public class RolePermissionsTests
{
    private static readonly OrganizationId Acme = new(new Guid("0a000000-0000-0000-0000-000000000001"));

    private static Role RoleWith(params (EntityTypeAccess Type, AccessType Access)[] grants)
    {
        var role = Role.Create(Acme, "Some role");
        foreach (var (type, access) in grants)
        {
            role.GrantAccess(type, access);
        }

        return role;
    }

    [Fact]
    public void For_WithTwoRolesGrantingOneEntityType_KeepsTheHigher()
    {
        var reader = RoleWith((EntityTypeAccess.User, AccessType.Read));
        var writer = RoleWith((EntityTypeAccess.User, AccessType.Write), (EntityTypeAccess.Role, AccessType.Read));

        var permissions = RolePermissions.For(Acme, [reader, writer]);

        permissions.Scope.ShouldBe(Acme.Value);
        permissions.Grants[EntityTypeAccess.User.Id].ShouldBe(AccessType.Write);
        permissions.Grants[EntityTypeAccess.Role.Id].ShouldBe(AccessType.Read);
    }
}
