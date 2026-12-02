using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;
using Kmg.Lumini.Quant.Web.Text.Es;
using Kmg.Lumini.Quant.Web.Text.Uk;
using Kmg.Lumini.Quant.Web.UnitTests.Localisation.Samples;

namespace Kmg.Lumini.Quant.Web.UnitTests.Localisation;

// The text bundles and the languages a page has (spec Q-059, R3, R11; DEC-437): a page has a
// language only when every text class it names is translated into it, it is offered in those of
// them the settings enable, and a bundle takes the English class for a class without a subclass.
// The translation gates are generic (spec Q-060, R12): the classes come from the bundle's property
// types, the method arguments from the samples files, so a translation by the recipe edits no test.
public class QuantTextTests
{
    // The converted classes, the only ones the table may hold a subclass of: the bundle's text
    // properties' types (spec Q-060, R3, R12). Formulas is built from FormulaText, not translated.
    private static readonly Type[] Converted =
    [
        .. typeof(QuantText).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(property => property.PropertyType)
            .Where(type => type.Namespace == typeof(SiteText).Namespace && type != typeof(Formulas)),
    ];

    private static readonly Regex Placeholder = new(@"\{\d+\}", RegexOptions.CultureInvariant);

    private static readonly Regex DigitGroup = new(@"\p{Nd}+", RegexOptions.CultureInvariant);

    [Fact]
    public void PageLanguages_EveryClassTranslated_IncludesThatLanguage()
    {
        var table = Table(
            (QuantLanguage.Es, [typeof(FakeShellTextEs), typeof(FakePageTextEs)]),
            (QuantLanguage.Uk, [typeof(FakeShellTextUk), typeof(FakePageTextUk)]));

        QuantText.PageLanguages(typeof(FakePage), table).ShouldBe([QuantLanguage.En, QuantLanguage.Es, QuantLanguage.Uk]);
    }

    [Fact]
    public void PageLanguages_OneTextClassUntranslated_IsEnglishOnly()
    {
        // The page text has a Spanish subclass but the shell text has none; the shell text has a
        // Ukrainian one but the page text has none.
        var table = Table(
            (QuantLanguage.Es, [typeof(FakePageTextEs)]),
            (QuantLanguage.Uk, [typeof(FakeShellTextUk)]));

        QuantText.PageLanguages(typeof(FakePage), table).ShouldBe([QuantLanguage.En]);

        // A page that does not declare its text has no languages to answer.
        Should.Throw<ArgumentException>(() => QuantText.PageLanguages(typeof(UndeclaredPage), table));
    }

    [Fact]
    public void Offered_LanguageNotEnabled_IsExcluded()
    {
        var table = Table(
            (QuantLanguage.Es, [typeof(FakeShellTextEs), typeof(FakePageTextEs)]),
            (QuantLanguage.Uk, [typeof(FakeShellTextUk), typeof(FakePageTextUk)]));
        var settings = Substitute.For<IOfferedLanguages>();
        settings.Offered.Returns([QuantLanguage.En, QuantLanguage.Uk]);

        QuantText.Offered(typeof(FakePage), settings.Offered, table).ShouldBe([QuantLanguage.En, QuantLanguage.Uk]);

        // Enabled but untranslated is not offered either.
        settings.Offered.Returns([QuantLanguage.En, QuantLanguage.Es, QuantLanguage.Uk]);
        var spanishOnly = Table((QuantLanguage.Es, [typeof(FakeShellTextEs), typeof(FakePageTextEs)]));
        QuantText.Offered(typeof(FakePage), settings.Offered, spanishOnly).ShouldBe([QuantLanguage.En, QuantLanguage.Es]);

        // English only: the real table's overload reads the settings it is given.
        settings.Offered.Returns([QuantLanguage.En]);
        QuantText.Offered(typeof(FakePage), settings).ShouldBe([QuantLanguage.En]);
    }

