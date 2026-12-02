using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.LeadGenSearch.Application.Businesses.ReadModels;
using Kmg.Lumini.LeadGenSearch.Application.Database;
using Kmg.Lumini.LeadGenSearch.Application.Leads;
using Kmg.Lumini.LeadGenSearch.Application.Leads.ReadModels;
using Kmg.Lumini.LeadGenSearch.Application.Searches.ReadModels;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Queries;
using DomainLeadStatus = Kmg.Lumini.LeadGenSearch.Domain.Leads.LeadStatus;
using DomainSearchStatus = Kmg.Lumini.LeadGenSearch.Domain.Searches.SearchStatus;

namespace Kmg.Lumini.LeadGenSearch.Application.UnitTests.Leads;

public class LeadQueriesTests
{
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");
    private static readonly Guid Globex = new("0b000000-0000-0000-0000-000000000001");
    private static readonly Guid Dentist = new("b0000000-0000-0000-0000-000000000001");
    private static readonly Guid Bakery = new("b0000000-0000-0000-0000-000000000002");
    private static readonly Guid DentistLowerCase = new("b0000000-0000-0000-0000-000000000003");
    private static readonly Guid SourceSearch = new("5e000000-0000-0000-0000-000000000001");
    private static readonly DateTimeOffset Monday = new(2026, 10, 26, 9, 0, 0, TimeSpan.Zero);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static ICallerContext StandingIn(Guid? active)
    {
        var context = Substitute.For<ICallerContext>();
        context.ActiveOrganizationAsync(Arg.Any<CancellationToken>()).Returns(active);
        return context;
    }

    private static IReadDb Db(params LeadReadModel[] leads)
    {
        var db = Substitute.For<IReadDb>();
        db.Leads.Returns(leads.AsQueryable());
        db.BusinessIdentities.Returns(new[]
        {
            new BusinessIdentityReadModel { Id = Dentist, Source = "google-places", SourcePlaceId = "ChIJdentist" },
            new BusinessIdentityReadModel { Id = Bakery, Source = "google-places", SourcePlaceId = "ChIJbakery" },
            // Differs from the dentist's reference only in case.
            new BusinessIdentityReadModel { Id = DentistLowerCase, Source = "google-places", SourcePlaceId = "chijdentist" },
        }.AsQueryable());
        db.Searches.Returns(new[]
        {
            new SearchReadModel
            {
                Id = SourceSearch,
                OrganizationId = Acme,
                Query = "dentists",
                Location = "Utrecht",
                Status = DomainSearchStatus.Completed,
                StartedAt = Monday,
            },
        }.AsQueryable());
        return db;
    }

    private static LeadReadModel Lead(
        string id,
        Guid organization,
        DateTimeOffset createdAt,
        DomainLeadStatus status = DomainLeadStatus.New,
        Guid? business = null,
        DateTimeOffset? updatedAt = null) =>
        new()
        {
            Id = new Guid(id),
            OrganizationId = organization,
            BusinessId = business ?? Dentist,
            SourceSearchId = SourceSearch,
            Status = status,
            CreatedAt = createdAt,
            UpdatedAt = updatedAt ?? createdAt,
        };

