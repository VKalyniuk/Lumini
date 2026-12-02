using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Searches;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches;

public class SearchNavigationTests
{
    private static readonly Guid SearchId = Guid.Parse("d1000000-0000-0000-0000-000000000001");

    // Search grants only, as LG-007 decided them; Lead grants are LeadNavigationTests'.
    private static ProductGrants Grants(bool read, bool write) => new(read || write, write, LeadRead: false, LeadWrite: false);

    [Fact]
    public void SearchNavigation_ReadAndWriteGrants_ApplyDeclaredRoutesAndControls()
    {
        // The root opens the history, whatever the grants: the list's own guard decides next.
        SearchNavigation.RedirectFor("", Grants(read: true, write: false)).ShouldBe("searches");
        SearchNavigation.RedirectFor("/", Grants(read: true, write: true)).ShouldBe("searches");
        SearchNavigation.Detail(SearchId).ShouldBe($"searches/{SearchId}");

        // Read: list and detail, no New.
        SearchNavigation.ControlsFor(canRead: true, canWrite: false).ShouldBe(new SearchControls(ShowsSearches: true, ShowsNew: false));
        SearchNavigation.RedirectFor("searches", Grants(read: true, write: false)).ShouldBeNull();
        SearchNavigation.RedirectFor($"searches/{SearchId}", Grants(read: true, write: false)).ShouldBeNull();
        SearchNavigation.RedirectFor("searches/new", Grants(read: true, write: false)).ShouldBe("searches");
        SearchNavigation.RedirectFor("searches/new?x=1#top", Grants(read: true, write: false)).ShouldBe("searches");

        // Write covers Read and adds New.
        SearchNavigation.ControlsFor(canRead: false, canWrite: true).ShouldBe(new SearchControls(ShowsSearches: true, ShowsNew: true));
        SearchNavigation.RedirectFor("searches/new", Grants(read: false, write: true)).ShouldBeNull();
        SearchNavigation.RedirectFor("searches", Grants(read: true, write: true)).ShouldBeNull();

        // Neither: every Search page goes to the no-access screen; other pages are not decided here.
        SearchNavigation.ControlsFor(canRead: false, canWrite: false).ShouldBe(new SearchControls(ShowsSearches: false, ShowsNew: false));
        SearchNavigation.RedirectFor("searches", Grants(read: false, write: false)).ShouldBe("no-access");
        SearchNavigation.RedirectFor("searches/new", Grants(read: false, write: false)).ShouldBe("no-access");
        SearchNavigation.RedirectFor($"searches/{SearchId}", Grants(read: false, write: false)).ShouldBe("no-access");
        SearchNavigation.RedirectFor("change-password", Grants(read: false, write: false)).ShouldBeNull();
        SearchNavigation.RedirectFor("searchesque", Grants(read: false, write: false)).ShouldBeNull();
    }
}
