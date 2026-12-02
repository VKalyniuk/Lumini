using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Caching;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests.Caching;

// The cache's SQL needs a database, but what goes into the jsonb column and what comes back
// out does not. This is where a context that silently loses its grants would show.
public class CacheValueSerializerTests
{
    private static readonly Guid Dana = new("0d000000-0000-0000-0000-000000000001");
    private static readonly Guid Platform = new("a2000000-0000-0000-0000-000000000001");
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");

    private static UserContext Context() =>
        new(Dana, Platform, Acme, [new Grant(2, AccessType.Write), new Grant(4, AccessType.Read)]);

    private static T RoundTrip<T>(T value)
    {
        CacheValueSerializer.TryDeserialize<T>(CacheValueSerializer.Serialize(value), out var read).ShouldBeTrue();
        return read!;
    }

    [Fact]
    public void RoundTrip_UserContext_KeepsEveryGrant()
    {
        var read = RoundTrip(Context());

        read.Grants.ShouldBe([new Grant(2, AccessType.Write), new Grant(4, AccessType.Read)]);
        read.Permissions([Acme]).Allows(2, AccessType.Write, [Acme]).ShouldBeTrue();
    }

    [Fact]
    public void TryDeserialize_GrantWrittenWithoutRoleOrganization_ReadsItAsNull()
    {
        // An entry written before grants carried their role's organization: still a value, not
        // a miss, and its grants say nothing about where their role was defined.
        const string json = """
            {"UserId":"0d000000-0000-0000-0000-000000000001","ApplicationId":"a2000000-0000-0000-0000-000000000001",
             "MembershipOrganizationId":"0a000000-0000-0000-0000-000000000001",
             "Grants":[{"EntityTypeId":2,"Access":2}]}
            """;

        CacheValueSerializer.TryDeserialize<UserContext>(json, out var read).ShouldBeTrue();

        read!.Grants.ShouldBe([new Grant(2, AccessType.Write, null)]);
    }

    [Fact]
    public void RoundTrip_Grant_KeepsItsRoleOrganization()
    {
        var read = RoundTrip(new UserContext(Dana, Platform, Acme, [new Grant(2, AccessType.Write, AcmeNetherlands)]));

        read.Grants.ShouldBe([new Grant(2, AccessType.Write, AcmeNetherlands)]);
    }

    [Fact]
    public void RoundTrip_UserContext_KeepsTheMembershipAndTheApplication()
    {
        var read = RoundTrip(Context());

        read.UserId.ShouldBe(Dana);
        read.ApplicationId.ShouldBe(Platform);
        read.MembershipOrganizationId.ShouldBe(Acme);

        var none = RoundTrip(new UserContext(Dana, null, null, []));
        none.ApplicationId.ShouldBeNull();
        none.MembershipOrganizationId.ShouldBeNull();
        none.Grants.ShouldBeEmpty();
    }

    [Fact]
    public void RoundTrip_Ancestry_KeepsEveryOrganizationInOrder()
    {
        IReadOnlyList<Guid> ancestry = [AcmeNetherlands, Acme];

        RoundTrip(ancestry).ShouldBe([AcmeNetherlands, Acme]);
    }

    [Theory]
    [InlineData("""{"Something":"else"}""")]
    [InlineData("""{"UserId":"0d000000-0000-0000-0000-000000000001"}""")]
    [InlineData("""{"UserId":"0d000000-0000-0000-0000-000000000001","ApplicationId":null,"MembershipOrganizationId":null,"Grants":null}""")]
    [InlineData("""[1,2,3]""")]
    public void TryDeserialize_WithAPayloadOfAnotherShape_IsNoValue(string json)
    {
        CacheValueSerializer.TryDeserialize<UserContext>(json, out var read).ShouldBeFalse();
        read.ShouldBeNull();
    }

    [Fact]
    public void Serialize_UserContext_DoesNotWriteThePermissions()
    {
        var json = CacheValueSerializer.Serialize(Context());

        json.ShouldNotContain("Permissions");
        json.ShouldNotContain("Scope");
        json.ShouldContain("EntityTypeId");
    }
}