    [Fact]
    public void For_LanguageWithoutSubclass_UsesEnglishClass()
    {
        // A bundle from a table with a Spanish SiteText only: that class is Spanish, the rest English.
        var bundle = QuantText.Create(QuantLanguage.Es, [() => new FakeSiteTextEs()]);

        bundle.Language.ShouldBe(QuantLanguage.Es);
        bundle.Site.ShouldBeOfType<FakeSiteTextEs>();
        bundle.Home.GetType().ShouldBe(typeof(HomeText));
        bundle.Catalogue.GetType().ShouldBe(typeof(CatalogueText));
        bundle.About.GetType().ShouldBe(typeof(AboutText));
        bundle.NotFound.GetType().ShouldBe(typeof(NotFoundText));
        bundle.Lab01Chart.GetType().ShouldBe(typeof(Lab01ChartText));

        // The real bundles: each class is the table's subclass for the language, or else English.
        foreach (var language in QuantLanguage.Supported)
        {
            var real = QuantText.For(language);
            real.Language.ShouldBe(language);
            object[] texts = [.. Converted.Select(type => TextOf(real, type))];
            for (var i = 0; i < Converted.Length; i++)
            {
                var translated = QuantText.Translations.TryGetValue(language, out var types)
                    ? types.SingleOrDefault(type => type.IsSubclassOf(Converted[i]))
                    : null;
                texts[i].GetType().ShouldBe(translated ?? Converted[i]);
            }
        }

        QuantText.For(QuantLanguage.En).Site.GetType().ShouldBe(typeof(SiteText));
    }

    [Fact]
    public void For_SameLanguage_ReturnsCachedBundle()
    {
        foreach (var language in QuantLanguage.Supported)
        {
            QuantText.For(language).ShouldBeSameAs(QuantText.For(language));
        }

        QuantText.For(QuantLanguage.Es).ShouldNotBeSameAs(QuantText.For(QuantLanguage.En));
    }

    [Fact]
    public void For_EveryLanguage_ExposesEveryLabTextClass()
    {
        Type[] labs =
        [
            typeof(LabText), typeof(Lab01Text), typeof(Lab02Text), typeof(Lab03Text), typeof(Lab04Text), typeof(Lab05Text),
            typeof(Lab06Text), typeof(Lab07Text), typeof(Lab08Text), typeof(Lab09Text), typeof(Lab10Text), typeof(Lab11Text),
            typeof(Lab12Text), typeof(Lab13Text), typeof(Lab14Text), typeof(Lab15Text), typeof(MethodologyText),
            typeof(FormulaText),
        ];
        Converted.ShouldBeUnique();
        foreach (var type in labs)
        {
            Converted.ShouldContain(type);
        }

        foreach (var language in QuantLanguage.Supported)
        {
            var bundle = QuantText.For(language);
            foreach (var type in labs)
            {
                TextOf(bundle, type).ShouldBeAssignableTo(type);
            }

            bundle.Lab.ShouldBeAssignableTo<LabText>();
            bundle.Lab01.ShouldBeAssignableTo<Lab01Text>();
            bundle.Lab12.ShouldBeAssignableTo<Lab12Text>();
            bundle.Lab13.ShouldBeAssignableTo<Lab13Text>();
            bundle.Lab14.ShouldBeAssignableTo<Lab14Text>();
            bundle.Lab15.ShouldBeAssignableTo<Lab15Text>();
            bundle.Methodology.ShouldBeAssignableTo<MethodologyText>();
            bundle.Formula.ShouldBeAssignableTo<FormulaText>();
        }
    }

    [Fact]
    public void Formulas_SameBundle_BuiltOnce()
    {
        foreach (var language in QuantLanguage.Supported)
        {
            QuantText.For(language).Formulas.ShouldBeSameAs(QuantText.For(language).Formulas);
        }

        // Built from the bundle's own words, once per bundle.
        var bundle = QuantText.Create(QuantLanguage.Es, [() => new FakeFormulaTextEs()]);
        var formulas = bundle.Formulas;
        bundle.Formulas.ShouldBeSameAs(formulas);
        formulas.ShouldNotBeSameAs(QuantText.For(QuantLanguage.Es).Formulas);
        formulas.UniformDensity.Value.ShouldContain("<mtext>para</mtext>");
        QuantText.For(QuantLanguage.En).Formulas.UniformDensity.Value.ShouldContain("<mtext>for</mtext>");
    }

    // Spec Q-060, R7 and R8: the pilot's classes are in the table, so the bundle carries them.
    [Fact]
    public void Translations_Spanish_IncludeLabLab01AndFormulaText()
    {
        QuantText.Translations[QuantLanguage.Es].ShouldContain(typeof(LabTextEs));
        QuantText.Translations[QuantLanguage.Es].ShouldContain(typeof(Lab01TextEs));
        QuantText.Translations[QuantLanguage.Es].ShouldContain(typeof(FormulaTextEs));

        var bundle = QuantText.For(QuantLanguage.Es);
        bundle.Lab.ShouldBeOfType<LabTextEs>();
        bundle.Lab01.ShouldBeOfType<Lab01TextEs>();
        bundle.Formula.ShouldBeOfType<FormulaTextEs>();
        bundle.Lab.Play.ShouldNotBe(QuantText.For(QuantLanguage.En).Lab.Play);
    }

