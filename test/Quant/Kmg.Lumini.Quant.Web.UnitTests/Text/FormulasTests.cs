using System.Xml.Linq;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;
using Microsoft.AspNetCore.Components;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text;

// Every formula is one complete <math> element in MathML Core (spec Q-006): well-formed, only the
// elements MathML Core renders, and a display mode on the root. Every structural assertion holds in
// every language's bundle; a prose word is the bundle's FormulaText word, a notation word the same
// literal everywhere (spec Q-060, R5, R12; DEC-444).
public class FormulasTests
{
    private static readonly XNamespace MathML = "http://www.w3.org/1998/Math/MathML";

    private static readonly HashSet<string> MathMLCoreElements = new(StringComparer.Ordinal)
    {
        "math", "mrow", "mi", "mn", "mo", "msup", "msub", "msubsup", "mfrac", "msqrt", "mroot", "mtext",
        "mspace", "munder", "mover", "munderover", "mtable", "mtr", "mtd",
    };

    // The notation words (DEC-444): a symbol, function name or subscript, never translated.
    private static readonly string[] NotationWords = ["SE", "BS", "loc", "imp", "old", "new", "payoff", "vega"];

    // Every formula of every language's bundle, each distinct formula once.
    public static TheoryData<string> Each()
    {
        var data = new TheoryData<string>();
        foreach (var formula in QuantLanguage.Supported
                     .SelectMany(language => QuantText.For(language).Formulas.All)
                     .Select(formula => formula.Value)
                     .Distinct(StringComparer.Ordinal))
        {
            data.Add(formula);
        }

        return data;
    }

    [Fact]
    public void All_CoversEveryDistributionsFormulas()
    {
        foreach (var language in QuantLanguage.Supported)
        {
            var bundle = QuantText.For(language).Formulas;
            var all = bundle.All.Select(f => f.Value).ToHashSet(StringComparer.Ordinal);
            foreach (var distribution in Enum.GetValues<Lab01Distribution>())
            {
                var formulas = bundle.For(distribution);
                all.ShouldContain(formulas.Density.Value);
                formulas.Moments.ShouldNotBeEmpty();
                formulas.Moments.ShouldAllBe(m => all.Contains(m.Value));
            }

            foreach (var distribution in Enum.GetValues<Lab02Distribution>())
            {
                var formulas = bundle.Lab02Theory(distribution);
                formulas.ShouldNotBeEmpty();
                formulas.ShouldAllBe(f => all.Contains(f.Value));
            }

            foreach (var distribution in Enum.GetValues<Lab03Distribution>())
            {
                var formulas = bundle.Lab03Theory(distribution);
                formulas.ShouldNotBeEmpty();
                formulas.ShouldAllBe(f => all.Contains(f.Value));
            }

            bundle.Lab04Theory.ShouldNotBeEmpty();
            bundle.Lab04Theory.ShouldAllBe(f => all.Contains(f.Value));
            bundle.Lab05Theory.Count.ShouldBe(8);
            bundle.Lab05Theory.ShouldAllBe(f => all.Contains(f.Value));

            // Every public MarkupString property is in All.
            var properties = typeof(Formulas).GetProperties()
                .Where(p => p.PropertyType == typeof(MarkupString))
                .Select(p => ((MarkupString)p.GetValue(bundle)!).Value);
            properties.ShouldAllBe(p => all.Contains(p));
        }
    }

    // Spec Q-060, R5 and R12: every formula of every language is well-formed XML, its words escaped.
    [Fact]
    public void AllFormulas_EveryLanguage_ParseAsXml()
    {
        foreach (var language in QuantLanguage.Supported)
        {
            var formulas = QuantText.For(language).Formulas;
            formulas.All.ShouldNotBeEmpty();
            foreach (var formula in formulas.All)
            {
                Should.NotThrow(() => XElement.Parse(formula.Value), $"{language}: {formula.Value}");
            }
        }
    }

