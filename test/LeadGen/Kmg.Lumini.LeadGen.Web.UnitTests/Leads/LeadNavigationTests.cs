using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Leads;
using Kmg.Lumini.LeadGen.Web.Searches;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Leads;

public class LeadNavigationTests
{
    private static readonly Guid LeadId = Guid.Parse("e1000000-0000-0000-0000-000000000001");

    private static ProductGrants Grants(bool searchRead = false, bool searchWrite = false, bool leadRead = false, bool leadWrite = false) =>
        new(searchRead || searchWrite, searchWrite, leadRead || leadWrite, leadWrite);

    [Fact]
    public void LeadNavigation_ReadOnlyOrUnauthorized_UsesPermittedDetailAndEditRoutes()
    {
        LeadNavigation.Detail(LeadId).ShouldBe($"leads/{LeadId}");
        LeadNavigation.Edit(LeadId).ShouldBe($"leads/{LeadId}/edit");
        LeadNavigation.New.ShouldBe("leads/new");

        // Lead Read alone: the list and an existing lead's detail, without Search Read; no New,
        // no Edit, no Delete, no source-search link.
        var reader = Grants(leadRead: true);
        LeadNavigation.ControlsFor(reader).ShouldBe(new LeadControls(
            ShowsLeads: true, ShowsNew: false, ShowsEdit: false, ShowsDelete: false, ShowsSourceSearch: false));
        LeadNavigation.RedirectFor("leads", reader).ShouldBeNull();
        LeadNavigation.RedirectFor($"leads/{LeadId}", reader).ShouldBeNull();
        LeadNavigation.RedirectFor("leads/new", reader).ShouldBe("leads");
        LeadNavigation.RedirectFor($"leads/{LeadId}/edit", reader).ShouldBe($"leads/{LeadId}");
        LeadNavigation.RedirectFor($"leads/{LeadId}/edit?x=1#top", reader).ShouldBe($"leads/{LeadId}");

        // The root and a Search page send a Lead-only member to the Leads, never to no-access.
        SearchNavigation.RedirectFor("", reader).ShouldBe("leads");
        SearchNavigation.RedirectFor("searches", reader).ShouldBe("leads");
        SearchNavigation.RedirectFor($"searches/{LeadId}", reader).ShouldBe("leads");

        // Lead Write without Search Read: edit and delete, but no New - a lead is created only
        // from a stored search result the caller can read.
        var writer = Grants(leadWrite: true);
        LeadNavigation.ControlsFor(writer).ShouldBe(new LeadControls(
            ShowsLeads: true, ShowsNew: false, ShowsEdit: true, ShowsDelete: true, ShowsSourceSearch: false));
        LeadNavigation.RedirectFor("leads/new", writer).ShouldBe("leads");
        LeadNavigation.RedirectFor($"leads/{LeadId}/edit", writer).ShouldBeNull();

        // Lead Write and Search Read: New too, and the source search is linked.
        var creator = Grants(searchRead: true, leadWrite: true);
        LeadNavigation.ControlsFor(creator).ShouldBe(new LeadControls(
            ShowsLeads: true, ShowsNew: true, ShowsEdit: true, ShowsDelete: true, ShowsSourceSearch: true));
        LeadNavigation.RedirectFor("leads/new", creator).ShouldBeNull();
        LeadNavigation.RedirectFor("/leads/new/", creator).ShouldBeNull();

        // Search only: every Lead page goes to the landing, the history.
        var searcher = Grants(searchWrite: true);
        LeadNavigation.ControlsFor(searcher).ShowsLeads.ShouldBeFalse();
        LeadNavigation.RedirectFor("leads", searcher).ShouldBe("searches");
        LeadNavigation.RedirectFor($"leads/{LeadId}", searcher).ShouldBe("searches");
        LeadNavigation.RedirectFor($"leads/{LeadId}/edit", searcher).ShouldBe("searches");

        // Neither: the no-access screen; pages that are not Lead pages are not decided here.
        LeadNavigation.RedirectFor("leads/new", ProductGrants.None).ShouldBe("no-access");
        LeadNavigation.RedirectFor($"leads/{LeadId}", ProductGrants.None).ShouldBe("no-access");
        LeadNavigation.RedirectFor("leadsque", ProductGrants.None).ShouldBeNull();
        LeadNavigation.RedirectFor("searches", ProductGrants.None).ShouldBeNull();
        LeadNavigation.RedirectFor("change-password", ProductGrants.None).ShouldBeNull();
    }
}