    [Fact]
    public async Task GetLeads_ActiveOrganizationAndStatus_FiltersOrdersAndCountsSameSet()
    {
        var db = Db(
            Lead("1e000000-0000-0000-0000-000000000001", Acme, Monday, DomainLeadStatus.Qualified),
            Lead("1e000000-0000-0000-0000-000000000002", Acme, Monday.AddDays(1), DomainLeadStatus.Qualified, Bakery),
            // Same creation time as the first: the id breaks the tie.
            Lead("1e000000-0000-0000-0000-000000000000", Acme, Monday, DomainLeadStatus.Qualified, Bakery),
            Lead("1e000000-0000-0000-0000-000000000003", Acme, Monday.AddDays(2), DomainLeadStatus.Reviewing),
            Lead("1e000000-0000-0000-0000-000000000004", AcmeNetherlands, Monday.AddDays(3), DomainLeadStatus.Qualified),
            Lead("1e000000-0000-0000-0000-000000000005", Globex, Monday.AddDays(4), DomainLeadStatus.Qualified));
        var handler = new GetAll(db, StandingIn(Acme));

        var qualified = await handler.Handle(new GetLeadsQuery { Status = LeadStatus.Qualified }, Token);

        // Only the active organization's own leads in the status, not its child's or another
        // organization's, newest first and then by id; the total counts that same set.
        qualified.Items.Select(lead => lead.Id).ShouldBe(
        [
            new Guid("1e000000-0000-0000-0000-000000000002"),
            new Guid("1e000000-0000-0000-0000-000000000000"),
            new Guid("1e000000-0000-0000-0000-000000000001"),
        ]);
        qualified.TotalCount.ShouldBe(3);
        qualified.Items[0].ShouldBe(new LeadSummaryDto(
            new Guid("1e000000-0000-0000-0000-000000000002"),
            Acme,
            Bakery,
            "google-places",
            "ChIJbakery",
            "https://www.google.com/maps/search/?api=1&query=ChIJbakery&query_place_id=ChIJbakery",
            LeadStatus.Qualified,
            Monday.AddDays(1),
            Monday.AddDays(1)));

        var second = await handler.Handle(new GetLeadsQuery { Status = LeadStatus.Qualified, Skip = 1, Take = 1 }, Token);

        second.Items.ShouldHaveSingleItem().Id.ShouldBe(new Guid("1e000000-0000-0000-0000-000000000000"));
        second.TotalCount.ShouldBe(3);

        var all = await handler.Handle(new GetLeadsQuery(), Token);

        all.Items.Select(lead => lead.Id).ShouldBe(
        [
            new Guid("1e000000-0000-0000-0000-000000000003"),
            new Guid("1e000000-0000-0000-0000-000000000002"),
            new Guid("1e000000-0000-0000-0000-000000000000"),
            new Guid("1e000000-0000-0000-0000-000000000001"),
        ]);
        all.TotalCount.ShouldBe(4);

        (await new GetAll(db, StandingIn(null)).Handle(new GetLeadsQuery(), Token)).Items.ShouldBeEmpty();
    }

    [Fact]
    public async Task GetLeads_InvalidPagingOrStatus_IsRejected()
    {
        var db = Db(Lead("1e000000-0000-0000-0000-000000000001", Acme, Monday));
        var handler = new GetAll(db, StandingIn(Acme));

        GetLeadsQuery[] invalid =
        [
            new() { Skip = -1 },
            new() { Take = 0 },
            new() { Take = -5 },
            new() { Take = GetAll.MaxTake + 1 },
            new() { Status = (LeadStatus)4 },
        ];

        foreach (var query in invalid)
        {
            var refused = await Should.ThrowAsync<ArgumentException>(() => handler.Handle(query, Token));

            // No parameter name, so the message reaches the caller as a 400 as written.
            refused.ParamName.ShouldBeNull();
        }

        _ = db.DidNotReceive().Leads;

        // The bounds themselves are allowed.
        (await handler.Handle(new GetLeadsQuery { Take = GetAll.MaxTake }, Token)).TotalCount.ShouldBe(1);
        (await handler.Handle(new GetLeadsQuery { Take = 1 }, Token)).TotalCount.ShouldBe(1);
    }

    [Fact]
    public async Task GetLeads_ExactReference_TrimsInputAndPreservesCase()
    {
        var db = Db(
            Lead("1e000000-0000-0000-0000-000000000001", Acme, Monday),
            Lead("1e000000-0000-0000-0000-000000000002", Acme, Monday.AddDays(1), business: DentistLowerCase),
            Lead("1e000000-0000-0000-0000-000000000003", Acme, Monday.AddDays(2), business: Bakery));
        var handler = new GetAll(db, StandingIn(Acme));

        // Surrounding whitespace is trimmed; the rest is compared as written.
        var exact = await handler.Handle(new GetLeadsQuery { SourcePlaceId = "  ChIJdentist\t" }, Token);

        exact.Items.ShouldHaveSingleItem().Id.ShouldBe(new Guid("1e000000-0000-0000-0000-000000000001"));
        exact.TotalCount.ShouldBe(1);

        var lowerCase = await handler.Handle(new GetLeadsQuery { SourcePlaceId = "chijdentist" }, Token);

        lowerCase.Items.ShouldHaveSingleItem().Id.ShouldBe(new Guid("1e000000-0000-0000-0000-000000000002"));

        // Not a substring, pattern or case-insensitive match.
        GetLeadsQuery[] noMatch =
        [
            new() { SourcePlaceId = "CHIJDENTIST" },
            new() { SourcePlaceId = "ChIJdent" },
            new() { SourcePlaceId = "ChIJ%" },
            new() { SourcePlaceId = "ChIJ dentist" },
        ];

        foreach (var query in noMatch)
        {
            var none = await handler.Handle(query, Token);

            none.Items.ShouldBeEmpty();
            none.TotalCount.ShouldBe(0);
        }
    }

