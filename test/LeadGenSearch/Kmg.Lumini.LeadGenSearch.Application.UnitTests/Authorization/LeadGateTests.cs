using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.LeadGenSearch.Application.Authorization;
using Kmg.Lumini.LeadGenSearch.Application.Database;
using Kmg.Lumini.LeadGenSearch.Application.Leads.ReadModels;
using Kmg.Lumini.LeadGenSearch.Application.Searches.ReadModels;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Commands;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Queries;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Queries;
using DomainAccessType = Kmg.Lumini.BuildingBlocks.Domain.Authorization.AccessType;

namespace Kmg.Lumini.LeadGenSearch.Application.UnitTests.Authorization;

// The real gate over the Lead request contracts, with this service's own target resolution.
// Managing an existing lead is ordinary membership reach over the lead's organization; it needs
// no grant over the search the lead was saved from (spec LG-008, rule 10).
public class LeadGateTests
{
    private static readonly Guid Root = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");
    private static readonly Guid Globex = new("0b000000-0000-0000-0000-000000000001");

    private static readonly Guid AcmeSearch = new("5e000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeLead = new("1e000000-0000-0000-0000-000000000001");
    private static readonly Guid ChildLead = new("1e000000-0000-0000-0000-000000000002");
    private static readonly Guid GlobexLead = new("1e000000-0000-0000-0000-000000000003");
    private static readonly Guid UnknownLead = new("1e000000-0000-0000-0000-0000000000ff");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static IReadDb Db()
    {
        var db = Substitute.For<IReadDb>();
        db.Searches.Returns(new[] { new SearchReadModel { Id = AcmeSearch, OrganizationId = Acme } }.AsQueryable());
        db.Leads.Returns(new[]
        {
            new LeadReadModel { Id = AcmeLead, OrganizationId = Acme, SourceSearchId = AcmeSearch },
            new LeadReadModel { Id = ChildLead, OrganizationId = AcmeNetherlands, SourceSearchId = AcmeSearch },
            new LeadReadModel { Id = GlobexLead, OrganizationId = Globex, SourceSearchId = AcmeSearch },
        }.AsQueryable());
        return db;
    }

    // A member standing in Acme with the given grants, and nothing over Search.
    private static RequestAuthorizer Authorizer(DomainAccessType leadAccess)
    {
        var context = Substitute.For<ICallerContext>();
        context.ActiveOrganizationAsync(Arg.Any<CancellationToken>()).Returns(Acme);
        context.PermissionsAsync(Arg.Any<CancellationToken>()).Returns(
            EffectivePermissions.From(Acme, [((int)EntityType.Lead, leadAccess)]));

        var ancestry = Substitute.For<IOrganizationAncestry>();
        ancestry.AncestryOfAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<Guid>());
        ancestry.AncestryOfAsync(Acme, Arg.Any<CancellationToken>()).Returns([Acme, Root]);
        ancestry.AncestryOfAsync(AcmeNetherlands, Arg.Any<CancellationToken>()).Returns([AcmeNetherlands, Acme, Root]);
        ancestry.AncestryOfAsync(Globex, Arg.Any<CancellationToken>()).Returns([Globex, Root]);

        return new RequestAuthorizer(Substitute.For<ICallerIdentity>(), context, ancestry, new TargetOrganizations(Db()));
    }

    private static object[] TargetedRequests(Guid id) =>
    [
        new GetLeadByIdQuery { Id = id },
        new UpdateLeadCommand { Id = id, Status = LeadStatus.Qualified, Note = "Call back." },
        new DeleteLeadCommand { Id = id },
    ];

    [Fact]
    public async Task LeadRequests_NoSearchGrant_CanReadUpdateAndDeleteAuthorizedLeads()
    {
        // Lead Read alone lists and reads, within reach, the active organization's own leads and
        // those below it.
        var reader = Authorizer(DomainAccessType.Read);
        await reader.AuthorizeAsync(new GetLeadsQuery(), Token);
        await reader.AuthorizeAsync(new GetLeadByIdQuery { Id = AcmeLead }, Token);
        await reader.AuthorizeAsync(new GetLeadByIdQuery { Id = ChildLead }, Token);

        // Lead Write updates and deletes them too; no handler runs here, only the gate.
        var writer = Authorizer(DomainAccessType.Write);
        foreach (var id in new[] { AcmeLead, ChildLead })
        {
            foreach (var request in TargetedRequests(id))
            {
                await writer.AuthorizeAsync(request, Token);
            }
        }

        // The control: the same caller holds nothing over Search, so the lead's source search
        // itself stays closed to them.
        await Should.ThrowAsync<ForbiddenException>(() =>
            writer.AuthorizeAsync(new GetSearchByIdQuery { Id = AcmeSearch }, Token));

        // And Read is not Write.
        await Should.ThrowAsync<ForbiddenException>(() =>
            reader.AuthorizeAsync(new DeleteLeadCommand { Id = AcmeLead }, Token));
    }

    [Fact]
    public async Task LeadRequests_UnknownOrOutsideReach_DoNotRevealExistence()
    {
        var writer = Authorizer(DomainAccessType.Write);

        foreach (var (unknown, outside) in TargetedRequests(UnknownLead).Zip(TargetedRequests(GlobexLead)))
        {
            var refusedUnknown = await Should.ThrowAsync<ForbiddenException>(() => writer.AuthorizeAsync(unknown, Token));
            var refusedOutside = await Should.ThrowAsync<ForbiddenException>(() => writer.AuthorizeAsync(outside, Token));

            // The same refusal either way: it names the permission, never whether the lead exists.
            refusedUnknown.Message.ShouldBe(refusedOutside.Message);
            refusedUnknown.Message.ShouldNotContain(UnknownLead.ToString());
            refusedOutside.Message.ShouldNotContain(GlobexLead.ToString());
        }

        // A search's id asked about as a lead is unknown too, though the search is the caller's.
        await Should.ThrowAsync<ForbiddenException>(() =>
            writer.AuthorizeAsync(new GetLeadByIdQuery { Id = AcmeSearch }, Token));
    }
}