    [Fact]
    public void Translations_Ukrainian_IncludeLabLab01AndFormulaText()
    {
        QuantText.Translations[QuantLanguage.Uk].ShouldContain(typeof(LabTextUk));
        QuantText.Translations[QuantLanguage.Uk].ShouldContain(typeof(Lab01TextUk));
        QuantText.Translations[QuantLanguage.Uk].ShouldContain(typeof(FormulaTextUk));

        var bundle = QuantText.For(QuantLanguage.Uk);
        bundle.Lab.ShouldBeOfType<LabTextUk>();
        bundle.Lab01.ShouldBeOfType<Lab01TextUk>();
        bundle.Formula.ShouldBeOfType<FormulaTextUk>();
        bundle.Lab01.WhatYouSee.ShouldNotBe(QuantText.For(QuantLanguage.En).Lab01.WhatYouSee);
    }

    [Fact]
    public void Translation_EveryVirtualMethod_RendersEveryArgument()
    {
        var samples = TextSamples.All.ToDictionary(set => set.Text);
        samples.Values.Select(set => set.Text).ShouldAllBe(type => Converted.Contains(type));
        var methods = 0;
        foreach (var text in Converted)
        {
            var english = Activator.CreateInstance(text)!;
            var translations = TranslationsOf(text).Select(type => Activator.CreateInstance(type)!).ToList();
            foreach (var method in VirtualMethods(text))
            {
                methods++;
                samples.TryGetValue(text, out var set).ShouldBeTrue($"{text.Name} has no samples file");
                foreach (var arguments in Arguments(method, set!))
                {
                    var expected = Render(method, english, arguments);
                    foreach (var translation in translations)
                    {
                        var label = $"{translation.GetType().Name}.{method.Name}({string.Join(", ", arguments)})";
                        var actual = Render(method, translation, arguments);
                        (actual is null).ShouldBe(expected is null, label);
                        if (expected is null)
                        {
                            continue;
                        }

                        actual!.Count.ShouldBe(expected.Count, label);
                        for (var i = 0; i < expected.Count; i++)
                        {
                            // Empty exactly when English is: a sentence English leaves out
                            // (LAB09's RawSentence with raw returns off) stays out.
                            if (string.IsNullOrEmpty(expected[i]))
                            {
                                actual[i].ShouldBeNullOrEmpty(label);
                                continue;
                            }

                            actual[i].ShouldNotBeNullOrWhiteSpace(label);
                            DigitGroups(actual[i]).ShouldBe(DigitGroups(expected[i]), label);
                        }
                    }
                }
            }
        }

        methods.ShouldBeGreaterThan(0);

        // The check finds a translation that drops a number.
        var fake = new FakeLabTextEs();
        var reason = new Kmg.Lumini.Quant.LabEngine.NeedsAtLeastObservations(2);
        DigitGroups(fake.ForUndefined(reason)).ShouldNotBe(DigitGroups(new LabText().ForUndefined(reason)));
    }

    [Fact]
    public void Translation_EveryStringMember_KeepsEnglishPlaceholders()
    {
        foreach (var (_, types) in QuantText.Translations)
        {
            foreach (var type in types)
            {
                Mismatched(type).ShouldBeEmpty($"{type.Name} changes a template's placeholders");
            }
        }

        // The check finds a template that loses a placeholder.
        Mismatched(typeof(FakeLabTextEs)).ShouldBe(["LabText.PreviewTagNarrow"]);
    }

    [Fact]
    public void TextClasses_NoInstanceMember_ReadsAnotherTextClass()
    {
        // No text class reads another's instance member, builds another, or reads a bundle: a
        // translation is then only the class's own subclass (spec Q-060, R2).
        foreach (var text in Converted)
        {
            CrossReads(text).ShouldBeEmpty($"{text.Name} reads another text class");
        }

        // The check finds a class that reads one.
        CrossReads(typeof(FakeReadsLabText)).ShouldBe(
            ["FakeReadsLabText..ctor reads LabText..ctor", "FakeReadsLabText.get_Lead reads LabText.get_UnderP"],
            ignoreOrder: true);
    }