    // DEC-444: a notation word is the same literal in every language, where the formula uses it.
    [Fact]
    public void NotationWords_EveryLanguage_StayLiteral()
    {
        var english = NotationIn(QuantText.For(QuantLanguage.En).Formulas);
        english.ShouldNotBeEmpty();
        foreach (var language in QuantLanguage.Supported)
        {
            var formulas = QuantText.For(language).Formulas;
            Words(formulas.Lab10StandardError).ShouldContain("SE");
            Words(formulas.Lab11Implied).ShouldContain("BS");
            Words(formulas.Lab11Implied).ShouldContain("imp");
            Words(formulas.Lab11Dupire).ShouldContain("loc");
            Words(formulas.Lab10HedgeSelfFinancing).ShouldContain("old");
            Words(formulas.Lab10HedgeSelfFinancing).ShouldContain("new");
            Words(formulas.Lab10Estimate).ShouldContain("payoff");
            Words(formulas.Lab10HedgeReference).ShouldContain("vega");

            // The notation words of the whole set are the English set's, word for word.
            NotationIn(formulas).ShouldBe(english, language.Code);
        }

        // No notation word is a prose word of FormulaText: it is never translated.
        var prose = typeof(FormulaText).GetProperties().Select(p => (string)p.GetValue(new FormulaText())!).ToList();
        prose.ShouldAllBe(word => !NotationWords.Contains(word));
    }

    // Spec Q-060, R5: a word is XML-escaped where it is inserted, so a translation with "&" or "<"
    // still parses and reads as written.
    [Fact]
    public void Formula_WordWithAmpersand_IsEscaped()
    {
        var formulas = new Formulas(new SpecialCharacterWords());

        formulas.UniformDensity.Value.ShouldContain("<mtext>a &amp; b</mtext>");
        formulas.Lab07HitOrMiss.Value.ShouldContain("<mtext>(x &lt; y)</mtext>");
        foreach (var formula in formulas.All)
        {
            Should.NotThrow(() => XElement.Parse(formula.Value), formula.Value);
        }

        Words(formulas.UniformDensity).ShouldContain("a & b");
        Words(formulas.Lab07HitOrMiss).ShouldContain("(x < y)");
    }

    [Theory]
    [MemberData(nameof(Each))]
    public void Formulas_Each_IsWellFormedXml(string formula) =>
        Should.NotThrow(() => XElement.Parse(formula));

    [Theory]
    [MemberData(nameof(Each))]
    public void Formulas_Each_UsesOnlyMathMLCoreElements(string formula)
    {
        var root = XElement.Parse(formula);

        foreach (var element in root.DescendantsAndSelf())
        {
            element.Name.Namespace.ShouldBe(MathML);
            MathMLCoreElements.ShouldContain(element.Name.LocalName);
        }
    }

    [Theory]
    [MemberData(nameof(Each))]
    public void Formulas_Each_HasMathRootWithDisplay(string formula)
    {
        var root = XElement.Parse(formula);

        root.Name.ShouldBe(MathML + "math");
        new[] { "block", "inline" }.ShouldContain((string?)root.Attribute("display"));
    }

    // Spec Q-025 F07 (DEC-188): the exponent leaves the script for the baseline, written with exp
    // and the fraction stacked inside the parentheses; no e^ remains.
    [Fact]
    public void NormalDensity_SecondLevelExponent_WrittenWithExp()
    {
        foreach (var language in QuantLanguage.Supported)
        {
            var row = XElement.Parse(QuantText.For(language).Formulas.NormalDensity.Value).Element(MathML + "mrow")!;
            var children = row.Elements().ToList();
            var exp = children.FindIndex(e => e.Name == MathML + "mi" && e.Value == "exp");

            exp.ShouldBeGreaterThan(0);
            children[exp - 1].Value.ShouldBe("·");
            children[exp + 1].Value.ShouldBe("(");
            children[exp + 2].Value.ShouldBe("−");
            children[exp + 3].Name.ShouldBe(MathML + "mfrac");
            children[exp + 4].Value.ShouldBe(")");
            row.Descendants(MathML + "mi").ShouldNotContain(e => e.Value == "e");
        }
    }

