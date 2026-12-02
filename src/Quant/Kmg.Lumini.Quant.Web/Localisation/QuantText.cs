using System.Reflection;
using Kmg.Lumini.Quant.Web.Text;
using Kmg.Lumini.Quant.Web.Text.Es;
using Kmg.Lumini.Quant.Web.Text.Uk;

namespace Kmg.Lumini.Quant.Web.Localisation;

/// <summary>
/// The text of the converted classes in one language (spec Q-059, R3, R11; spec Q-060, R3): one
/// instance of each, the language's subclass where the table has one and the English class
/// otherwise, and the <see cref="Web.Text.Formulas"/> built from its <see cref="FormulaText"/>. A
/// bundle is built once per language and shared (<see cref="For(QuantLanguage)"/>); a server page
/// reads the request's, an island receives its own as a cascading value (R13).
/// </summary>
public sealed class QuantText
{
    // The translated classes per language: a factory for each subclass, written out with `new`
    // (no reflection, so trimming keeps them). A class has a language only when this table has a
    // subclass of it for that language, and the subclass overrides every virtual member.
    private static readonly IReadOnlyDictionary<QuantLanguage, IReadOnlyList<Func<object>>> Factories =
        new Dictionary<QuantLanguage, IReadOnlyList<Func<object>>>
        {
            [QuantLanguage.Es] =
            [
                () => new SiteTextEs(),
                () => new HomeTextEs(),
                () => new CatalogueTextEs(),
                () => new AboutTextEs(),
                () => new NotFoundTextEs(),
                () => new Lab01ChartTextEs(),
                () => new LabTextEs(),
                () => new Lab01TextEs(),
                () => new FormulaTextEs(),
                () => new Lab02TextEs(),
                () => new Lab03TextEs(),
                () => new Lab04TextEs(),
                () => new Lab05TextEs(),
                () => new Lab06TextEs(),
                () => new Lab07TextEs(),
                () => new Lab08TextEs(),
                () => new Lab09TextEs(),
                () => new MethodologyTextEs(),
                () => new Lab10TextEs(),
                () => new Lab11TextEs(),
                () => new Lab12TextEs(),
                () => new Lab13TextEs(),
                () => new Lab14TextEs(),
                () => new Lab15TextEs(),
            ],
            [QuantLanguage.Uk] =
            [
                () => new SiteTextUk(),
                () => new HomeTextUk(),
                () => new CatalogueTextUk(),
                () => new AboutTextUk(),
                () => new NotFoundTextUk(),
                () => new Lab01ChartTextUk(),
                () => new LabTextUk(),
                () => new Lab01TextUk(),
                () => new FormulaTextUk(),
                () => new Lab02TextUk(),
                () => new Lab03TextUk(),
                () => new Lab04TextUk(),
                () => new Lab05TextUk(),
                () => new Lab06TextUk(),
                () => new Lab07TextUk(),
                () => new Lab08TextUk(),
                () => new Lab09TextUk(),
                () => new MethodologyTextUk(),
                () => new Lab10TextUk(),
                () => new Lab11TextUk(),
                () => new Lab12TextUk(),
                () => new Lab13TextUk(),
                () => new Lab14TextUk(),
                () => new Lab15TextUk(),
            ],
        };

    private static readonly IReadOnlyDictionary<QuantLanguage, QuantText> Bundles =
        QuantLanguage.Supported.ToDictionary(language => language, language => Create(language, FactoriesOf(language)));

    private readonly Lazy<Formulas> _formulas;