    // Spec Q-066, DEC-455: Lab14Text alone decides whether the LAB14 page is offered in a language,
    // its card and Methodology paragraph being translated with the spec: the real table without
    // Lab14Text's subclasses leaves the page English alone.
    [Fact]
    public void Lab14Text_WithoutTranslation_PageIsEnglishOnly()
    {
        var withoutLab14 = QuantText.Translations.ToDictionary(
            row => row.Key,
            row => (IReadOnlyList<Type>)[.. row.Value.Where(type => !type.IsSubclassOf(typeof(Lab14Text)))]);

        QuantText.PageLanguages(typeof(Lab14Page), withoutLab14).ShouldBe([QuantLanguage.En]);

        // Lab14Text alone keeps the page English: the page's other classes are translated.
        QuantText.PageLanguages(typeof(Lab14PageWithoutLabText), withoutLab14).ShouldBe(QuantLanguage.Supported);

        // The card and the Methodology paragraph are translated.
        var en = QuantText.For(QuantLanguage.En);
        foreach (var language in QuantLanguage.Supported.Where(language => language != QuantLanguage.En))
        {
            var bundle = QuantText.For(language);
            bundle.Catalogue.Lab14Title.ShouldNotBe(en.Catalogue.Lab14Title, language.ToString());
            bundle.Catalogue.Lab14Question.ShouldNotBe(en.Catalogue.Lab14Question, language.ToString());
            bundle.Catalogue.Lab14Prerequisites.ShouldNotBe(en.Catalogue.Lab14Prerequisites, language.ToString());
            bundle.Methodology.StreamsLab14.ShouldNotBe(en.Methodology.StreamsLab14, language.ToString());
        }
    }

    // Spec Q-070, DEC-455: as LAB14's, Lab15Text alone decides whether the LAB15 page is offered in
    // a language, its card and Methodology paragraphs being translated with the specs.
    [Fact]
    public void Lab15Text_WithoutTranslation_PageIsEnglishOnly()
    {
        var withoutLab15 = QuantText.Translations.ToDictionary(
            row => row.Key,
            row => (IReadOnlyList<Type>)[.. row.Value.Where(type => !type.IsSubclassOf(typeof(Lab15Text)))]);

        QuantText.PageLanguages(typeof(Lab15Page), withoutLab15).ShouldBe([QuantLanguage.En]);

        // Lab15Text alone keeps the page English: the page's other classes are translated.
        QuantText.PageLanguages(typeof(Lab15PageWithoutLabText), withoutLab15).ShouldBe(QuantLanguage.Supported);

        // The card and the Methodology paragraphs are translated.
        var en = QuantText.For(QuantLanguage.En);
        foreach (var language in QuantLanguage.Supported.Where(language => language != QuantLanguage.En))
        {
            var bundle = QuantText.For(language);
            bundle.Catalogue.Lab15Title.ShouldNotBe(en.Catalogue.Lab15Title, language.ToString());
            bundle.Catalogue.Lab15Question.ShouldNotBe(en.Catalogue.Lab15Question, language.ToString());
            bundle.Catalogue.Lab15Prerequisites.ShouldNotBe(en.Catalogue.Lab15Prerequisites, language.ToString());
            bundle.Methodology.StreamsLab15.ShouldNotBe(en.Methodology.StreamsLab15, language.ToString());
            bundle.Methodology.StochasticVolatility.ShouldNotBe(en.Methodology.StochasticVolatility, language.ToString());
        }
    }

    [Fact]
    public void Translation_EverySubclass_OverridesEveryVirtualMember()
    {
        foreach (var (language, types) in QuantText.Translations)
        {
            language.ShouldNotBe(QuantLanguage.En);
            types.Select(type => type.BaseType).ShouldBeUnique();
            foreach (var type in types)
            {
                Converted.ShouldContain(type.BaseType!, $"{type.Name} does not translate a converted class directly");
                Unoverridden(type).ShouldBeEmpty($"{type.Name} leaves members English");
            }
        }

        // The check finds a partial translation.
        Unoverridden(typeof(FakeSiteTextEs)).ShouldContain("SiteText.get_AllLabs");
        Unoverridden(typeof(FakeShellTextEs)).ShouldBeEmpty();
    }