    // Spec Q-052, S1 (DEC-424): every mtable is in display style, so MathML Core's UA stylesheet
    // does not make it compact and app.css's floor does not shrink its fractions.
    [Theory]
    [MemberData(nameof(Each))]
    public void AllFormulas_EveryTable_IsDisplayStyle(string formula)
    {
        foreach (var table in XElement.Parse(formula).Descendants(MathML + "mtable"))
        {
            ((string?)table.Attribute("displaystyle")).ShouldBe("true");
        }
    }

    // Spec Q-025 F07: a script argument (every child of a script element but its base) holds no
    // further script and no fraction, so no formula text reaches the second script level, which
    // would compute below the 0.75rem floor. An accent mover does not raise the level.
    [Theory]
    [MemberData(nameof(Each))]
    public void AllFormulas_NoScriptInsideAScriptArgument(string formula)
    {
        var root = XElement.Parse(formula);

        foreach (var script in root.Descendants().Where(IsScript))
        {
            foreach (var argument in script.Elements().Skip(1))
            {
                argument.DescendantsAndSelf()
                    .ShouldNotContain(e => IsScript(e) || e.Name == MathML + "mfrac", formula);
            }
        }
    }

    // Spec Q-025 F07 (spec Q-064, review V6): app.css floors the scripts of msub, msup, msubsup,
    // munderover and a non-accent mover, not the under-script of munder, so no formula writes a
    // non-accent munder (LAB13's sums over i are msub).
    [Theory]
    [MemberData(nameof(Each))]
    public void AllFormulas_NonAccentMunder_IsAbsent(string formula) =>
        XElement.Parse(formula).Descendants(MathML + "munder")
            .ShouldNotContain(e => (string?)e.Attribute("accentunder") != "true", formula);

    // Spec Q-027, rule 13: every [ and ] is a non-stretchy operator, so E[X], Var[X] and the other
    // bracket fragments stay at text height next to a fraction.
    [Fact]
    public void BracketFragments_Each_AreNotStretchy()
    {
        foreach (var language in QuantLanguage.Supported)
        {
            var brackets = QuantText.For(language).Formulas.All
                .SelectMany(f => XElement.Parse(f.Value).Descendants(MathML + "mo"))
                .Where(mo => mo.Value is "[" or "]")
                .ToList();

            brackets.ShouldNotBeEmpty();
            brackets.ShouldAllBe(mo => (string?)mo.Attribute("stretchy") == "false");
        }
    }

    // Spec Q-027, rule 12: P(at least one of m tests rejects | ...) on line 1, "= 1 - (1 - rate)^m"
    // on the indented line 2.
    [Fact]
    public void FamilyRate_IsTwoLineTable_SecondLineStartsWithRelation()
    {
        foreach (var language in QuantLanguage.Supported)
        {
            var formulas = QuantText.For(language).Formulas;
            var words = QuantText.For(language).Formula;
            foreach (var formula in new[] { formulas.Lab05FamilyRateNull, formulas.Lab05FamilyRateAtMu })
            {
                var (first, second) = TwoLines(formula.Value);

                first[0].Value.ShouldBe("P");
                first[2].Value.ShouldBe(words.AtLeastOneOf);
                first[6].Value.ShouldBe(words.TestsRejects);
                first.ShouldNotContain(e => e.Name == MathML + "mo" && e.Value == "=");
                second[1].Name.ShouldBe(MathML + "mo");
                second[1].Value.ShouldBe("=");
            }
        }
    }

    // Spec Q-027, rule 12: power(μ) on line 1, "= Φ(...) + Φ(...)" on the indented line 2.
    [Fact]
    public void Lab05Power_IsTwoLineTable_SecondLineStartsWithRelation()
    {
        foreach (var language in QuantLanguage.Supported)
        {
            var (first, second) = TwoLines(QuantText.For(language).Formulas.Lab05Power.Value);

            first[0].Value.ShouldBe(QuantText.For(language).Formula.Power);
            first.ShouldNotContain(e => e.Name == MathML + "mo" && e.Value == "=");
            second[1].Name.ShouldBe(MathML + "mo");
            second[1].Value.ShouldBe("=");
            second[2].Value.ShouldBe("Φ");
        }
    }