    private QuantText(QuantLanguage language, List<object> texts)
    {
        Language = language;
        Site = Pick(texts, () => new SiteText());
        Home = Pick(texts, () => new HomeText());
        Catalogue = Pick(texts, () => new CatalogueText());
        About = Pick(texts, () => new AboutText());
        NotFound = Pick(texts, () => new NotFoundText());
        Lab01Chart = Pick(texts, () => new Lab01ChartText());
        Lab = Pick(texts, () => new LabText());
        Lab01 = Pick(texts, () => new Lab01Text());
        Lab02 = Pick(texts, () => new Lab02Text());
        Lab03 = Pick(texts, () => new Lab03Text());
        Lab04 = Pick(texts, () => new Lab04Text());
        Lab05 = Pick(texts, () => new Lab05Text());
        Lab06 = Pick(texts, () => new Lab06Text());
        Lab07 = Pick(texts, () => new Lab07Text());
        Lab08 = Pick(texts, () => new Lab08Text());
        Lab09 = Pick(texts, () => new Lab09Text());
        Lab10 = Pick(texts, () => new Lab10Text());
        Lab11 = Pick(texts, () => new Lab11Text());
        Lab12 = Pick(texts, () => new Lab12Text());
        Lab13 = Pick(texts, () => new Lab13Text());
        Lab14 = Pick(texts, () => new Lab14Text());
        Lab15 = Pick(texts, () => new Lab15Text());
        Methodology = Pick(texts, () => new MethodologyText());
        Formula = Pick(texts, () => new FormulaText());
        _formulas = new Lazy<Formulas>(() => new Formulas(Formula));
    }