    [Fact]
    public void Translation_SpokenPowers_AreInLanguageAndAgreeAcrossLabs()
    {
        // Every English lab class reads E notation with DEC-57's words (spec Q-061, R1).
        var english = new SpokenPowers("{0} times 10 to the power {1}", "{0} times 10 to the power minus {1}");
        var labs = Converted.Where(type => type.GetProperty(nameof(Lab01Text.PowerOfTenSpoken)) is not null).ToList();
        labs.Count.ShouldBe(15);
        foreach (var lab in labs)
        {
            SpokenPowersOf(lab).ShouldBe(english, lab.Name);
        }

        // In a language, every translated lab class speaks the same pair, in that language (R5, R6).
        foreach (var (language, types) in QuantText.Translations)
        {
            var pairs = types
                .Where(type => type.BaseType!.GetProperty(nameof(Lab01Text.PowerOfTenSpoken)) is not null)
                .Select(type => (type.Name, Powers: SpokenPowersOf(type)))
                .ToList();
            pairs.ShouldNotBeEmpty(language.ToString());
            foreach (var (name, powers) in pairs)
            {
                powers.ShouldBe(pairs[0].Powers, $"{name} speaks E notation unlike {pairs[0].Name}");
                foreach (var template in new[] { powers.Positive, powers.Negative })
                {
                    template.ShouldNotBe(english.Positive, name);
                    template.ShouldNotBe(english.Negative, name);
                    template.ShouldNotContain("times", Case.Insensitive, name);
                    template.ShouldNotContain("power", Case.Insensitive, name);
                }
            }
        }
    }

    // A text class's spoken E notation templates, from a new instance.
    private static SpokenPowers SpokenPowersOf(Type type)
    {
        var text = Activator.CreateInstance(type)!;
        return (SpokenPowers)type.GetProperty("Powers")!.GetValue(text)!;
    }

    // The bundle's instance of text class type.
    private static object TextOf(QuantText bundle, Type type) =>
        typeof(QuantText).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Single(property => property.PropertyType == type)
            .GetValue(bundle)!;

    // The translated subclasses of an English class, in every language.
    private static IEnumerable<Type> TranslationsOf(Type english) =>
        QuantText.Translations.Values.SelectMany(types => types).Where(type => type.BaseType == english);

