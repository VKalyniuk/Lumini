using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text;

// A built lab's title, question and prerequisites are read from CatalogueText by lab id (spec
// Q-059, R14), so a translation's members reach the Labs menu, the cards and About's roadmap.
public class CatalogueTextTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    // Spec Q-060, R2: a lab's title and header question exist once, in CatalogueText, which the lab
    // pages read; no lab text class keeps a copy.
    [Fact]
    public void LabTextClasses_NoLab_HasTitleOrHeaderQuestionMember()
    {
        Type[] labs =
        [
            typeof(Lab01Text), typeof(Lab02Text), typeof(Lab03Text), typeof(Lab04Text), typeof(Lab05Text), typeof(Lab06Text),
            typeof(Lab07Text), typeof(Lab08Text), typeof(Lab09Text), typeof(Lab10Text), typeof(Lab11Text), typeof(Lab12Text),
        ];
        const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic
            | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;

        foreach (var lab in labs)
        {
            lab.GetMember("Title", all).ShouldBeEmpty(lab.Name);
            lab.GetMember("HeaderQuestion", all).ShouldBeEmpty(lab.Name);
        }

        // The pages' titles and questions are the catalogue's.
        En.Catalogue.Lab01Title.ShouldBe("Distributions");
        En.Catalogue.Lab07Question.ShouldBe(
            "How does randomness compute a deterministic number, and how accurate is it after N draws?");
        En.Catalogue.Lab12Title.ShouldBe("Carr–Madan and FFT pricing");
    }

    [Fact]
    public void Title_EveryBuiltLab_ReadsFromCatalogueText()
    {
        var english = QuantText.For(QuantLanguage.En).Catalogue;

        // Each id reads its own lab's virtual members: LabNNTitle, LabNNQuestion, LabNNPrerequisites.
        foreach (var entry in LabCatalogue.Built)
        {
            var number = entry.Id["lab".Length..];
            english.Title(entry.Id).ShouldBe(Member(english, "Lab" + number + "Title"));
            english.Question(entry.Id).ShouldBe(Member(english, "Lab" + number + "Question"));
            english.Prerequisites(entry.Id).ShouldBe(Member(english, "Lab" + number + "Prerequisites"));
        }

        english.Title(Lab01.Id).ShouldBe(En.Catalogue.Lab01Title);
        english.Title(Lab12.Id).ShouldBe(En.Catalogue.Lab12Title);

        // A subclass's override is what the id reads.
        var marked = new MarkedCatalogueText();
        marked.Title(Lab05.Id).ShouldBe("marked title");
        marked.Question(Lab05.Id).ShouldBe("marked question");
        marked.Prerequisites(Lab05.Id).ShouldBe("marked prerequisites");
        marked.MetaLine(LabCatalogue.Get(Lab05.Id)).ShouldBe("Prerequisites: marked prerequisites · About 10 min");
        marked.Title(Lab04.Id).ShouldBe(english.Title(Lab04.Id));

        Should.Throw<ArgumentOutOfRangeException>(() => english.Title("lab99"));
    }

    // Spec Q-070 copy, *Card* (DEC-455): LAB15's question and prerequisites in every language, read
    // by its id.
    [Fact]
    public void Lab15_QuestionAndPrerequisites_InEnglishSpanishAndUkrainian()
    {
        var en = QuantText.For(QuantLanguage.En).Catalogue;
        en.Question(Lab15.Id).ShouldBe(
            "What happens to option prices when volatility is itself random, and which parameter shapes the "
            + "implied-volatility smile?");
        en.Prerequisites(Lab15.Id).ShouldBe(
            "option prices, implied volatility and Brownian motion; the Dupire and local volatility lab helps");

        var es = QuantText.For(QuantLanguage.Es).Catalogue;
        es.Question(Lab15.Id).ShouldBe(
            "¿Qué les pasa a los precios de las opciones cuando la propia volatilidad es aleatoria, y qué parámetro da "
            + "forma a la sonrisa de volatilidad implícita?");
        es.Prerequisites(Lab15.Id).ShouldBe(
            "precios de opciones, volatilidad implícita y movimiento browniano; ayuda el laboratorio Dupire y la "
            + "volatilidad local");

        var uk = QuantText.For(QuantLanguage.Uk).Catalogue;
        uk.Question(Lab15.Id).ShouldBe(
            "Що відбувається з цінами опціонів, коли сама волатильність випадкова, і який параметр формує усмішку "
            + "імпліцитної волатильності?");
        uk.Prerequisites(Lab15.Id).ShouldBe(
            "ціни опціонів, імпліцитна волатильність і броунівський рух; допоможе лабораторія «Дюпір і локальна "
            + "волатильність»");
    }

    private static string Member(CatalogueText text, string name)
    {
        var property = typeof(CatalogueText).GetProperty(name).ShouldNotBeNull(name);
        property.GetMethod!.IsVirtual.ShouldBeTrue(name);
        return property.GetValue(text).ShouldBeOfType<string>();
    }

    private sealed class MarkedCatalogueText : CatalogueText
    {
        public override string Lab05Title => "marked title";

        public override string Lab05Question => "marked question";

        public override string Lab05Prerequisites => "marked prerequisites";
    }
}