    /// <summary>The translated subclasses per language, the types of the table's factories.</summary>
    public static IReadOnlyDictionary<QuantLanguage, IReadOnlyList<Type>> Translations { get; } =
        Factories.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlyList<Type>)[.. pair.Value.Select(factory => factory().GetType())]);

    /// <summary>The bundle's language.</summary>
    public QuantLanguage Language { get; }

    /// <summary>The strings the whole site shares.</summary>
    public SiteText Site { get; }

    /// <summary>The home page's strings.</summary>
    public HomeText Home { get; }

    /// <summary>The catalogue's strings and each built lab's title, question and prerequisites.</summary>
    public CatalogueText Catalogue { get; }

    /// <summary>The About page's strings.</summary>
    public AboutText About { get; }

    /// <summary>The not-found page's strings.</summary>
    public NotFoundText NotFound { get; }

    /// <summary>The strings LAB01's chart renders, on the LAB01 page and in the home page's hero.</summary>
    public Lab01ChartText Lab01Chart { get; }

    /// <summary>The strings every lab shares (spec Q-060, R3).</summary>
    public LabText Lab { get; }

    /// <summary>LAB01's strings.</summary>
    public Lab01Text Lab01 { get; }

    /// <summary>LAB02's strings.</summary>
    public Lab02Text Lab02 { get; }

    /// <summary>LAB03's strings.</summary>
    public Lab03Text Lab03 { get; }

    /// <summary>LAB04's strings.</summary>
    public Lab04Text Lab04 { get; }

    /// <summary>LAB05's strings.</summary>
    public Lab05Text Lab05 { get; }

    /// <summary>LAB06's strings.</summary>
    public Lab06Text Lab06 { get; }

    /// <summary>LAB07's strings.</summary>
    public Lab07Text Lab07 { get; }

    /// <summary>LAB08's strings.</summary>
    public Lab08Text Lab08 { get; }

    /// <summary>LAB09's strings.</summary>
    public Lab09Text Lab09 { get; }

    /// <summary>LAB10's strings.</summary>
    public Lab10Text Lab10 { get; }

    /// <summary>LAB11's strings.</summary>
    public Lab11Text Lab11 { get; }

    /// <summary>LAB12's strings.</summary>
    public Lab12Text Lab12 { get; }

    /// <summary>LAB13's strings.</summary>
    public Lab13Text Lab13 { get; }

    /// <summary>LAB14's strings.</summary>
    public Lab14Text Lab14 { get; }

    /// <summary>LAB15's strings.</summary>
    public Lab15Text Lab15 { get; }

    /// <summary>The Methodology page's strings.</summary>
    public MethodologyText Methodology { get; }

    /// <summary>The prose words inside the formulas (spec Q-060, R5).</summary>
    public FormulaText Formula { get; }

    /// <summary>Every formula in this bundle's language, built from <see cref="Formula"/> once, on first use.</summary>
    public Formulas Formulas => _formulas.Value;

    /// <summary>The bundle of <paramref name="language"/>, built once and shared.</summary>
    public static QuantText For(QuantLanguage language)
    {
        ArgumentNullException.ThrowIfNull(language);
        return Bundles[language];
    }

    /// <summary>
    /// A new bundle of <paramref name="language"/> from <paramref name="factories"/>, each making
    /// an instance of a subclass of a converted class; a class none of them makes is English.
    /// <see cref="For(QuantLanguage)"/> answers the table's; a test passes its own.
    /// </summary>
    public static QuantText Create(QuantLanguage language, IEnumerable<Func<object>> factories)
    {
        ArgumentNullException.ThrowIfNull(language);
        ArgumentNullException.ThrowIfNull(factories);
        return new QuantText(language, [.. factories.Select(factory => factory())]);

    }

    /// <summary>
    /// The languages <paramref name="page"/> has, in <see cref="QuantLanguage.Supported"/> order:
    /// English, and every language in which each class its <see cref="PageTextAttribute"/> names
    /// has a translation in <see cref="Translations"/>.
    /// </summary>
    /// <exception cref="ArgumentException">The page carries no <see cref="PageTextAttribute"/>.</exception>
    public static IReadOnlyList<QuantLanguage> PageLanguages(Type page) => PageLanguages(page, Translations);

    /// <summary>
    /// The languages <paramref name="page"/> has with <paramref name="translations"/> as the table
    /// of translated subclasses per language; <see cref="PageLanguages(Type)"/> passes the real one.
    /// </summary>
    /// <exception cref="ArgumentException">The page carries no <see cref="PageTextAttribute"/>.</exception>
    public static IReadOnlyList<QuantLanguage> PageLanguages(
        Type page,
        IReadOnlyDictionary<QuantLanguage, IReadOnlyList<Type>> translations)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(translations);
        var attribute = page.GetCustomAttribute<PageTextAttribute>(inherit: false)
            ?? throw new ArgumentException($"The page '{page.FullName}' does not declare its text with [PageText].", nameof(page));

        return
        [
            .. QuantLanguage.Supported.Where(language =>
                language == QuantLanguage.En
                || attribute.TextTypes.All(text => HasTranslation(text, language, translations))),
        ];
    }

    /// <summary>
    /// The languages <paramref name="page"/> is offered in (DEC-437): its
    /// <see cref="PageLanguages(Type)"/> that <paramref name="offered"/> enables, in the enabled
    /// list's order.
    /// </summary>
    public static IReadOnlyList<QuantLanguage> Offered(Type page, IOfferedLanguages offered)
    {
        ArgumentNullException.ThrowIfNull(offered);
        return Offered(page, offered.Offered, Translations);
    }

    /// <summary>
    /// The languages <paramref name="page"/> is offered in with <paramref name="translations"/> as
    /// the table of translated subclasses; <see cref="Offered(Type, IOfferedLanguages)"/> passes the real one.
    /// </summary>
    public static IReadOnlyList<QuantLanguage> Offered(
        Type page,
        IReadOnlyList<QuantLanguage> offered,
        IReadOnlyDictionary<QuantLanguage, IReadOnlyList<Type>> translations)
    {
        ArgumentNullException.ThrowIfNull(offered);
        var languages = PageLanguages(page, translations);
        return [.. offered.Where(languages.Contains)];
    }

    private static IReadOnlyList<Func<object>> FactoriesOf(QuantLanguage language) =>
        Factories.TryGetValue(language, out var factories) ? factories : [];

    private static bool HasTranslation(
        Type text,
        QuantLanguage language,
        IReadOnlyDictionary<QuantLanguage, IReadOnlyList<Type>> translations) =>
        translations.TryGetValue(language, out var types) && types.Any(type => type.IsSubclassOf(text));

    private static T Pick<T>(List<object> texts, Func<T> english)
        where T : class =>
        texts.OfType<T>().SingleOrDefault() ?? english();
}
