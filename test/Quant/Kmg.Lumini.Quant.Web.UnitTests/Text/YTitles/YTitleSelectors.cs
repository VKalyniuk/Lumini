using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text.YTitles;

/// <summary>
/// The y titles of one lab's charts, each a selector over a bundle (spec Q-060, R12):
/// <c>ChartTitleWidthsTests</c> evaluates every selector on every language's bundle, so a
/// translation by the recipe needs its titles' widths in <c>ChartTitleWidths</c> and edits no test.
/// Each lab has its own file; the test finds them by reflection.
/// </summary>
public abstract class YTitleSelectors
{
    /// <summary>Every lab's selectors in this assembly.</summary>
    public static IReadOnlyList<YTitleSelectors> All { get; } =
    [
        .. typeof(YTitleSelectors).Assembly.GetTypes()
            .Where(type => type.IsSubclassOf(typeof(YTitleSelectors)) && !type.IsAbstract)
            .OrderBy(type => type.Name, StringComparer.Ordinal)
            .Select(type => (YTitleSelectors)Activator.CreateInstance(type, nonPublic: true)!),
    ];

    /// <summary>The lab's y titles, as selectors over a bundle.</summary>
    public abstract IReadOnlyList<Func<QuantText, string>> Titles { get; }

    /// <summary>Every y title of every lab in every supported language, in order.</summary>
    public static IReadOnlyList<string> InEveryLanguage() =>
    [
        .. All.SelectMany(lab => lab.Titles)
            .SelectMany(title => QuantLanguage.Supported.Select(language => title(QuantText.For(language)))),
    ];
}