    [Fact]
    public async Task GetLeads_ReferenceOverLimit_RejectsBeforeQueryAccess()
    {
        var db = Db(Lead("1e000000-0000-0000-0000-000000000001", Acme, Monday));
        var callerContext = StandingIn(Acme);
        var handler = new GetAll(db, callerContext);

        var refused = await Should.ThrowAsync<ArgumentException>(() => handler.Handle(
            new GetLeadsQuery { SourcePlaceId = new string('a', GetAll.MaxReferenceLength + 1) }, Token));

        // No parameter name, so the message reaches the caller as a 400 as written; nothing is read.
        refused.ParamName.ShouldBeNull();
        _ = db.DidNotReceive().Leads;
        _ = db.DidNotReceive().BusinessIdentities;
        await callerContext.DidNotReceive().ActiveOrganizationAsync(Arg.Any<CancellationToken>());

        // The bound is measured after trimming, and the bound itself is allowed.
        var atBound = new string('a', GetAll.MaxReferenceLength);
        (await handler.Handle(new GetLeadsQuery { SourcePlaceId = $"  {atBound}  " }, Token)).TotalCount.ShouldBe(0);
        (await handler.Handle(new GetLeadsQuery { SourcePlaceId = atBound }, Token)).TotalCount.ShouldBe(0);
    }

    [Fact]
    public async Task GetLeads_ReferenceWithStatus_CountsAndPagesOnlyActiveOrganization()
    {
        var db = Db(
            Lead("1e000000-0000-0000-0000-000000000001", Acme, Monday, DomainLeadStatus.Qualified),
            Lead("1e000000-0000-0000-0000-000000000002", Acme, Monday.AddDays(1), DomainLeadStatus.Qualified),
            Lead("1e000000-0000-0000-0000-000000000003", Acme, Monday.AddDays(2), DomainLeadStatus.Reviewing),
            Lead("1e000000-0000-0000-0000-000000000004", Acme, Monday.AddDays(3), DomainLeadStatus.Qualified, Bakery),
            Lead("1e000000-0000-0000-0000-000000000005", AcmeNetherlands, Monday.AddDays(4), DomainLeadStatus.Qualified),
            Lead("1e000000-0000-0000-0000-000000000006", Globex, Monday.AddDays(5), DomainLeadStatus.Qualified),
            Lead("1e000000-0000-0000-0000-000000000007", Globex, Monday.AddDays(6), DomainLeadStatus.Qualified, DentistLowerCase));
        var handler = new GetAll(db, StandingIn(Acme));

        var first = await handler.Handle(
            new GetLeadsQuery { SourcePlaceId = "ChIJdentist", Status = LeadStatus.Qualified, Take = 1 }, Token);

        // Reference, status and active organization all apply before the count and the page:
        // neither the child's nor another organization's lead for the same business is counted.
        first.Items.ShouldHaveSingleItem().Id.ShouldBe(new Guid("1e000000-0000-0000-0000-000000000002"));
        first.TotalCount.ShouldBe(2);

        var second = await handler.Handle(
            new GetLeadsQuery { SourcePlaceId = "ChIJdentist", Status = LeadStatus.Qualified, Skip = 1, Take = 1 }, Token);

        second.Items.ShouldHaveSingleItem().Id.ShouldBe(new Guid("1e000000-0000-0000-0000-000000000001"));
        second.TotalCount.ShouldBe(2);

        // A reference saved only by another organization is neither listed nor counted.
        var globex = await handler.Handle(new GetLeadsQuery { SourcePlaceId = "chijdentist" }, Token);

        globex.Items.ShouldBeEmpty();
        globex.TotalCount.ShouldBe(0);
    }