    // An English class's virtual methods with arguments (property accessors excluded).
    private static IEnumerable<MethodInfo> VirtualMethods(Type english) =>
        english.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.IsVirtual && !method.IsFinal && !method.IsSpecialName && method.GetParameters().Length > 0);

    // The argument lists for a method: each parameter in turn takes each of its samples, the others
    // their first sample. A parameter without samples fails.
    private static IEnumerable<object?[]> Arguments(MethodInfo method, TextSamples samples)
    {
        var parameters = method.GetParameters();
        var values = parameters
            .Select(parameter => samples.For(method, parameter)
                ?? throw new ShouldAssertException($"{method.DeclaringType!.Name}.{method.Name}: no sample for '{parameter.Name}'"))
            .ToList();
        values.ShouldAllBe(list => list.Count > 0, method.Name);
        for (var p = 0; p < parameters.Length; p++)
        {
            foreach (var value in values[p])
            {
                var arguments = values.Select(list => list[0]).ToArray();
                arguments[p] = value;
                yield return arguments;
            }
        }
    }

    // A method's result on an instance as a list of strings (one for a string); null for null. The
    // English throwing on a sample fails.
    private static List<string>? Render(MethodInfo method, object instance, object?[] arguments)
    {
        object? result;
        try
        {
            result = method.Invoke(instance, arguments);
        }
        catch (TargetInvocationException exception)
        {
            throw new ShouldAssertException(
                $"{instance.GetType().Name}.{method.Name}({string.Join(", ", arguments)}) threw: {exception.InnerException?.Message}");
        }

        return result switch
        {
            null => null,
            string text => [text],
            IEnumerable items => [.. items.Cast<object?>().Select(item => item?.ToString() ?? string.Empty)],
            _ => [result.ToString() ?? string.Empty],
        };
    }

    private static List<string> DigitGroups(string text) => [.. DigitGroup.Matches(text).Select(match => match.Value)];

    // The string properties (and string lists) whose {n} placeholders differ from English's.
    private static List<string> Mismatched(Type translation)
    {
        var english = translation.BaseType!;
        var englishInstance = Activator.CreateInstance(english)!;
        var translated = Activator.CreateInstance(translation, nonPublic: true)!;
        return
        [
            .. english.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.PropertyType == typeof(string) || property.PropertyType == typeof(IReadOnlyList<string>))
                .Where(property => !Placeholders(property.GetValue(englishInstance)).SetEquals(Placeholders(property.GetValue(translated))))
                .Select(property => english.Name + "." + property.Name),
        ];
    }

    private static HashSet<string> Placeholders(object? value) => value switch
    {
        string text => [.. Placeholder.Matches(text).Select(match => match.Value)],
        IEnumerable<string> items => [.. items.SelectMany(item => Placeholder.Matches(item).Select(match => match.Value))],
        _ => [],
    };

    // The members of another text class, or of the bundle, that a text class's code reads: an
    // instance member, a constructor, anything of QuantText.
    private static List<string> CrossReads(Type text) =>
    [
        .. MemberReads.Of(text)
            .Where(read => read.Member.DeclaringType is { } owner
                && (owner == typeof(QuantText)
                    || (owner != text && !owner.IsAssignableFrom(text) && Converted.Contains(owner) && IsInstance(read.Member))))
            .Select(read => $"{read.Reader.DeclaringType!.Name}.{read.Reader.Name} reads {read.Member.DeclaringType!.Name}.{read.Member.Name}")
            .Distinct(),
    ];

    private static bool IsInstance(MemberInfo member) => member switch
    {
        ConstructorInfo => true,
        MethodBase method => !method.IsStatic,
        FieldInfo field => !field.IsStatic,
        _ => true,
    };

    // The virtual members of the English class that the subclass does not override.
    private static List<string> Unoverridden(Type translation)
    {
        var english = translation.BaseType!;
        return
        [
            .. english.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(method => method.IsVirtual && !method.IsFinal)
                .Where(method => translation.GetMethod(
                        method.Name,
                        BindingFlags.Public | BindingFlags.Instance,
                        [.. method.GetParameters().Select(parameter => parameter.ParameterType)])!
                    .DeclaringType != translation)
                .Select(method => english.Name + "." + method.Name),
        ];
    }

    private static Dictionary<QuantLanguage, IReadOnlyList<Type>> Table(params (QuantLanguage Language, Type[] Types)[] rows) =>
        rows.ToDictionary(row => row.Language, row => (IReadOnlyList<Type>)row.Types);

    private class FakeShellText
    {
        public virtual string Name => "Shell";
    }

    private class FakePageText
    {
        public virtual string Heading => "Page";
    }

    private sealed class FakeShellTextEs : FakeShellText
    {
        public override string Name => "Concha";
    }

    private sealed class FakeShellTextUk : FakeShellText
    {
        public override string Name => "Obolonka";
    }

    private sealed class FakePageTextEs : FakePageText
    {
        public override string Heading => "Pagina";
    }

    private sealed class FakePageTextUk : FakePageText
    {
        public override string Heading => "Storinka";
    }

    // A partial translation: only the Labs label.
    private sealed class FakeSiteTextEs : SiteText
    {
        public override string Labs => "Laboratorios";
    }

    // A translation that drops a number and a template's placeholder.
    private sealed class FakeLabTextEs : LabText
    {
        public override string ForUndefined(Kmg.Lumini.Quant.LabEngine.UndefinedReason reason) => "Necesita observaciones.";

        public override string PreviewTagNarrow => "Vista previa: {0}";
    }

    private sealed class FakeFormulaTextEs : FormulaText
    {
        public override string For => "para";
    }

    // A text class that reads another's instance member.
    private sealed class FakeReadsLabText
    {
        private readonly LabText _lab = new();

        public string Lead => _lab.UnderP;
    }

    [PageText(typeof(FakeShellText), typeof(FakePageText))]
    private sealed class FakePage;

    // The text classes the LAB14 page renders, as every lab page declares them.
    [PageText(typeof(SiteText), typeof(CatalogueText), typeof(LabText), typeof(Lab14Text), typeof(FormulaText))]
    private sealed class Lab14Page;

    [PageText(typeof(SiteText), typeof(CatalogueText), typeof(LabText), typeof(FormulaText))]
    private sealed class Lab14PageWithoutLabText;

    // The text classes the LAB15 page renders, as every lab page declares them.
    [PageText(typeof(SiteText), typeof(CatalogueText), typeof(LabText), typeof(Lab15Text), typeof(FormulaText))]
    private sealed class Lab15Page;

    [PageText(typeof(SiteText), typeof(CatalogueText), typeof(LabText), typeof(FormulaText))]
    private sealed class Lab15PageWithoutLabText;

    private sealed class UndeclaredPage;
}
