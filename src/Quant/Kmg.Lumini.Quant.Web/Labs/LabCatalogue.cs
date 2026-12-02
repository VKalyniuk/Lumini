using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The one registry of the built labs (spec Q-007, lab registry; DEC-26: built labs only, no
/// "coming soon" entries). The Labs menu, the catalogue <c>/labs</c> and the home page all read
/// it. Ids and slugs come from the engine; display strings from <see cref="CatalogueText"/>, by id.
/// </summary>
public static class LabCatalogue
{
    /// <summary>The most labs <see cref="Featured"/> holds.</summary>
    public const int MaxFeatured = 3;

    /// <summary>The built labs, in catalogue order.</summary>
    public static IReadOnlyList<LabEntry> Built { get; } =
    [
        new(
            Lab01.Id,
            Lab01.Slug,
            LabGroup.ProbabilityAndStatistics,
            10,
            "v=1&s=3f9a01c2"),
        new(
            Lab02.Id,
            Lab02.Slug,
            LabGroup.ProbabilityAndStatistics,
            10,
            "v=1&s=3f9a01c2"),
        new(
            Lab03.Id,
            Lab03.Slug,
            LabGroup.ProbabilityAndStatistics,
            10,
            "v=1&s=3f9a01c2"),
        new(
            Lab04.Id,
            Lab04.Slug,
            LabGroup.ProbabilityAndStatistics,
            10,
            "v=1&s=3f9a01c2"),
        new(
            Lab05.Id,
            Lab05.Slug,
            LabGroup.ProbabilityAndStatistics,
            10,
            "v=1&s=3f9a01c2"),
        new(
            Lab13.Id,
            Lab13.Slug,
            LabGroup.ProbabilityAndStatistics,
            10,
            "v=1&s=3f9a01c2"),
        new(
            Lab14.Id,
            Lab14.Slug,
            LabGroup.ProbabilityAndStatistics,
            12,
            "v=1&s=3f9a01c2"),
        new(
            Lab06.Id,
            Lab06.Slug,
            LabGroup.ProbabilityAndStatistics,
            10,
            "v=1&s=3f9a01c2"),
        new(
            Lab07.Id,
            Lab07.Slug,
            LabGroup.ProbabilityAndStatistics,
            10,
            "v=1&s=3f9a01c2&reps=1"),
        new(
            Lab08.Id,
            Lab08.Slug,
            LabGroup.QuantitativeFinance,
            10,
            "v=1&s=3f9a01c2&paths=200"),
        new(
            Lab09.Id,
            Lab09.Slug,
            LabGroup.QuantitativeFinance,
            10,
            "v=1&s=3f9a01c2"),
        new(
            Lab10.Id,
            Lab10.Slug,
            LabGroup.QuantitativeFinance,
            15,
            "v=1&s=3f9a01c2"),
        new(
            Lab11.Id,
            Lab11.Slug,
            LabGroup.QuantitativeFinance,
            15,
            "v=1&s=3f9a01c2"),
        new(
            Lab15.Id,
            Lab15.Slug,
            LabGroup.QuantitativeFinance,
            15,
            "v=1&s=3f9a01c2"),
        new(
            Lab12.Id,
            Lab12.Slug,
            LabGroup.QuantitativeFinance,
            15,
            "v=1&s=3f9a01c2&paths=1000"),
    ];

    /// <summary>The lab the home page's hero shows: LAB01 (DEC-32), whatever else is built.</summary>
    public static LabEntry Hero { get; } = Get(Lab01.Id);

    /// <summary>The labs the home page's "Start here" shows: the built labs, at most <see cref="MaxFeatured"/>.</summary>
    public static IReadOnlyList<LabEntry> Featured { get; } = [.. Built.Take(MaxFeatured)];

    /// <summary>The groups that have at least one built lab, in enum order.</summary>
    public static IReadOnlyList<LabGroup> Groups { get; } =
        [.. Enum.GetValues<LabGroup>().Where(group => Built.Any(entry => entry.Group == group))];

    /// <summary>The built lab with id <paramref name="id"/>.</summary>
    /// <exception cref="KeyNotFoundException">No built lab has that id.</exception>
    public static LabEntry Get(string id) =>
        Built.FirstOrDefault(entry => string.Equals(entry.Id, id, StringComparison.Ordinal))
        ?? throw new KeyNotFoundException($"No built lab has the id '{id}'.");

    /// <summary>The built labs in <paramref name="group"/>, in catalogue order.</summary>
    public static IReadOnlyList<LabEntry> InGroup(LabGroup group) =>
        [.. Built.Where(entry => entry.Group == group)];
}
