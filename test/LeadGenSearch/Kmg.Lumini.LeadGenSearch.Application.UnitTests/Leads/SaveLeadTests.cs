using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.LeadGenSearch.Application.Businesses;
using Kmg.Lumini.LeadGenSearch.Application.Businesses.ReadModels;
using Kmg.Lumini.LeadGenSearch.Application.Database;
using Kmg.Lumini.LeadGenSearch.Application.Leads;
using Kmg.Lumini.LeadGenSearch.Application.Leads.ReadModels;
using Kmg.Lumini.LeadGenSearch.Application.Searches;
using Kmg.Lumini.LeadGenSearch.Application.Searches.ReadModels;
using Kmg.Lumini.LeadGenSearch.Application.Sources;
using Kmg.Lumini.LeadGenSearch.Domain.Businesses;
using Kmg.Lumini.LeadGenSearch.Domain.Leads;
using Kmg.Lumini.LeadGenSearch.Domain.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Commands;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Queries;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using LeadStatus = Kmg.Lumini.LeadGenSearch.Domain.Leads.LeadStatus;
using SearchStatus = Kmg.Lumini.LeadGenSearch.Domain.Searches.SearchStatus;

namespace Kmg.Lumini.LeadGenSearch.Application.UnitTests.Leads;

public class SaveLeadTests
{
    private const string GooglePlaces = "google-places";

    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid Globex = new("0b000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeSearch = new("5e000000-0000-0000-0000-000000000001");
    private static readonly Guid GlobexSearch = new("5e000000-0000-0000-0000-000000000002");
    private static readonly Guid LaterAcmeSearch = new("5e000000-0000-0000-0000-000000000003");
    private static readonly DateTimeOffset Now = new(2026, 11, 3, 9, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _clock = new(Now);
    private readonly IRequestAuthorizer _authorizer = Substitute.For<IRequestAuthorizer>();
    private readonly IReadDb _db = Substitute.For<IReadDb>();
    private readonly IBusinessIdentityRepository _identities = Substitute.For<IBusinessIdentityRepository>();
    private readonly ILeadRepository _leads = Substitute.For<ILeadRepository>();
    private readonly ICallerContext _callerContext = Substitute.For<ICallerContext>();

    public SaveLeadTests()
    {
        _callerContext.ActiveOrganizationAsync(Arg.Any<CancellationToken>()).Returns(Acme);
        _db.Searches.Returns(new[]
        {
            Search(AcmeSearch, Acme),
            Search(GlobexSearch, Globex),
            Search(LaterAcmeSearch, Acme),
        }.AsQueryable());
        _db.SearchResults.Returns(new[]
        {
            Result(AcmeSearch, 1, "ChIJplace-One"),
            Result(AcmeSearch, 2, "ChIJplace-Two"),
            Result(GlobexSearch, 1, "ChIJplace-One"),
            Result(LaterAcmeSearch, 1, "ChIJplace-One"),
        }.AsQueryable());
        _db.BusinessIdentities.Returns(Array.Empty<BusinessIdentityReadModel>().AsQueryable());
        _db.Leads.Returns(Array.Empty<LeadReadModel>().AsQueryable());
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static SearchReadModel Search(Guid id, Guid organization) =>
        new()
        {
            Id = id,
            OrganizationId = organization,
            Query = "dentists",
            Location = "Utrecht",
            Status = SearchStatus.Completed,
            ResultCount = 2,
            ProviderRequestCount = 1,
            StartedAt = Now.AddDays(-1),
            FinishedAt = Now.AddDays(-1).AddSeconds(3),
        };

    private static SearchResultReadModel Result(Guid searchId, int rank, string placeId) =>
        new() { SearchId = searchId, Rank = rank, Source = GooglePlaces, SourcePlaceId = placeId };

    private static SaveLeadCommand Command(Guid? searchId = null, int rank = 1, Guid? organizationId = null) =>
        new() { SourceSearchId = searchId ?? AcmeSearch, Rank = rank, OrganizationId = organizationId };

    private SaveLead Handler() => new(_authorizer, _db, _identities, _leads, _callerContext, _clock);

    private Task<SaveLeadResultDto> Save(SaveLeadCommand? command = null) => Handler().Handle(command ?? Command(), Token);

    private BusinessIdentity Known(string placeId = "ChIJplace-One")
    {
        var identity = BusinessIdentity.Create(GooglePlaces, placeId);
        _identities.FindBySourcePlaceAsync(GooglePlaces, placeId, Arg.Any<CancellationToken>()).Returns(identity);
        return identity;
    }

    private Lead Held(Guid organization, BusinessIdentity identity, Guid searchId)
    {
        var lead = Lead.Create(organization, identity.Id, new SearchId(searchId), _clock);
        _leads.FindByOrganizationAndBusinessAsync(organization, identity.Id, Arg.Any<CancellationToken>()).Returns(lead);
        return lead;
    }

    private BusinessIdentity StagedIdentity() =>
        (BusinessIdentity)_identities.ReceivedCalls()
            .Single(call => call.GetMethodInfo().Name == nameof(IBusinessIdentityRepository.AddAsync))
            .GetArguments()[0]!;

    private Lead StagedLead() =>
        (Lead)_leads.ReceivedCalls()
            .Single(call => call.GetMethodInfo().Name == nameof(ILeadRepository.AddAsync))
            .GetArguments()[0]!;

    private async Task StagesNothing()
    {
        await _identities.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
        await _leads.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
        _identities.DidNotReceiveWithAnyArgs().Remove(default!);
        _leads.DidNotReceiveWithAnyArgs().Remove(default!);
    }

    [Fact]
    public async Task SaveLead_OmittedOrganization_UsesGateResolvedActiveTarget()
    {
        var saved = await Save(Command(organizationId: null));

        var lead = StagedLead();
        lead.OrganizationId.ShouldBe(Acme);
        saved.ShouldBe(new SaveLeadResultDto(lead.Id.Value, SaveLeadOutcome.Added));
        await _callerContext.Received(1).ActiveOrganizationAsync(Arg.Any<CancellationToken>());

        // A caller with no membership has no active organization to save into.
        _callerContext.ActiveOrganizationAsync(Arg.Any<CancellationToken>()).Returns((Guid?)null);
        _leads.ClearReceivedCalls();

        await Should.ThrowAsync<ForbiddenException>(() => Save(Command(organizationId: null)));
        await _leads.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task SaveLead_SearchReadRefused_DoesNotReadProofOrStageChanges()
    {
        _authorizer.AuthorizeAsync(Arg.Any<GetSearchByIdQuery>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new ForbiddenException("Read access over Search is required.")));

        await Should.ThrowAsync<ForbiddenException>(() => Save());

        await _authorizer.Received(1).AuthorizeAsync(
            Arg.Is<object>(request => request is GetSearchByIdQuery && ((GetSearchByIdQuery)request).Id == AcmeSearch),
            Arg.Any<CancellationToken>());
        _db.ReceivedCalls().ShouldBeEmpty();
        _identities.ReceivedCalls().ShouldBeEmpty();
        _leads.ReceivedCalls().ShouldBeEmpty();
    }

    [Theory]
    [InlineData("5e000000-0000-0000-0000-000000000002", 1, typeof(ForbiddenException))]
    [InlineData("5e000000-0000-0000-0000-000000000001", 3, typeof(NotFoundException))]
    [InlineData("5e000000-0000-0000-0000-0000000000ff", 1, typeof(NotFoundException))]
    [InlineData("00000000-0000-0000-0000-000000000000", 1, typeof(ArgumentException))]
    [InlineData("5e000000-0000-0000-0000-000000000001", 0, typeof(ArgumentException))]
    public async Task SaveLead_SourceMismatchOrMissingRank_RefusesWithoutStaging(string searchId, int rank, Type refusal)
    {
        // Another organization's search, a rank the search does not have, a search gone after the
        // gate looked, and a malformed proof.
        var thrown = await Record.ExceptionAsync(() => Save(Command(new Guid(searchId), rank)));

        thrown.ShouldBeOfType(refusal);
        if (refusal == typeof(ArgumentException))
        {
            // Rejected before the proof is looked up.
            _authorizer.ReceivedCalls().ShouldBeEmpty();
            _db.ReceivedCalls().ShouldBeEmpty();
        }

        _identities.ReceivedCalls().ShouldBeEmpty();
        _leads.ReceivedCalls().ShouldBeEmpty();
        await StagesNothing();
    }


    [Fact]
    public async Task SaveLead_ValidStoredRank_DerivesReferenceWithoutProviderCall()
    {
        var saved = await Save(Command(rank: 2));

        // Source and place id come from the stored result at the rank, exactly as stored.
        var identity = StagedIdentity();
        identity.Source.ShouldBe(GooglePlaces);
        identity.SourcePlaceId.ShouldBe("ChIJplace-Two");
        await _identities.Received(1).FindBySourcePlaceAsync(GooglePlaces, "ChIJplace-Two", Arg.Any<CancellationToken>());

        var lead = StagedLead();
        lead.BusinessId.ShouldBe(identity.Id);
        lead.SourceSearchId.ShouldBe(new SearchId(AcmeSearch));
        saved.Outcome.ShouldBe(SaveLeadOutcome.Added);

        // The handler cannot call a source: it is given none.
        typeof(SaveLead).GetConstructors().Single().GetParameters()
            .ShouldNotContain(parameter => parameter.ParameterType == typeof(IBusinessSource));
    }

    [Fact]
    public async Task SaveLead_NoSocialData_SavesReferenceWithoutVerification()
    {
        // A stored result holds a place id and nothing else: no website or social link to find
        // or verify before the save.
        var saved = await Save();

        saved.Outcome.ShouldBe(SaveLeadOutcome.Added);
        var lead = StagedLead();
        lead.Status.ShouldBe(LeadStatus.New);
        lead.Note.ShouldBeNull();
        StagedIdentity().SourcePlaceId.ShouldBe("ChIJplace-One");

        // Only the proof was read: no business content, no other identity or lead.
        _ = _db.Received(1).Searches;
        _ = _db.Received(1).SearchResults;
        _ = _db.DidNotReceive().BusinessIdentities;
        _ = _db.DidNotReceive().Leads;
    }

    [Fact]
    public async Task SaveLead_ExistingLead_ReturnsAlreadySavedWithoutChangingTriageOrSource()
    {
        var identity = Known();
        var existing = Held(Acme, identity, AcmeSearch);
        _clock.Advance(TimeSpan.FromHours(1));
        existing.UpdateTriage(LeadStatus.Qualified, "Call back on Monday", _clock);
        var updatedAt = existing.UpdatedAt;
        _clock.Advance(TimeSpan.FromHours(1));

        // Saved again from a later search of the same business.
        var saved = await Save(Command(LaterAcmeSearch));

        saved.ShouldBe(new SaveLeadResultDto(existing.Id.Value, SaveLeadOutcome.AlreadySaved));
        existing.Status.ShouldBe(LeadStatus.Qualified);
        existing.Note.ShouldBe("Call back on Monday");
        existing.SourceSearchId.ShouldBe(new SearchId(AcmeSearch));
        existing.CreatedAt.ShouldBe(Now);
        existing.UpdatedAt.ShouldBe(updatedAt);
        await StagesNothing();
    }

    [Fact]
    public async Task SaveLead_SameIdentityInAnotherOrganization_CreatesSeparateLead()
    {
        var identity = Known();
        var globexLead = Held(Globex, identity, GlobexSearch);

        var saved = await Save();

        var lead = StagedLead();
        lead.OrganizationId.ShouldBe(Acme);
        lead.BusinessId.ShouldBe(identity.Id);
        lead.Id.ShouldNotBe(globexLead.Id);
        saved.ShouldBe(new SaveLeadResultDto(lead.Id.Value, SaveLeadOutcome.Added));
        await _leads.Received(1).FindByOrganizationAndBusinessAsync(Acme, identity.Id, Arg.Any<CancellationToken>());

        // The shared identity is reused, not staged again.
        await _identities.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task SaveLead_NewIdentityAndLead_StageInOneCommandUnitOfWork()
    {
        var saved = await Save();

        var identity = StagedIdentity();
        var lead = StagedLead();
        lead.BusinessId.ShouldBe(identity.Id);
        lead.OrganizationId.ShouldBe(Acme);
        lead.CreatedAt.ShouldBe(Now);
        lead.UpdatedAt.ShouldBe(Now);
        saved.ShouldBe(new SaveLeadResultDto(lead.Id.Value, SaveLeadOutcome.Added));

        // Each is staged once and nothing else is done to the repositories: the command's one
        // commit stores both together, or neither.
        _identities.ReceivedCalls().Select(call => call.GetMethodInfo().Name)
            .ShouldBe([nameof(IBusinessIdentityRepository.FindBySourcePlaceAsync), nameof(IBusinessIdentityRepository.AddAsync)]);
        _leads.ReceivedCalls().Select(call => call.GetMethodInfo().Name)
            .ShouldBe([nameof(ILeadRepository.AddAsync)]);
    }

    [Fact]
    public async Task SaveLead_CommitConflict_IsNotCaughtOrAutomaticallyReplayed()
    {
        // The real mediator pipeline of this layer, with a commit that loses a race on the
        // unique key after the handler staged.
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication(new ConfigurationBuilder().Build());
        services.AddScoped(_ => _authorizer);
        services.AddScoped(_ => _db);
        services.AddScoped(_ => _identities);
        services.AddScoped(_ => _leads);
        services.AddScoped(_ => _callerContext);
        services.AddSingleton<TimeProvider>(_clock);
        services.AddTransient<IPipelineBehavior<SaveLeadCommand, SaveLeadResultDto>, LosingCommit>();
        await using var provider = services.BuildServiceProvider();

        var thrown = await Should.ThrowAsync<ConcurrencyConflictException>(
            () => provider.GetRequiredService<ISender>().Send(Command(), Token));

        thrown.Message.ShouldBe(ConcurrencyConflictException.DefaultMessage);
        await _leads.ReceivedWithAnyArgs(1).AddAsync(default!, default);
        await _identities.ReceivedWithAnyArgs(1).AddAsync(default!, default);
        await _authorizer.Received(1).AuthorizeAsync(Arg.Any<SaveLeadCommand>(), Arg.Any<CancellationToken>());
        await _authorizer.Received(1).AuthorizeAsync(Arg.Any<GetSearchByIdQuery>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteLead_ThenSaveAgain_CreatesNewDefaultLeadAndPreservesHistory()
    {
        var identity = Known();
        var deleted = Held(Acme, identity, AcmeSearch);
        deleted.UpdateTriage(LeadStatus.NotInterested, "Not a fit", _clock);
        deleted.MarkDeleted(_clock);

        // The deletion has been committed: the organization holds no lead for the business.
        _leads.FindByOrganizationAndBusinessAsync(Acme, identity.Id, Arg.Any<CancellationToken>()).Returns((Lead?)null);
        _clock.Advance(TimeSpan.FromDays(1));

        var saved = await Save();

        var lead = StagedLead();
        lead.Id.ShouldNotBe(deleted.Id);
        lead.BusinessId.ShouldBe(identity.Id);
        lead.Status.ShouldBe(LeadStatus.New);
        lead.Note.ShouldBeNull();
        lead.CreatedAt.ShouldBe(Now.AddDays(1));
        saved.ShouldBe(new SaveLeadResultDto(lead.Id.Value, SaveLeadOutcome.Added));

        // The shared identity and the search history stay: nothing is re-created or removed.
        await _identities.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
        _identities.DidNotReceiveWithAnyArgs().Remove(default!);
        _leads.DidNotReceiveWithAnyArgs().Remove(default!);
        _db.Searches.ShouldContain(search => search.Id == AcmeSearch);
    }

    /// <summary>Stands in for the unit of work: lets the handler stage, then fails the commit.</summary>
    private sealed class LosingCommit : IPipelineBehavior<SaveLeadCommand, SaveLeadResultDto>
    {
        public async Task<SaveLeadResultDto> Handle(
            SaveLeadCommand request,
            RequestHandlerDelegate<SaveLeadResultDto> next,
            CancellationToken cancellationToken)
        {
            await next(cancellationToken);
            throw new ConcurrencyConflictException(new InvalidOperationException("duplicate key value"));
        }
    }
}
