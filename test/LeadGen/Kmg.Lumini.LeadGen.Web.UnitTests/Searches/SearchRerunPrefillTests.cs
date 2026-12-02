using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Commands;
using static Kmg.Lumini.LeadGen.Web.UnitTests.Searches.SearchDetailFixtures;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches;

public class SearchRerunPrefillTests
{
    private static readonly Guid Second = Guid.Parse("d1000000-0000-0000-0000-000000000002");
    private static readonly Guid NewRun = Guid.Parse("d1000000-0000-0000-0000-0000000000ff");

    private static readonly SearchControls ReadOnly = SearchNavigation.ControlsFor(canRead: true, canWrite: false);
    private static readonly SearchControls Writer = SearchNavigation.ControlsFor(canRead: true, canWrite: true);

    /// <summary>A stored search with its own query and location, owned by <paramref name="organizationId"/>.</summary>
    private static SearchDto Source(Guid id, Guid organizationId, string query, string location) =>
        Stored(id, organizationId) with { Query = query, Location = location };

    private static Task<Result<SearchDto?>> Found(SearchDto source) => Task.FromResult(Result<SearchDto?>.Success(source));

    /// <summary>
    /// Answers each read with the next scripted task and each run with a stored search; records
    /// every command sent.
    /// </summary>
    private static (ISearchApi Api, List<RunSearchCommand> Sent) Api(params Func<Guid, Task<Result<SearchDto?>>>[] reads)
    {
        var sent = new List<RunSearchCommand>();
        var readCount = 0;
        var api = Substitute.For<ISearchApi>();
        api.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                readCount++;
                return reads[Math.Min(readCount, reads.Length) - 1](call.Arg<Guid>());
            });
        api.RunAsync(Arg.Any<RunSearchCommand>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                sent.Add(call.Arg<RunSearchCommand>());
                return Task.FromResult(Run(NewRun, SearchStatus.Completed, IncompleteReason.None, 1));
            });
        return (api, sent);
    }

    private static string FromSearchOf(string path) => path[(path.IndexOf('=') + 1)..];

    [Fact]
    public void SearchRerun_ReadOnlyOrWriteCaller_ExposesOnlyPermittedEntry()
    {
        var stored = Stored(First, Acme);

        // Read only: the detail page keeps no Rerun control.
        SearchRerunPrefill.EntryFor(ReadOnly, stored).ShouldBeNull();

        // Search Write where the caller stands: Rerun opens New naming the source.
        SearchRerunPrefill.EntryFor(Writer, stored).ShouldBe($"searches/new?fromSearch={First}");

        // No stored search drawn - loading, refused - no entry either.
        SearchRerunPrefill.EntryFor(Writer, null).ShouldBeNull();

        // The rerun address itself is guarded as New: a reader opening it is sent to the history.
        var path = SearchNavigation.Rerun(First);
        SearchNavigation.RedirectFor(path, new ProductGrants(SearchRead: true, SearchWrite: false, LeadRead: false, LeadWrite: false)).ShouldBe("searches");
        SearchNavigation.RedirectFor(path, new ProductGrants(SearchRead: true, SearchWrite: true, LeadRead: false, LeadWrite: false)).ShouldBeNull();
    }

    [Fact]
    public async Task SearchRerun_EntryNavigation_DoesNotPost()
    {
        var (api, sent) = Api(_ => Found(Stored(First, Acme)));
        var entry = SearchRerunPrefill.EntryFor(Writer, Stored(First, Acme)).ShouldNotBeNull();

        // Opening the entry only reads the source; the form waits for the person.
        var prefill = new SearchRerunPrefill(api);
        var form = await prefill.LoadAsync(FromSearchOf(entry), Acme);

        form.ShouldNotBeNull();
        prefill.State.ShouldBe(SearchRerunPrefillState.Ready);
        sent.ShouldBeEmpty();
        await api.DidNotReceive().RunAsync(Arg.Any<RunSearchCommand>(), Arg.Any<CancellationToken>());
        await api.Received(1).GetByIdAsync(First, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SearchRerunPrefill_ValidSource_UsesAuthorizedStoredParametersOnly()
    {
        var (api, _) = Api(_ => Found(Source(First, Acme, "dentist", "Krakow, Poland")));
        var prefill = new SearchRerunPrefill(api);

        var form = (await prefill.LoadAsync(First.ToString(), Acme)).ShouldNotBeNull();

        // The stored DTO's query and location, as stored; nothing from the URL beyond the id.
        form.Query.ShouldBe("dentist");
        form.Location.ShouldBe("Krakow, Poland");
        prefill.SourceId.ShouldBe(First);
        prefill.SourceOrganizationId.ShouldBe(Acme);
        prefill.TargetOrganizationId.ShouldBe(Acme);

        // The command carries only those two values: no organization, no results.
        var command = form.ToCommand().ShouldNotBeNull();
        (command.OrganizationId, command.Query, command.Location).ShouldBe(((Guid?)null, "dentist", "Krakow, Poland"));

        // An answer for another search is not the source asked for: nothing is filled.
        var (otherApi, _) = Api(_ => Found(Source(Second, Acme, "florist", "Gdansk, Poland")));
        var mismatched = new SearchRerunPrefill(otherApi);
        (await mismatched.LoadAsync(First.ToString(), Acme)).ShouldBeNull();
        mismatched.State.ShouldBe(SearchRerunPrefillState.Failed);
    }

    [Fact]
    public async Task SearchRerunPrefill_MalformedDeniedMissingOrFailedSource_CannotSubmitAndOffersExit()
    {
        // Not an id: nothing is looked up.
        foreach (var malformed in new[] { "not-a-guid", "", Guid.Empty.ToString(), "<script>" })
        {
            var (api, _) = Api(_ => Found(Stored(First, Acme)));
            var prefill = new SearchRerunPrefill(api);

            (await prefill.LoadAsync(malformed, Acme)).ShouldBeNull();

            prefill.State.ShouldBe(SearchRerunPrefillState.Invalid);
            await api.DidNotReceive().GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
            var view = prefill.View(Acme, "Acme");
            view.ShowsForm.ShouldBeFalse();
            view.CanSubmit.ShouldBeFalse();
            view.ExitPath.ShouldBe("searches/new");
            view.Announcement.ShouldNotBeNull().Text.ShouldBe(SearchMessages.RerunSourceInvalid);
        }

        // Denied, missing, empty or failed: no form to run, the plain New search instead.
        var answers = new (Func<Guid, Task<Result<SearchDto?>>> Read, string Message, bool Retry)[]
        {
            (_ => Task.FromResult(Result<SearchDto?>.Failure("Forbidden.", HttpStatusCode.Forbidden)), SearchMessages.SearchUnavailable, false),
            (_ => Task.FromResult(Result<SearchDto?>.Failure("Not found.", HttpStatusCode.NotFound)), SearchMessages.SearchUnavailable, false),
            (_ => Task.FromResult(Result<SearchDto?>.Success(null)), SearchMessages.SearchUnavailable, false),
            (_ => Task.FromException<Result<SearchDto?>>(new HttpRequestException("The network is down.")), SearchMessages.LoadFailed, true)
        };

        foreach (var (read, message, retry) in answers)
        {
            var (api, sent) = Api(read);
            var prefill = new SearchRerunPrefill(api);
            var run = new SearchRunState(api);

            (await prefill.LoadAsync(First.ToString(), Acme)).ShouldBeNull();

            prefill.State.ShouldBe(SearchRerunPrefillState.Failed);
            prefill.CanSubmit(Acme).ShouldBeFalse();

            // Even a form someone filled in is not sent.
            (await prefill.RunAsync(run, Form(), Acme)).ShouldBeNull();
            sent.ShouldBeEmpty();

            var view = prefill.View(Acme, "Acme");
            view.ShowsForm.ShouldBeFalse();
            view.CanSubmit.ShouldBeFalse();
            view.SourceText.ShouldBeNull();
            view.ExitPath.ShouldBe("searches/new");
            view.OffersRetry.ShouldBe(retry);
            var announcement = view.Announcement.ShouldNotBeNull();
            announcement.Text.ShouldBe(message);
            announcement.IsAlert.ShouldBeTrue();
        }
    }

    [Fact]
    public async Task SearchRerunPrefill_LoadingThenReady_PreventsEarlyEditingAndAllowsValidatedChanges()
    {
        var answer = new TaskCompletionSource<Result<SearchDto?>>();
        var (api, sent) = Api(_ => answer.Task);
        var prefill = new SearchRerunPrefill(api);
        var run = new SearchRunState(api);

        var loading = prefill.LoadAsync(First.ToString(), Acme);

        // Loading: the inputs are locked and Run search sends nothing.
        prefill.State.ShouldBe(SearchRerunPrefillState.Loading);
        prefill.AllowsEditing.ShouldBeFalse();
        var early = prefill.View(Acme, "Acme");
        early.ShowsForm.ShouldBeTrue();
        early.InputsDisabled.ShouldBeTrue();
        early.CanSubmit.ShouldBeFalse();
        (await prefill.RunAsync(run, Form(), Acme)).ShouldBeNull();
        sent.ShouldBeEmpty();

        answer.SetResult(Result<SearchDto?>.Success(Stored(First, Acme)));
        var form = (await loading).ShouldNotBeNull();

        // Ready: both values are editable and go through LG-007's validation.
        prefill.AllowsEditing.ShouldBeTrue();
        var ready = prefill.View(Acme, "Acme");
        ready.InputsDisabled.ShouldBeFalse();
        ready.CanSubmit.ShouldBeTrue();

        form.Query = "  ";
        form.Location = new string('x', SearchForm.MaxLength + 1);
        form.ToCommand().ShouldBeNull();
        form.QueryError.ShouldBe(SearchMessages.QueryRequired);
        form.LocationError.ShouldBe(SearchMessages.TooLong(SearchForm.MaxLength));

        form.Query = "pastry shop";
        form.Location = "Odesa, Ukraine";
        form.ToCommand().ShouldNotBeNull().Query.ShouldBe("pastry shop");
        form.QueryError.ShouldBeNull();
    }

    [Fact]
    public async Task SearchRerun_ForeignReachableSource_DisplaysActiveOwnerWithoutSwitching()
    {
        var (api, sent) = Api(_ => Found(Stored(First, AcmeNetherlands)));
        var prefill = new SearchRerunPrefill(api);
        var run = new SearchRunState(api);

        var form = (await prefill.LoadAsync(First.ToString(), Acme)).ShouldNotBeNull();

        // The new run's owner is the organization the caller stands in; the source's is named apart.
        var view = prefill.View(Acme, "Acme");
        view.TargetText.ShouldBe(SearchMessages.RunsIn("Acme"));
        view.OwnerNote.ShouldBe(SearchMessages.RerunSourceElsewhere(AcmeNetherlands));
        view.OwnerNote.ShouldNotBeNull().ShouldContain("does not switch");
        prefill.TargetOrganizationId.ShouldBe(Acme);

        // Run search is the confirmation; the run names no organization, so it is stored in Acme.
        await prefill.RunAsync(run, form, Acme);
        sent.ShouldHaveSingleItem().OrganizationId.ShouldBeNull();
        run.Live.ShouldNotBeNull().OrganizationId.ShouldBe(Acme);

        // A source in the organization the caller stands in needs no note.
        var (ownApi, _) = Api(_ => Found(Stored(First, Acme)));
        var own = new SearchRerunPrefill(ownApi);
        await own.LoadAsync(First.ToString(), Acme);
        own.View(Acme, "Acme").OwnerNote.ShouldBeNull();
    }

    [Fact]
    public async Task SearchRerun_ExplicitSubmit_UsesEditedInputsWithoutHistoricalIdOrOrganization()
    {
        var (api, sent) = Api(_ => Found(Stored(First, AcmeNetherlands)));
        var prefill = new SearchRerunPrefill(api);
        var run = new SearchRunState(api);

        var form = (await prefill.LoadAsync(First.ToString(), Acme)).ShouldNotBeNull();
        form.Query = "  croissants ";
        form.Location = "Lviv, Ukraine, old town";

        var destination = await prefill.RunAsync(run, form, Acme);

        // One command, the edited inputs trimmed, no organization; a fresh search is opened.
        var command = sent.ShouldHaveSingleItem();
        (command.OrganizationId, command.Query, command.Location).ShouldBe(((Guid?)null, "croissants", "Lviv, Ukraine, old town"));
        destination.ShouldBe($"searches/{NewRun}");
        destination.ShouldNotContain(First.ToString());
        run.Live.ShouldNotBeNull().SearchId.ShouldBe(NewRun);

        // The source was only read, once.
        await api.Received(1).GetByIdAsync(First, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SearchRerun_StateChangedBeforeLoadCompletes_RejectsStalePrefill()
    {
        // A switch while the read is out: its answer fills nothing.
        var slow = new TaskCompletionSource<Result<SearchDto?>>();
        var (api, sent) = Api(_ => slow.Task);
        var prefill = new SearchRerunPrefill(api);

        var loading = prefill.LoadAsync(First.ToString(), Acme);
        prefill.ContextChanged(AcmeNetherlands).ShouldBeTrue();
        slow.SetResult(Result<SearchDto?>.Success(Stored(First, Acme)));

        (await loading).ShouldBeNull();
        prefill.State.ShouldBe(SearchRerunPrefillState.None);
        prefill.SourceId.ShouldBeNull();
        prefill.View(AcmeNetherlands, "Acme Netherlands").SourceText.ShouldBeNull();

        // A newer source overtakes an older read: only the newer one fills the form.
        var older = new TaskCompletionSource<Result<SearchDto?>>();
        var (raceApi, _) = Api(_ => older.Task, id => Found(Source(id, Acme, "newer", "Kyiv, Ukraine")));
        var racing = new SearchRerunPrefill(raceApi);

        var first = racing.LoadAsync(First.ToString(), Acme);
        var second = await racing.LoadAsync(Second.ToString(), Acme);
        older.SetResult(Result<SearchDto?>.Success(Source(First, Acme, "older", "Lviv, Ukraine")));

        (await first).ShouldBeNull();
        second.ShouldNotBeNull().Query.ShouldBe("newer");
        racing.SourceId.ShouldBe(Second);

        // A sign-out or a leave while the read is out drops it the same way.
        var pending = new TaskCompletionSource<Result<SearchDto?>>();
        var (leaveApi, _) = Api(_ => pending.Task);
        var left = new SearchRerunPrefill(leaveApi);
        var leaving = left.LoadAsync(First.ToString(), Acme);
        left.Clear();
        pending.SetResult(Result<SearchDto?>.Success(Stored(First, Acme)));
        (await leaving).ShouldBeNull();
        left.State.ShouldBe(SearchRerunPrefillState.None);

        sent.ShouldBeEmpty();
    }

    [Fact]
    public async Task SearchRerun_PlainNewOrDifferentSource_ClearsPriorProvenanceAndInputs()
    {
        var (api, _) = Api(id => Found(Source(id, id == First ? Acme : AcmeNetherlands, $"query-{id}", $"location-{id}")));
        var prefill = new SearchRerunPrefill(api);

        var fromFirst = (await prefill.LoadAsync(First.ToString(), Acme)).ShouldNotBeNull();
        fromFirst.Query.ShouldBe($"query-{First}");

        // Another source: its own inputs and provenance, nothing of the first.
        var fromSecond = (await prefill.LoadAsync(Second.ToString(), Acme)).ShouldNotBeNull();
        fromSecond.Query.ShouldBe($"query-{Second}");
        fromSecond.Location.ShouldBe($"location-{Second}");
        prefill.SourceId.ShouldBe(Second);
        prefill.View(Acme, "Acme").SourceText.ShouldBe(SearchMessages.RerunSource(Second));
        prefill.View(Acme, "Acme").OwnerNote.ShouldBe(SearchMessages.RerunSourceElsewhere(AcmeNetherlands));

        // Plain New: no source, no owner note, no provenance; the page starts from an empty form.
        (await prefill.LoadAsync(null, Acme)).ShouldBeNull();
        prefill.State.ShouldBe(SearchRerunPrefillState.None);
        prefill.SourceId.ShouldBeNull();
        prefill.SourceOrganizationId.ShouldBeNull();
        var plain = prefill.View(Acme, "Acme");
        plain.SourceText.ShouldBeNull();
        plain.SourcePath.ShouldBeNull();
        plain.OwnerNote.ShouldBeNull();
        plain.Announcement.ShouldBeNull();
        plain.CanSubmit.ShouldBeTrue();
        plain.FocusKey.ShouldBe("new");

        await api.Received(2).GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SearchRerun_ReloadOrSwitch_ReauthorizesWithoutSubmitting()
    {
        // The second read answers as the new context's grants do: the source is out of reach.
        var (api, sent) = Api(
            _ => Found(Stored(First, Acme)),
            _ => Task.FromResult(Result<SearchDto?>.Failure("Forbidden.", HttpStatusCode.Forbidden)),
            _ => Found(Stored(First, Acme)));
        var prefill = new SearchRerunPrefill(api);
        var run = new SearchRunState(api);

        (await prefill.LoadAsync(First.ToString(), Acme)).ShouldNotBeNull();

        // The same context is no reason to read again.
        prefill.ContextChanged(Acme).ShouldBeFalse();

        // A switch drops the prefill; the same URL is read again for the new context.
        prefill.ContextChanged(AcmeNetherlands).ShouldBeTrue();
        prefill.SourceId.ShouldBeNull();
        (await prefill.LoadAsync(First.ToString(), AcmeNetherlands)).ShouldBeNull();
        prefill.State.ShouldBe(SearchRerunPrefillState.Failed);
        prefill.CanSubmit(AcmeNetherlands).ShouldBeFalse();

        // A reload is a fresh view reading the URL again; it is authorized again and waits for Run search.
        var reloaded = new SearchRerunPrefill(api);
        (await reloaded.LoadAsync(First.ToString(), Acme)).ShouldNotBeNull();

        // A prefill held for another organization than the caller now stands in sends nothing.
        reloaded.CanSubmit(AcmeNetherlands).ShouldBeFalse();
        (await reloaded.RunAsync(run, Form(), AcmeNetherlands)).ShouldBeNull();

        sent.ShouldBeEmpty();
        await api.Received(3).GetByIdAsync(First, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SearchRerun_RecoveryOrRepeatedActivation_NeverAutomaticallyReplaysPost()
    {
        var reads = 0;
        var sent = new List<RunSearchCommand>();
        var answer = new TaskCompletionSource<Result<SearchRunDto>>();
        var api = Substitute.For<ISearchApi>();
        api.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(_ => ++reads == 1
                ? Task.FromException<Result<SearchDto?>>(new HttpRequestException("The network is down."))
                : Found(Stored(First, Acme)));
        api.RunAsync(Arg.Any<RunSearchCommand>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                sent.Add(call.Arg<RunSearchCommand>());
                return answer.Task;
            });

        var prefill = new SearchRerunPrefill(api);
        var run = new SearchRunState(api);

        // A failed read, then the explicit retry: reads only.
        (await prefill.LoadAsync(First.ToString(), Acme)).ShouldBeNull();
        prefill.View(Acme, "Acme").OffersRetry.ShouldBeTrue();
        var form = (await prefill.LoadAsync(First.ToString(), Acme)).ShouldNotBeNull();
        sent.ShouldBeEmpty();

        // Repeated activation while the run is out sends one request.
        var firstClick = prefill.RunAsync(run, form, Acme);
        (await prefill.RunAsync(run, form, Acme)).ShouldBeNull();
        (await prefill.RunAsync(run, form, Acme)).ShouldBeNull();
        sent.Count.ShouldBe(1);

        // The answer is lost: the outcome is unknown and the history is offered, not a replay.
        answer.SetException(new HttpRequestException("The connection was reset."));
        (await firstClick).ShouldBeNull();
        run.Phase.ShouldBe(SearchRunPhase.OutcomeUnknown);
        run.Problem.ShouldNotBeNull().Recovery.ShouldBe(SearchRecovery.CheckHistory);
        (await prefill.RunAsync(run, form, Acme)).ShouldBeNull();

        // A session recovery or a switch reads the source again and still sends nothing.
        prefill.ContextChanged(AcmeNetherlands).ShouldBeTrue();
        (await prefill.LoadAsync(First.ToString(), AcmeNetherlands)).ShouldNotBeNull();
        run.ContextChanged(AcmeNetherlands);
        sent.Count.ShouldBe(1);
    }

    [Fact]
    public async Task SearchRerun_Presentation_ExposesAccessibleSourceTargetAndLoadingState()
    {
        var answer = new TaskCompletionSource<Result<SearchDto?>>();
        var (api, _) = Api(_ => answer.Task);
        var prefill = new SearchRerunPrefill(api);

        var loading = prefill.LoadAsync(First.ToString(), Acme);

        // Loading is a polite status, in words; the target is named from the start.
        var busy = prefill.View(Acme, "Acme");
        var status = busy.Announcement.ShouldNotBeNull();
        status.Text.ShouldBe(SearchMessages.RerunLoading);
        status.Role.ShouldBe("status");
        status.Live.ShouldBe("polite");
        busy.TargetText.ShouldBe(SearchMessages.RunsIn("Acme"));
        busy.SourceText.ShouldBeNull();
        busy.FocusKey.ShouldBe($"rerun:{First}");

        answer.SetResult(Result<SearchDto?>.Success(Stored(First, AcmeNetherlands)));
        await loading;

        // Ready: the source is named with a link to its own page; the focus key does not move.
        var ready = prefill.View(Acme, "Acme");
        ready.Announcement.ShouldBeNull();
        ready.SourceText.ShouldBe(SearchMessages.RerunSource(First));
        ready.SourceText.ShouldNotBeNull().ShouldContain(First.ToString());
        ready.SourcePath.ShouldBe($"searches/{First}");
        ready.TargetText.ShouldContain("Acme");
        ready.FocusKey.ShouldBe(busy.FocusKey);

        // Nothing of the source's results reaches the words on the page or the address.
        var texts = new[] { ready.SourceText, ready.SourcePath, ready.TargetText, ready.OwnerNote ?? string.Empty };
        foreach (var text in texts)
        {
            text.ShouldNotContain("stored-place");
            text.ShouldNotContain("maps");
        }

        SearchNavigation.Rerun(First).ShouldBe($"searches/new?fromSearch={First}");
    }

    [Fact]
    public async Task SearchRerunPrefill_LocationLoaded_PreservesEditableUnresolvedGeographyGuidance()
    {
        var (api, sent) = Api(_ => Found(Source(First, Acme, "bakery", "  springfield ")));
        var prefill = new SearchRerunPrefill(api);
        var run = new SearchRunState(api);

        var form = (await prefill.LoadAsync(First.ToString(), Acme)).ShouldNotBeNull();

        // The entered text as stored: no country added, nothing resolved or matched.
        form.Location.ShouldBe("  springfield ");

        // The same guidance as any New search, and the location stays the person's to change.
        var view = prefill.View(Acme, "Acme");
        view.LocationGuidance.ShouldBe(SearchMessages.LocationGuidance);
        view.LocationGuidance.ShouldContain("country or region");
        view.InputsDisabled.ShouldBeFalse();

        form.Location = "Springfield, Illinois, USA";
        await prefill.RunAsync(run, form, Acme);
        sent.ShouldHaveSingleItem().Location.ShouldBe("Springfield, Illinois, USA");
    }
}
