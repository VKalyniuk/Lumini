using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// The measure badge's letter, name and text-alternative lead (spec Q-042, rules 6 and 8).
public class LabMeasureBadgeTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    [Fact]
    public void Text_PAndQ_LetterLabelAndLeadPerMeasure()
    {
        LabMeasureBadge.Letter(LabMeasure.P).ShouldBe("P");
        LabMeasureBadge.Label(LabMeasure.P, En.Lab).ShouldBe(En.Lab.MeasureP);
        LabMeasureBadge.Lead(LabMeasure.P, En.Lab).ShouldBe(En.Lab.UnderP);
        LabMeasureBadge.Letter(LabMeasure.Q).ShouldBe("Q");
        LabMeasureBadge.Label(LabMeasure.Q, En.Lab).ShouldBe(En.Lab.MeasureQ);
        LabMeasureBadge.Lead(LabMeasure.Q, En.Lab).ShouldBe(En.Lab.UnderQ);

        En.Lab.MeasureP.ShouldBe("Measure P (real world)");
        En.Lab.MeasureQ.ShouldBe("Measure Q (risk-neutral)");
        En.Lab.UnderP.ShouldBe("Under P (real world): ");
        En.Lab.UnderQ.ShouldBe("Under Q (risk-neutral): ");
    }
}
