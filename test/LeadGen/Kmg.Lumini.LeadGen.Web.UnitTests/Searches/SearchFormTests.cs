using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Commands;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches;

public class SearchFormTests
{
    private static readonly Guid Acme = Guid.Parse("c2000000-0000-0000-0000-000000000001");

    [Theory]
    [InlineData("", "Lviv")]
    [InlineData("   ", "Lviv")]
    [InlineData("bakery", "")]
    [InlineData("bakery", " \t ")]
    public async Task SearchForm_InvalidTrimmedInput_DoesNotSubmit(string query, string location)
    {
        var api = Substitute.For<ISearchApi>();
        var run = new SearchRunState(api);
        var form = new SearchForm { Query = query, Location = location };

        var destination = await run.RunAsync(form, Acme);

        destination.ShouldBeNull();
        run.Phase.ShouldBe(SearchRunPhase.Idle);
        (form.QueryError ?? form.LocationError).ShouldNotBeNull();
        await api.DidNotReceiveWithAnyArgs().RunAsync(default!, default);

        // Over 200 characters after trimming is refused as well; exactly 200 is not.
        var tooLong = new SearchForm { Query = new string('q', SearchForm.MaxLength + 1), Location = "Lviv" };
        tooLong.ToCommand().ShouldBeNull();
        tooLong.QueryError.ShouldBe("Use at most 200 characters.");
        tooLong.LocationError.ShouldBeNull();

        var atLimit = new SearchForm { Query = "  " + new string('q', SearchForm.MaxLength) + "  ", Location = "Lviv" };
        atLimit.ToCommand().ShouldNotBeNull();
        atLimit.QueryError.ShouldBeNull();
    }

    [Fact]
    public void SearchForm_ValidInput_OmitsOrganizationAndOffersRunCancel()
    {
        var form = new SearchForm { Query = "bakery", Location = "Lviv, Ukraine" };

        var command = form.ToCommand().ShouldNotBeNull();

        // No organization: the service stores the search where the caller stands.
        command.OrganizationId.ShouldBeNull();
        form.QueryError.ShouldBeNull();
        form.LocationError.ShouldBeNull();

        // The page runs or cancels back to the history, and names the organization read-only.
        SearchMessages.RunLabel.ShouldBe("Run search");
        SearchMessages.CancelLabel.ShouldBe("Cancel");
        SearchForm.CancelPath.ShouldBe(SearchNavigation.List);
        SearchMessages.RunsIn("Acme").ShouldBe("The search runs in Acme.");
        typeof(SearchForm).GetProperties().Select(property => property.Name)
            .ShouldNotContain(name => name.Contains("Organization", StringComparison.Ordinal));
        typeof(SearchMessages).GetFields().Select(field => field.Name)
            .ShouldNotContain(name => name.Contains("Save", StringComparison.Ordinal) || name.Contains("Edit", StringComparison.Ordinal));
    }

    [Fact]
    public void SearchForm_FreeTextLocation_ShowsCountryGuidanceAndProviderInterpretationScope()
    {
        SearchMessages.LocationLabel.ShouldBe("Location");
        SearchMessages.LocationGuidance.ShouldContain("country or region");
        SearchMessages.LocationGuidance.ShouldContain("Paris, France");
        SearchMessages.LocationGuidance.ShouldContain("provider interprets this text");
        SearchMessages.LocationGuidance.ShouldContain("LeadGen does not check or resolve it");

        // An ambiguous location is not refused or corrected: the form stays free text.
        var form = new SearchForm { Query = "bakery", Location = "Springfield" };
        form.ToCommand().ShouldNotBeNull().Location.ShouldBe("Springfield");
        form.Location = "Springfield, Illinois";
        form.ToCommand().ShouldNotBeNull().Location.ShouldBe("Springfield, Illinois");

        // After the run, it is labelled as entered text, never as an area.
        SearchMessages.EnteredLocationLabel.ShouldBe("Entered location");
    }

    [Fact]
    public void SearchForm_QualifiedLocation_SubmitsTrimmedTextWithoutResolution()
    {
        var form = new SearchForm { Query = "  coffee roasters ", Location = "  Paris, France \t" };

        var command = form.ToCommand().ShouldNotBeNull();

        command.Query.ShouldBe("coffee roasters");
        command.Location.ShouldBe("Paris, France");

        // The contract carries the text and nothing else: no coordinates, no resolved area.
        typeof(RunSearchCommand).GetProperties().Select(property => property.Name)
            .ShouldBe(["OrganizationId", "Query", "Location"], ignoreOrder: true);
    }
}