    [Fact]
    public async Task GetLeads_OmittedReference_PreservesExistingResultsAndOrder()
    {
        var db = Db(
            Lead("1e000000-0000-0000-0000-000000000001", Acme, Monday),
            Lead("1e000000-0000-0000-0000-000000000000", Acme, Monday, business: Bakery),
            Lead("1e000000-0000-0000-0000-000000000002", Acme, Monday.AddDays(1), business: DentistLowerCase),
            Lead("1e000000-0000-0000-0000-000000000003", Globex, Monday.AddDays(2)));
        var handler = new GetAll(db, StandingIn(Acme));

        Guid[] expected =
        [
            new("1e000000-0000-0000-0000-000000000002"),
            new("1e000000-0000-0000-0000-000000000000"),
            new("1e000000-0000-0000-0000-000000000001"),
        ];

        // Absent and blank input are the same as no filter: newest first, then by id.
        foreach (var reference in new[] { null, "", "   " })
        {
            var all = await handler.Handle(new GetLeadsQuery { SourcePlaceId = reference }, Token);

            all.Items.Select(lead => lead.Id).ShouldBe(expected);
            all.TotalCount.ShouldBe(3);
        }
    }

    [Fact]
    public async Task GetLeads_UndefinedSort_RejectsBeforeQueryAccess()
    {
        var db = Db(Lead("1e000000-0000-0000-0000-000000000001", Acme, Monday));
        var callerContext = StandingIn(Acme);
        var handler = new GetAll(db, callerContext);

        foreach (var undefined in new[] { (LeadSortOrder)3, (LeadSortOrder)(-1) })
        {
            var refused = await Should.ThrowAsync<ArgumentException>(() => handler.Handle(
                new GetLeadsQuery { SortOrder = undefined }, Token));

            // No parameter name, so the message reaches the caller as a 400 as written.
            refused.ParamName.ShouldBeNull();
        }

        // Nothing is read before the order is known to be one of the documented ones.
        _ = db.DidNotReceive().Leads;
        _ = db.DidNotReceive().BusinessIdentities;
        await callerContext.DidNotReceive().ActiveOrganizationAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetLeads_AllSortOrders_UsesDocumentedFieldAndIdTieBreak()
    {
        var db = Db(
            Lead("1e000000-0000-0000-0000-000000000001", Acme, Monday, updatedAt: Monday.AddDays(5)),
            Lead("1e000000-0000-0000-0000-000000000002", Acme, Monday.AddDays(1), business: Bakery),
            // Same creation and update times as the first: the id breaks the tie.
            Lead("1e000000-0000-0000-0000-000000000000", Acme, Monday, business: Bakery, updatedAt: Monday.AddDays(5)),
            Lead("1e000000-0000-0000-0000-000000000003", Acme, Monday.AddDays(2), updatedAt: Monday.AddDays(3)));
        var handler = new GetAll(db, StandingIn(Acme));

        // Creation and update times differ, so the update order cannot pass by creation.
        var expected = new Dictionary<LeadSortOrder, string[]>
        {
            [LeadSortOrder.CreatedNewest] =
            [
                "1e000000-0000-0000-0000-000000000003",
                "1e000000-0000-0000-0000-000000000002",
                "1e000000-0000-0000-0000-000000000000",
                "1e000000-0000-0000-0000-000000000001",
            ],
            [LeadSortOrder.CreatedOldest] =
            [
                "1e000000-0000-0000-0000-000000000000",
                "1e000000-0000-0000-0000-000000000001",
                "1e000000-0000-0000-0000-000000000002",
                "1e000000-0000-0000-0000-000000000003",
            ],
            [LeadSortOrder.UpdatedNewest] =
            [
                "1e000000-0000-0000-0000-000000000000",
                "1e000000-0000-0000-0000-000000000001",
                "1e000000-0000-0000-0000-000000000003",
                "1e000000-0000-0000-0000-000000000002",
            ],
        };

        expected.Keys.ShouldBe(Enum.GetValues<LeadSortOrder>(), ignoreOrder: true);

        foreach (var (sortOrder, ids) in expected)
        {
            var page = await handler.Handle(new GetLeadsQuery { SortOrder = sortOrder }, Token);

            page.Items.Select(lead => lead.Id).ShouldBe(ids.Select(id => new Guid(id)), $"Sort order {sortOrder}");
            page.TotalCount.ShouldBe(4);
        }
    }

    [Fact]
    public async Task GetLeads_FilteredSort_PagesAndCountsActiveOrganizationOnly()
    {
        var db = Db(
            Lead("1e000000-0000-0000-0000-000000000001", Acme, Monday, DomainLeadStatus.Qualified, updatedAt: Monday.AddDays(6)),
            Lead("1e000000-0000-0000-0000-000000000002", Acme, Monday.AddDays(1), DomainLeadStatus.Qualified),
            Lead("1e000000-0000-0000-0000-000000000003", Acme, Monday.AddDays(2), DomainLeadStatus.Qualified, updatedAt: Monday.AddDays(4)),
            Lead("1e000000-0000-0000-0000-000000000004", Acme, Monday.AddDays(3), DomainLeadStatus.Reviewing, updatedAt: Monday.AddDays(9)),
            Lead("1e000000-0000-0000-0000-000000000005", Acme, Monday.AddDays(4), DomainLeadStatus.Qualified, Bakery, Monday.AddDays(10)),
            Lead("1e000000-0000-0000-0000-000000000006", AcmeNetherlands, Monday.AddDays(5), DomainLeadStatus.Qualified, updatedAt: Monday.AddDays(11)),
            Lead("1e000000-0000-0000-0000-000000000007", Globex, Monday.AddDays(6), DomainLeadStatus.Qualified, updatedAt: Monday.AddDays(12)));
        var handler = new GetAll(db, StandingIn(Acme));

        GetLeadsQuery Query(LeadSortOrder sortOrder, int skip) => new()
        {
            SourcePlaceId = "ChIJdentist",
            Status = LeadStatus.Qualified,
            SortOrder = sortOrder,
            Skip = skip,
            Take = 2,
        };

        // The reference, status and active organization apply before the order, the count and
        // the page: the whole filtered set is ordered, not each page on its own.
        var updatedFirst = await handler.Handle(Query(LeadSortOrder.UpdatedNewest, 0), Token);
        var updatedSecond = await handler.Handle(Query(LeadSortOrder.UpdatedNewest, 2), Token);

        updatedFirst.Items.Select(lead => lead.Id).ShouldBe(
        [
            new Guid("1e000000-0000-0000-0000-000000000001"),
            new Guid("1e000000-0000-0000-0000-000000000003"),
        ]);
        updatedFirst.TotalCount.ShouldBe(3);
        updatedSecond.Items.ShouldHaveSingleItem().Id.ShouldBe(new Guid("1e000000-0000-0000-0000-000000000002"));
        updatedSecond.TotalCount.ShouldBe(3);

        var oldestFirst = await handler.Handle(Query(LeadSortOrder.CreatedOldest, 0), Token);
        var oldestSecond = await handler.Handle(Query(LeadSortOrder.CreatedOldest, 2), Token);

        oldestFirst.Items.Select(lead => lead.Id).ShouldBe(
        [
            new Guid("1e000000-0000-0000-0000-000000000001"),
            new Guid("1e000000-0000-0000-0000-000000000002"),
        ]);
        oldestFirst.TotalCount.ShouldBe(3);
        oldestSecond.Items.ShouldHaveSingleItem().Id.ShouldBe(new Guid("1e000000-0000-0000-0000-000000000003"));
        oldestSecond.TotalCount.ShouldBe(3);
    }

    [Fact]
    public async Task GetLeads_OmittedSort_PreservesCreatedNewestBehavior()
    {
        var db = Db(
            Lead("1e000000-0000-0000-0000-000000000001", Acme, Monday, updatedAt: Monday.AddDays(9)),
            Lead("1e000000-0000-0000-0000-000000000000", Acme, Monday, business: Bakery),
            Lead("1e000000-0000-0000-0000-000000000002", Acme, Monday.AddDays(1), business: DentistLowerCase),
            Lead("1e000000-0000-0000-0000-000000000003", Globex, Monday.AddDays(2)));
        var handler = new GetAll(db, StandingIn(Acme));

        // The omitted order is the zero wire value, newest saved first.
        new GetLeadsQuery().SortOrder.ShouldBe(LeadSortOrder.CreatedNewest);
        ((int)LeadSortOrder.CreatedNewest).ShouldBe(0);

        Guid[] expected =
        [
            new("1e000000-0000-0000-0000-000000000002"),
            new("1e000000-0000-0000-0000-000000000000"),
            new("1e000000-0000-0000-0000-000000000001"),
        ];

        // A later update does not move a lead when no order is named: creation, then id.
        var omitted = await handler.Handle(new GetLeadsQuery(), Token);
        var named = await handler.Handle(new GetLeadsQuery { SortOrder = LeadSortOrder.CreatedNewest }, Token);

        omitted.Items.Select(lead => lead.Id).ShouldBe(expected);
        omitted.TotalCount.ShouldBe(3);
        named.Items.ShouldBe(omitted.Items);
        named.TotalCount.ShouldBe(3);
    }

    [Fact]
    public async Task GetLead_AuthorizedReference_ReturnsNoProviderContentOrGlobalExistenceFlag()
    {
        var lead = Lead("1e000000-0000-0000-0000-000000000001", Acme, Monday, DomainLeadStatus.Reviewing);
        var db = Db(
            new LeadReadModel
            {
                Id = lead.Id,
                OrganizationId = Acme,
                BusinessId = Dentist,
                SourceSearchId = SourceSearch,
                Status = DomainLeadStatus.Reviewing,
                Note = "Call after the holidays.",
                CreatedAt = Monday,
                UpdatedAt = Monday.AddHours(2),
            },
            // Another organization's lead for the same business changes nothing in the answer.
            Lead("1e000000-0000-0000-0000-000000000002", Globex, Monday.AddDays(1), DomainLeadStatus.Qualified));

        var found = await new GetById(db).Handle(new GetLeadByIdQuery { Id = lead.Id }, Token);

        found.ShouldBe(new LeadDto(
            lead.Id,
            Acme,
            Dentist,
            "google-places",
            "ChIJdentist",
            "https://www.google.com/maps/search/?api=1&query=ChIJdentist&query_place_id=ChIJdentist",
            LeadStatus.Reviewing,
            Monday,
            Monday.AddHours(2),
            SourceSearch,
            "Call after the holidays."));

        // References and triage only: no company content, no creator and no flag saying the
        // business is known elsewhere.
        typeof(LeadDto).GetProperties().Select(property => property.Name).Order().ShouldBe(
        [
            nameof(LeadDto.BusinessId),
            nameof(LeadDto.CreatedAt),
            nameof(LeadDto.Id),
            nameof(LeadDto.MapsUrl),
            nameof(LeadDto.Note),
            nameof(LeadDto.OrganizationId),
            nameof(LeadDto.Source),
            nameof(LeadDto.SourcePlaceId),
            nameof(LeadDto.SourceSearchId),
            nameof(LeadDto.Status),
            nameof(LeadDto.UpdatedAt),
        ]);

        // A lead deleted between the gate and the read is simply gone.
        (await new GetById(db).Handle(new GetLeadByIdQuery { Id = new Guid("1e000000-0000-0000-0000-0000000000ff") }, Token))
            .ShouldBeNull();
    }

    [Fact]
    public async Task LeadMapsLink_ProviderId_IsEscapedWithoutReadingSourceSearchMetadata()
    {
        LeadMapsLink.For("ChIJ a/b&c=d?#").ShouldBe(
            "https://www.google.com/maps/search/?api=1&query=ChIJ%20a%2Fb%26c%3Dd%3F%23&query_place_id=ChIJ%20a%2Fb%26c%3Dd%3F%23");

        var db = Db(Lead("1e000000-0000-0000-0000-000000000001", Acme, Monday));

        var found = await new GetById(db).Handle(
            new GetLeadByIdQuery { Id = new Guid("1e000000-0000-0000-0000-000000000001") }, Token);
        var listed = await new GetAll(db, StandingIn(Acme)).Handle(new GetLeadsQuery(), Token);

        // The source search's words never reach the link, and the search is not even read.
        found.ShouldNotBeNull().MapsUrl.ShouldNotContain("dentists");
        listed.Items.ShouldHaveSingleItem().MapsUrl.ShouldBe(found.MapsUrl);
        _ = db.DidNotReceive().Searches;
        _ = db.DidNotReceive().SearchResults;
    }
}