    [Fact]
    public void NaiveZQuantile_IsTwoLineTable_SecondLineStartsWithCoverage()
    {
        foreach (var language in QuantLanguage.Supported)
        {
            var words = QuantText.For(language).Formula;
            var (first, second) = TwoLines(QuantText.For(language).Formulas.NaiveZQuantile.Value);

            first[0].Value.ShouldBe(words.NaiveZ);
            first[^1].Value.ShouldBe(",");
            second[1].Name.ShouldBe(MathML + "mtext");
            second[1].Value.ShouldBe(words.Coverage);
        }
    }

    [Fact]
    public void StudentTQuantile_IsTwoLineTable_SecondLineStartsWithCoverage()
    {
        foreach (var language in QuantLanguage.Supported)
        {
            var words = QuantText.For(language).Formula;
            var (first, second) = TwoLines(QuantText.For(language).Formulas.StudentTQuantile.Value);

            first[0].Value.ShouldBe(words.StudentT);
            first[^1].Value.ShouldBe(",");
            second[1].Name.ShouldBe(MathML + "mtext");
            second[1].Value.ShouldBe(words.Coverage);
        }
    }

    // Spec Q-051, F1 and F3: dS_t = mu S_t dt + sigma S_t dW_t, one block.
    [Fact]
    public void Lab10Model_IsOneBlock_WithMuAndSubscriptT()
    {
        foreach (var language in QuantLanguage.Supported)
        {
            var root = XElement.Parse(QuantText.For(language).Formulas.Lab10Model.Value);
            ((string?)root.Attribute("display")).ShouldBe("block");
            root.Descendants(MathML + "mi").ShouldContain(e => e.Value == "μ");
            root.Descendants(MathML + "mi").ShouldContain(e => e.Value == "σ");
            var subscripts = root.Descendants(MathML + "msub").ToList();
            subscripts.Count.ShouldBe(4);
            subscripts.ShouldAllBe(e => e.Elements().Last().Value == "t");
            subscripts.Select(e => e.Elements().First().Value).Order().ShouldBe(["S", "S", "S", "W"]);
        }
    }

    // Spec Q-051, F2: the equation on line 1, V(T, S) = payoff(S) on line 2, both lines centred
    // (no indent), so they share the axis of the model formula above them.
    [Fact]
    public void Lab10Pde_IsCentredTwoLineTable_SecondLineIsTerminalCondition()
    {
        foreach (var language in QuantLanguage.Supported)
        {
            var root = XElement.Parse(QuantText.For(language).Formulas.Lab10Pde.Value);
            ((string?)root.Attribute("display")).ShouldBe("block");
            var table = root.Elements().ShouldHaveSingleItem().Elements().ShouldHaveSingleItem();
            table.Name.ShouldBe(MathML + "mtable");
            ((string?)table.Attribute("class")).ShouldBe("quant-formula-centred");
            ((string?)table.Attribute("displaystyle")).ShouldBe("true");
            var lines = table.Elements()
                .Select(row => row.Elements().ShouldHaveSingleItem().Elements().ToList())
                .ToList();
            lines.Count.ShouldBe(2);
            var (first, second) = (lines[0], lines[1]);

            first[^1].Value.ShouldBe(",");
            first.ShouldContain(e => e.Name == MathML + "mo" && e.Value == "=");
            first.Count(e => e.Name == MathML + "mfrac").ShouldBe(3);
            second.ShouldNotContain(e => e.Name == MathML + "mspace");
            second[0].Value.ShouldBe("V");
            second.ShouldContain(e => e.Name == MathML + "mtext" && e.Value == "payoff");
            second.ShouldNotContain(e => e.Name == MathML + "mfrac");
        }
    }

    // Spec Q-051, F3; spec Q-052, T1: the drift is not in the equation or in any Theory formula.
    [Fact]
    public void Lab10Pde_HasNoMu()
    {
        foreach (var language in QuantLanguage.Supported)
        {
            var formulas = QuantText.For(language).Formulas;
            formulas.Lab10Pde.Value.ShouldNotContain("<mi>μ</mi>");
            formulas.Lab10Model.Value.ShouldContain("<mi>μ</mi>");
            foreach (var formula in formulas.Lab10Theory)
            {
                formula.Value.ShouldNotContain("<mi>μ</mi>");
            }
        }
    }

