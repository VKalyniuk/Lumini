using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.LeadGenSearch.Application.Authorization;
using Kmg.Lumini.LeadGenSearch.Application.Database;
using Kmg.Lumini.LeadGenSearch.Application.Leads.ReadModels;
using Kmg.Lumini.LeadGenSearch.Application.Searches.ReadModels;

namespace Kmg.Lumini.LeadGenSearch.Application.UnitTests.Authorization;

public class TargetOrganizationsTests
{
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");
    private static readonly Guid Globex = new("0b000000-0000-0000-0000-000000000001");
    private static readonly Guid SearchId = new("5e000000-0000-0000-0000-000000000001");
    private static readonly Guid LeadId = new("1e000000-0000-0000-0000-000000000001");
    private static readonly Guid UnknownId = new("ff000000-0000-0000-0000-000000000001");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static IReadDb Db()
    {
        var db = Substitute.For<IReadDb>();
        db.Searches.Returns(new[] { new SearchReadModel { Id = SearchId, OrganizationId = AcmeNetherlands } }.AsQueryable());
        db.Leads.Returns(new[] { new LeadReadModel { Id = LeadId, OrganizationId = Globex, SourceSearchId = SearchId } }.AsQueryable());
        return db;
    }

    [Fact]
    public async Task TargetOrganizations_SearchType_ReturnsItsOrganization()
    {
        var organizations = await new TargetOrganizations(Db()).ResolveAsync((int)EntityType.Search, SearchId, Token);

        organizations.ShouldBe([AcmeNetherlands]);
    }

    [Fact]
    public async Task TargetOrganizations_OtherType_ReturnsNone()
    {
        // A search's id asked about as a subscription resolves to nothing, rather than to the
        // search's organization.
        var organizations = await new TargetOrganizations(Db()).ResolveAsync((int)EntityType.Subscription, SearchId, Token);

        organizations.ShouldBeEmpty();
    }

    [Fact]
    public async Task TargetOrganizations_LeadAndSearchIds_ResolveOnlyTheirOwningOrganizations()
    {
        var resolver = new TargetOrganizations(Db());

        // Each id resolves to the organization that owns it, under its own type only: the lead
        // to its own organization, not to its source search's; neither id under the other type;
        // an unknown lead to none.
        (await resolver.ResolveAsync((int)EntityType.Lead, LeadId, Token)).ShouldBe([Globex]);
        (await resolver.ResolveAsync((int)EntityType.Search, SearchId, Token)).ShouldBe([AcmeNetherlands]);
        (await resolver.ResolveAsync((int)EntityType.Lead, SearchId, Token)).ShouldBeEmpty();
        (await resolver.ResolveAsync((int)EntityType.Search, LeadId, Token)).ShouldBeEmpty();
        (await resolver.ResolveAsync((int)EntityType.Lead, UnknownId, Token)).ShouldBeEmpty();
    }
}
