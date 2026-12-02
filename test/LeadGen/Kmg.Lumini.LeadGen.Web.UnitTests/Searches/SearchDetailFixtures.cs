using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Commands;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches;

/// <summary>Scripted Search answers for the detail page's tests; no provider and no HTTP.</summary>
internal static class SearchDetailFixtures
{
    public static readonly Guid Acme = Guid.Parse("c2000000-0000-0000-0000-000000000001");
    public static readonly Guid AcmeNetherlands = Guid.Parse("c2000000-0000-0000-0000-000000000002");
    public static readonly Guid First = Guid.Parse("d1000000-0000-0000-0000-000000000001");

    public static SearchForm Form() => new() { Query = "bakery", Location = "Lviv, Ukraine" };

    /// <summary>A live business whose every provider field is recognisable, to prove it is never shown.</summary>
    public static FoundBusinessDto Business(int rank) => new(
        rank, $"live-place-{rank}", $"Live Bakery {rank}", "live-category", $"Live Street {rank}", $"+380-live-{rank}",
        $"https://live-bakery{rank}.example", $"https://maps.example/live-{rank}", 4.5, 10, "OPERATIONAL");

    public static Result<SearchRunDto> Run(Guid id, SearchStatus status, IncompleteReason reason, int count) =>
        Result<SearchRunDto>.Success(new SearchRunDto(id, status, reason, [.. Enumerable.Range(1, count).Select(Business)]));

    /// <summary>The stored search: metadata and references, given out of rank order.</summary>
    public static SearchDto Stored(Guid id, Guid organizationId) => new(
        id, organizationId, "bakery", "Lviv, Ukraine", SearchStatus.Partial, 2,
        new DateTimeOffset(2026, 11, 3, 9, 0, 0, TimeSpan.Zero), IncompleteReason.Timeout, 1,
        new DateTimeOffset(2026, 11, 3, 9, 0, 5, TimeSpan.Zero),
        [
            new SearchResultRefDto(2, "stored-place-2", "https://www.google.com/maps/place/?q=place_id:stored-place-2"),
            new SearchResultRefDto(1, "stored-place-1", "https://www.google.com/maps/place/?q=place_id:stored-place-1")
        ]);

    public static ISearchApi Api(Result<SearchRunDto> run, Func<Task<Result<SearchDto?>>> metadata)
    {
        var api = Substitute.For<ISearchApi>();
        api.RunAsync(Arg.Any<RunSearchCommand>(), Arg.Any<CancellationToken>()).Returns(run);
        api.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(_ => metadata());
        return api;
    }

    /// <summary>Every piece of text the detail view would put on the page.</summary>
    public static IReadOnlyList<string> Texts(SearchDetailView view) =>
    [
        .. view.Fields.SelectMany(field => new[] { field.Label, field.Text }),
        .. view.References.SelectMany(reference => new[] { reference.Maps.Text, reference.Maps.Href ?? string.Empty, reference.Maps.AccessibleName }),
        view.Outcome?.Text ?? string.Empty,
        view.Outcome?.Reason ?? string.Empty,
        view.OwnerNote ?? string.Empty
    ];

    /// <summary>The live provider values of <see cref="Business"/>, none of which may reach the page.</summary>
    public static IReadOnlyList<string> ProviderValues(int count) =>
    [
        .. Enumerable.Range(1, count).SelectMany(rank => new[]
        {
            $"Live Bakery {rank}", $"Live Street {rank}", $"+380-live-{rank}", $"live-bakery{rank}.example", $"maps.example/live-{rank}", $"live-place-{rank}"
        }),
        "live-category",
        "OPERATIONAL"
    ];
}