    // A cases table (spec Q-045, A7) is left-aligned by app.css through its class, not columnalign,
    // and is in display style (spec Q-052, S1).
    [Fact]
    public void UniformDensity_CasesTable_HasCasesClass()
    {
        foreach (var language in QuantLanguage.Supported)
        {
            CasesTable(QuantText.For(language).Formulas.UniformDensity.Value);
        }
    }

    // Spec Q-060, R5: the Spanish bundle's formulas carry the Spanish FormulaText's words.
    [Fact]
    public void UniformDensity_Spanish_UsesFormulaTextWords()
    {
        var spanish = QuantText.For(QuantLanguage.Es);
        var english = QuantText.For(QuantLanguage.En);
        spanish.Formula.For.ShouldNotBe(english.Formula.For);
        spanish.Formula.Otherwise.ShouldNotBe(english.Formula.Otherwise);

        Words(spanish.Formulas.UniformDensity).ShouldBe([spanish.Formula.For, spanish.Formula.Otherwise]);
        Words(spanish.Formulas.UniformDensity).ShouldNotContain(english.Formula.For);
    }

    [Fact]
    public void Lab06Step_CasesTable_HasCasesClass()
    {
        foreach (var language in QuantLanguage.Supported)
        {
            CasesTable(QuantText.For(language).Formulas.Lab06Step.Value);
        }
    }

    private static void CasesTable(string formula)
    {
        var table = XElement.Parse(formula).Descendants(MathML + "mtable").ShouldHaveSingleItem();
        ((string?)table.Attribute("class")).ShouldBe("quant-formula-cases");
        ((string?)table.Attribute("displaystyle")).ShouldBe("true");
        table.Attribute("columnalign").ShouldBeNull();
    }

    // One block <math> whose top-level <mrow> holds only a one-column, two-row
    // <mtable class="quant-formula-lines"> in display style (spec Q-052, S1), row 2 starting with a
    // 1em indent; returns each row's children.
    private static (List<XElement> First, List<XElement> Second) TwoLines(string formula)
    {
        var root = XElement.Parse(formula);
        ((string?)root.Attribute("display")).ShouldBe("block");
        var mrow = root.Elements().ShouldHaveSingleItem();
        mrow.Name.ShouldBe(MathML + "mrow");
        var table = mrow.Elements().ShouldHaveSingleItem();
        table.Name.ShouldBe(MathML + "mtable");
        ((string?)table.Attribute("class")).ShouldBe("quant-formula-lines");
        ((string?)table.Attribute("displaystyle")).ShouldBe("true");

        var rows = table.Elements().ToList();
        rows.Count.ShouldBe(2);
        var cells = rows.Select(row =>
        {
            row.Name.ShouldBe(MathML + "mtr");
            var cell = row.Elements().ShouldHaveSingleItem();
            cell.Name.ShouldBe(MathML + "mtd");
            return cell.Elements().ToList();
        }).ToList();

        var indent = cells[1][0];
        indent.Name.ShouldBe(MathML + "mspace");
        ((string?)indent.Attribute("width")).ShouldBe("1em");
        return (cells[0], cells[1]);
    }

    // The text of every mtext in a formula, in document order.
    private static List<string> Words(MarkupString formula) =>
        [.. XElement.Parse(formula.Value).Descendants(MathML + "mtext").Select(e => e.Value)];

    // The notation words over every formula, in order.
    private static List<string> NotationIn(Formulas formulas) =>
        [.. formulas.All.SelectMany(Words).Where(word => NotationWords.Contains(word))];

    private static bool IsScript(XElement element) => element.Name.LocalName switch
    {
        "msub" or "msup" or "msubsup" or "munderover" => true,
        "mover" => (string?)element.Attribute("accent") != "true",
        "munder" => (string?)element.Attribute("accentunder") != "true",
        _ => false,
    };

    // Words with XML's special characters: an ampersand, and an annotation with a less-than sign.
    private sealed class SpecialCharacterWords : FormulaText
    {
        public override string For => "a & b";

        public override string HitOrMiss => "x < y";
    }
}
