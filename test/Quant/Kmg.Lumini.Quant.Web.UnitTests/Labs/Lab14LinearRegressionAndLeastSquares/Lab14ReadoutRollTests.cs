using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB14's readouts, their marks, rows and notes from the shown snapshot (spec Q-066, *The panel and
// readouts*, the copy's *Readouts*; LAB14-3, LAB14-5; DEC-45, DEC-54).
public class Lab14ReadoutRollTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private static readonly Lab14Parameters Defaults = Lab14Parameters.From(Lab14.Definition.Defaults());

    private static readonly Lab14Readout[] Theory =
    [
        Lab14Readout.TrueIntercept, Lab14Readout.TrueSlope, Lab14Readout.TheoryRSquared,
        Lab14Readout.TrueCorrelation, Lab14Readout.TheoryResidualStandardError,
    ];

    private static readonly Lab14Readout[] NeedThree =
    [
        Lab14Readout.InterceptStandardError, Lab14Readout.InterceptLower, Lab14Readout.InterceptUpper,
        Lab14Readout.SlopeStandardError, Lab14Readout.SlopeLower, Lab14Readout.SlopeUpper,
        Lab14Readout.SlopeT, Lab14Readout.SlopePValue, Lab14Readout.ResidualStandardError,
    ];

    private static readonly Lab14Readout[] FitValues =
    [
        Lab14Readout.LeastSquaresSse, Lab14Readout.InterceptEstimate, Lab14Readout.SlopeEstimate,
        Lab14Readout.RSquared, Lab14Readout.Correlation, Lab14Readout.ReverseSlope, Lab14Readout.SlopeProduct,
    ];

    private static readonly Lab14Readout[] Extra = [Lab14Readout.SlopeWithoutExtra, Lab14Readout.ExtraLeverage];

    private static Lab14Snapshot SnapshotOf(Lab14Parameters parameters, int k) =>
        new Lab14Run(parameters, Seed.Default).Snapshot(k);

    private static Lab14Readout[] Samples(IReadOnlyList<Lab14ReadoutRow> rows) => rows.Select(row => row.Sample).ToArray();

    [Fact]
    public void Readouts_AreLeastSquaresValuesAgainstTheory()
    {
        var snapshot = SnapshotOf(Defaults, 50);
        var fit = snapshot.Fit;

        var roll = new Lab14ReadoutRoll(snapshot, En.Lab14);

        // The points and the theory.
        roll.Target(Lab14Readout.Points).ShouldBe(50);
        roll.PointsLine(0).ShouldBe(En.Lab14.PointsProgress(50, 50));
        roll.TotalPoints.ShouldBe(50);
        roll.Target(Lab14Readout.TrueIntercept).ShouldBe(1);
        roll.Target(Lab14Readout.TrueSlope).ShouldBe(0.8);
        roll.Target(Lab14Readout.TheoryRSquared).ShouldBe(snapshot.Theory.RSquared.Value);
        roll.Target(Lab14Readout.TheoryRSquared)!.Value.ShouldBe(3 * 0.64 / ((3 * 0.64) + 1), 1e-12);
        roll.Target(Lab14Readout.TrueCorrelation).ShouldBe(snapshot.Theory.Correlation.Value);
        roll.Target(Lab14Readout.TheoryResidualStandardError).ShouldBe(1);

        // The sample values, the snapshot's own.
        roll.Target(Lab14Readout.TrialSse).ShouldBe(snapshot.TrialSse.Value);
        roll.Target(Lab14Readout.LeastSquaresSse).ShouldBe(fit.Sse.Value);
        roll.Target(Lab14Readout.InterceptEstimate).ShouldBe(fit.Intercept.Value);
        roll.Target(Lab14Readout.InterceptStandardError).ShouldBe(fit.InterceptStandardError.Value);
        roll.Target(Lab14Readout.InterceptLower).ShouldBe(fit.InterceptLower.Value);
        roll.Target(Lab14Readout.InterceptUpper).ShouldBe(fit.InterceptUpper.Value);
        roll.Target(Lab14Readout.SlopeEstimate).ShouldBe(fit.Slope.Value);
        roll.Target(Lab14Readout.SlopeStandardError).ShouldBe(fit.SlopeStandardError.Value);
        roll.Target(Lab14Readout.SlopeLower).ShouldBe(fit.SlopeLower.Value);
        roll.Target(Lab14Readout.SlopeUpper).ShouldBe(fit.SlopeUpper.Value);
        roll.Target(Lab14Readout.SlopeT).ShouldBe(fit.SlopeT.Value);
        roll.Target(Lab14Readout.SlopePValue).ShouldBe(fit.SlopePValue.Value);
        roll.Target(Lab14Readout.RSquared).ShouldBe(fit.RSquared.Value);
        roll.Target(Lab14Readout.Correlation).ShouldBe(fit.Correlation.Value);
        roll.Target(Lab14Readout.ResidualStandardError).ShouldBe(fit.ResidualStandardError.Value);
        foreach (var readout in Enum.GetValues<Lab14Readout>())
        {
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
            roll.Reason(readout).ShouldBeNull(readout.ToString());
        }

        // The extra rows have no value with the extra point off.
        foreach (var readout in Extra)
        {
            roll.Target(readout).ShouldBeNull(readout.ToString());
        }

        // An interval reads "lower to upper", 3 significant digits each.
        roll.IntervalLine(Lab14Readout.SlopeLower, 0).ShouldBe(En.Lab14.Interval(
            NumberFormat.Real(fit.SlopeLower.Value, 3), NumberFormat.Real(fit.SlopeUpper.Value, 3)));
        Should.Throw<ArgumentOutOfRangeException>(() => roll.IntervalLine(Lab14Readout.SlopeEstimate, 0));

        // Names and tooltips, as the copy.
        Lab14ReadoutRoll.Name(Lab14Readout.TrialSse, En.Lab14).ShouldBe("SSE, your line");
        Lab14ReadoutRoll.Name(Lab14Readout.InterceptEstimate, En.Lab14).ShouldBe("b̂₀");
        Lab14ReadoutRoll.Name(Lab14Readout.TrueIntercept, En.Lab14).ShouldBe("b₀");
        Lab14ReadoutRoll.Name(Lab14Readout.SlopeLower, En.Lab14).ShouldBe("95 % interval for b₁");
        Lab14ReadoutRoll.Name(Lab14Readout.TrueCorrelation, En.Lab14).ShouldBe("ρ");
        Lab14ReadoutRoll.Name(Lab14Readout.TheoryResidualStandardError, En.Lab14).ShouldBe("Residual SE");
        Lab14ReadoutRoll.Tooltip(Lab14Readout.TrueSlope, En.Lab14).ShouldBe("The true slope.");
        Lab14ReadoutRoll.Tooltip(Lab14Readout.TheoryRSquared, En.Lab14).ShouldBe(En.Lab14.TheoryRSquaredTooltip);
        Should.Throw<ArgumentOutOfRangeException>(() => Lab14ReadoutRoll.Name(Lab14Readout.SlopeUpper, En.Lab14));
        Should.Throw<ArgumentOutOfRangeException>(() => Lab14ReadoutRoll.Tooltip(Lab14Readout.InterceptUpper, En.Lab14));
        Lab14ReadoutRoll.Format(Lab14Readout.SlopeEstimate, 0.81234).ShouldBe(NumberFormat.Real(0.81234, 3));
        Lab14ReadoutRoll.Format(Lab14Readout.Points, 50).ShouldBe("50");

        // A provisional snapshot marks the sample values only (DEC-45).
        var run = Lab14Run.Unfilled(Defaults, Seed.Default);
        run.Fill(20, int.MaxValue);
        var provisional = new Lab14ReadoutRoll(run.Provisional(50), En.Lab14);
        provisional.Target(Lab14Readout.Points).ShouldBe(50);
        provisional.IsProvisional(Lab14Readout.SlopeEstimate).ShouldBeTrue();
        provisional.IsProvisional(Lab14Readout.TrialSse).ShouldBeTrue();
        Lab14ReadoutRoll.CanBeProvisional(Lab14Readout.SlopeEstimate).ShouldBeTrue();
        foreach (var readout in Theory.Append(Lab14Readout.Points))
        {
            provisional.IsProvisional(readout).ShouldBeFalse(readout.ToString());
            Lab14ReadoutRoll.CanBeProvisional(readout).ShouldBeFalse(readout.ToString());
        }
    }

    [Fact]
    public void Readouts_UndefinedReasons_NeedOneTwoOrThreePoints()
    {
        // k = 0: your line's SSE needs one point, every other sample value two.
        var none = new Lab14ReadoutRoll(SnapshotOf(Defaults, 0), En.Lab14);
        none.Shown(Lab14Readout.TrialSse, 0).ShouldBe(new Lab14ReadoutValue(null, false, "Needs at least 1 point."));
        foreach (var readout in FitValues.Concat(NeedThree))
        {
            none.Shown(readout, 0).ShouldBe(new Lab14ReadoutValue(null, false, "Needs at least 2 points."), readout.ToString());
        }

        foreach (var readout in Theory)
        {
            none.Reason(readout).ShouldBeNull(readout.ToString());
        }

        // k = 2: the fit is defined, its standard errors, intervals, t, p and s_e need three points.
        var two = new Lab14ReadoutRoll(SnapshotOf(Defaults, 2), En.Lab14);
        foreach (var readout in FitValues)
        {
            two.Reason(readout).ShouldBeNull(readout.ToString());
        }

        foreach (var readout in NeedThree)
        {
            two.Shown(readout, 0).ShouldBe(new Lab14ReadoutValue(null, false, "Needs at least 3 points."), readout.ToString());
        }

        two.IntervalLine(Lab14Readout.InterceptLower, 0).ShouldBeNull();
    }

    [Fact]
    public void Readouts_AboveLevelPrerender_DashWithReasonTheoryShown()
    {
        var parameters = Defaults with { Points = 1_000 };

        var roll = Lab14ReadoutRoll.AboveLevel(parameters, 1_000, En.Lab, En.Lab14);

        roll.Target(Lab14Readout.Points).ShouldBe(1_000);
        roll.TotalPoints.ShouldBe(1_000);
        roll.Target(Lab14Readout.TrueSlope).ShouldBe(0.8);
        roll.Target(Lab14Readout.TheoryRSquared).ShouldBe(Lab14Theory.For(parameters).RSquared.Value);
        foreach (var readout in Theory)
        {
            roll.Reason(readout).ShouldBeNull(readout.ToString());
        }

        foreach (var readout in FitValues.Concat(NeedThree).Append(Lab14Readout.TrialSse))
        {
            roll.Shown(readout, 0).ShouldBe(new Lab14ReadoutValue(null, false, En.Lab.AboveLevelReason), readout.ToString());
        }

        // Live before the first complete frame, "Computing…".
        var computing = Lab14ReadoutRoll.AboveLevel(parameters, 1_000, En.Lab, En.Lab14, computing: true);
        computing.Reason(Lab14Readout.SlopeEstimate).ShouldBe(En.Lab.Computing);

        // A reason that holds whatever the draws comes first; the extra point counts.
        var start = Lab14ReadoutRoll.AboveLevel(parameters, 0, En.Lab, En.Lab14);
        start.Reason(Lab14Readout.TrialSse).ShouldBe(En.Lab14.NeedsOnePoint);
        start.Reason(Lab14Readout.SlopeEstimate).ShouldBe(En.Lab14.NeedsTwoPoints);
        var two = Lab14ReadoutRoll.AboveLevel(parameters, 2, En.Lab, En.Lab14);
        two.Reason(Lab14Readout.SlopeEstimate).ShouldBe(En.Lab.AboveLevelReason);
        two.Reason(Lab14Readout.SlopeStandardError).ShouldBe(En.Lab14.NeedsThreePoints);
        var extra = Lab14ReadoutRoll.AboveLevel(parameters with { HasExtra = true }, 1, En.Lab, En.Lab14);
        extra.Reason(Lab14Readout.SlopeEstimate).ShouldBe(En.Lab.AboveLevelReason);
        extra.Reason(Lab14Readout.SlopeT).ShouldBe(En.Lab14.NeedsThreePoints);
        extra.Reason(Lab14Readout.SlopeWithoutExtra).ShouldBe(En.Lab14.NeedsTwoPoints);
        extra.Reason(Lab14Readout.ExtraLeverage).ShouldBe(En.Lab.AboveLevelReason);
        var exact = Lab14ReadoutRoll.AboveLevel(parameters with { Noise = 0 }, 1_000, En.Lab, En.Lab14);
        exact.Reason(Lab14Readout.SlopeT).ShouldBe(En.Lab14.ResidualsNoSpread);
        exact.Reason(Lab14Readout.RSquared).ShouldBe(En.Lab.AboveLevelReason);

        // SetAboveLevel moves an existing roll there and clears its marks.
        var reopened = new Lab14ReadoutRoll(SnapshotOf(Defaults, 50), En.Lab14);
        reopened.SetAboveLevel(parameters, 1_000, computing: false, En.Lab, 0, ReadoutChange.Discrete, reducedMotion: true);
        reopened.Target(Lab14Readout.SlopeEstimate).ShouldBeNull();
        reopened.Reason(Lab14Readout.SlopeEstimate).ShouldBe(En.Lab.AboveLevelReason);
        reopened.TotalPoints.ShouldBe(1_000);
        Should.Throw<ArgumentOutOfRangeException>(() => Lab14ReadoutRoll.AboveLevel(parameters, 1_001, En.Lab, En.Lab14));
    }

    [Fact]
    public void PhoneStrip_IsPointsSlopeAndTrialSse()
    {
        Lab14ReadoutRoll.PhoneStrip(En.Lab14).ShouldBe(
        [
            new Lab14StripEntry("Points", Lab14Readout.Points, null),
            new Lab14StripEntry("b̂₁ | b₁", Lab14Readout.SlopeEstimate, Lab14Readout.TrueSlope),
            new Lab14StripEntry("Your SSE", Lab14Readout.TrialSse, null),
        ]);
    }

    [Fact]
    public void Readouts_ReverseRows_OnlyWithReverse_ExtraRowsOnlyWithExtra()
    {
        Lab14Readout[] core =
        [
            Lab14Readout.TrialSse, Lab14Readout.LeastSquaresSse, Lab14Readout.InterceptEstimate,
            Lab14Readout.InterceptStandardError, Lab14Readout.InterceptLower, Lab14Readout.SlopeEstimate,
            Lab14Readout.SlopeStandardError, Lab14Readout.SlopeLower, Lab14Readout.SlopeT, Lab14Readout.SlopePValue,
            Lab14Readout.RSquared, Lab14Readout.Correlation, Lab14Readout.ResidualStandardError,
        ];
        Lab14Readout[] reverse = [Lab14Readout.ReverseSlope, Lab14Readout.SlopeProduct];

        Samples(Lab14ReadoutRoll.Rows(Defaults)).ShouldBe(core);
        Samples(Lab14ReadoutRoll.Rows(Defaults with { ShowReverse = true })).ShouldBe([.. core, .. reverse]);
        Samples(Lab14ReadoutRoll.Rows(Defaults with { HasExtra = true })).ShouldBe([.. core, .. Extra]);
        Samples(Lab14ReadoutRoll.Rows(Defaults with { ShowReverse = true, HasExtra = true }))
            .ShouldBe([.. core, .. reverse, .. Extra]);

        // Each estimate sits beside its theory; every other row has none.
        var rows = Lab14ReadoutRoll.Rows(Defaults with { ShowReverse = true, HasExtra = true });
        rows.Where(row => row.Theory is not null).ShouldBe(
        [
            new Lab14ReadoutRow(Lab14Readout.InterceptEstimate, Lab14Readout.TrueIntercept),
            new Lab14ReadoutRow(Lab14Readout.SlopeEstimate, Lab14Readout.TrueSlope),
            new Lab14ReadoutRow(Lab14Readout.RSquared, Lab14Readout.TheoryRSquared),
            new Lab14ReadoutRow(Lab14Readout.Correlation, Lab14Readout.TrueCorrelation),
            new Lab14ReadoutRow(Lab14Readout.ResidualStandardError, Lab14Readout.TheoryResidualStandardError),
            new Lab14ReadoutRow(Lab14Readout.SlopeProduct, Lab14Readout.TheoryRSquared),
        ]);

        // With the extra point on, its rows read the snapshot's values.
        var snapshot = SnapshotOf(Defaults with { HasExtra = true }, 50);
        var roll = new Lab14ReadoutRoll(snapshot, En.Lab14);
        roll.Target(Lab14Readout.SlopeWithoutExtra).ShouldBe(snapshot.FitWithoutExtra!.Slope.Value);
        roll.Target(Lab14Readout.ExtraLeverage).ShouldBe(snapshot.ExtraLeverage!.Value);
        roll.Target(Lab14Readout.SlopeEstimate).ShouldBe(snapshot.Fit.Slope.Value);
        roll.Target(Lab14Readout.SlopeEstimate).ShouldNotBe(roll.Target(Lab14Readout.SlopeWithoutExtra));
    }

    [Fact]
    public void Readouts_ConstantNoiseNote_ExactlyWhenHIsPositive()
    {
        var constant = new Lab14ReadoutRoll(SnapshotOf(Defaults, 50), En.Lab14);
        constant.ConstantNoiseNote.ShouldBeNull();

        var growing = new Lab14ReadoutRoll(SnapshotOf(Defaults with { Heteroskedasticity = 0.5 }, 50), En.Lab14);
        growing.ConstantNoiseNote.ShouldBe(
            "The noise grows with the distance of x from 0, but these standard errors assume it is constant: here they are unreliable, and "
            + "the slope's is too small.");

        // Set moves the note with the values, and the DEC-54 state follows h.
        constant.Set(SnapshotOf(Defaults with { Heteroskedasticity = 2 }, 50), 0, ReadoutChange.Discrete, reducedMotion: true);
        constant.ConstantNoiseNote.ShouldBe(En.Lab14.ConstantNoiseNote);
        constant.Set(SnapshotOf(Defaults, 50), 0, ReadoutChange.Discrete, reducedMotion: true);
        constant.ConstantNoiseNote.ShouldBeNull();
        Lab14ReadoutRoll.AboveLevel(Defaults with { Heteroskedasticity = 0.1 }, 0, En.Lab, En.Lab14)
            .ConstantNoiseNote.ShouldBe(En.Lab14.ConstantNoiseNote);
        Lab14ReadoutRoll.AboveLevel(Defaults, 0, En.Lab, En.Lab14).ConstantNoiseNote.ShouldBeNull();
        growing.SetAboveLevel(Defaults, 0, computing: false, En.Lab, 0, ReadoutChange.Discrete, reducedMotion: true);
        growing.ConstantNoiseNote.ShouldBeNull();
    }

    [Fact]
    public void Readouts_SlopeProduct_ShowsRSquared()
    {
        var snapshot = SnapshotOf(Defaults with { ShowReverse = true }, 50);

        var roll = new Lab14ReadoutRoll(snapshot, En.Lab14);

        // LAB14-3: b̂₁ times dx/dy is r², which is R²; its theory column is the theory R².
        roll.Target(Lab14Readout.SlopeProduct)!.Value.ShouldBe(roll.Target(Lab14Readout.RSquared)!.Value, 1e-12);
        var r = roll.Target(Lab14Readout.Correlation)!.Value;
        roll.Target(Lab14Readout.SlopeProduct)!.Value.ShouldBe(r * r, 1e-12);
        Lab14ReadoutRoll.Rows(Defaults with { ShowReverse = true })
            .Single(row => row.Sample == Lab14Readout.SlopeProduct).Theory.ShouldBe(Lab14Readout.TheoryRSquared);
        roll.Target(Lab14Readout.TheoryRSquared).ShouldBe(snapshot.Theory.RSquared.Value);
        Lab14ReadoutRoll.Tooltip(Lab14Readout.SlopeProduct, En.Lab14).ShouldBe("b̂₁ times the slope of x on y; it always equals r².");
    }

    [Fact]
    public void Readouts_ReverseSlope_IsDxDy()
    {
        var run = new Lab14Run(Defaults with { ShowReverse = true }, Seed.Default);
        var snapshot = run.Snapshot(50);
        double xMean = 0, yMean = 0;
        for (var i = 0; i < 50; i++)
        {
            xMean += run.X(i) / 50;
            yMean += run.Y(i) / 50;
        }

        double sxy = 0, syy = 0;
        for (var i = 0; i < 50; i++)
        {
            sxy += (run.X(i) - xMean) * (run.Y(i) - yMean);
            syy += (run.Y(i) - yMean) * (run.Y(i) - yMean);
        }

        var roll = new Lab14ReadoutRoll(snapshot, En.Lab14);

        // dx/dy = Sxy/Syy = r s_x/s_y, the slope of the line that predicts x from y.
        roll.Target(Lab14Readout.ReverseSlope)!.Value.ShouldBe(sxy / syy, 1e-9);
        var r = roll.Target(Lab14Readout.Correlation)!.Value;
        var sxx = snapshot.Fit.Sxx;
        roll.Target(Lab14Readout.ReverseSlope)!.Value.ShouldBe(r * Math.Sqrt(sxx) / Math.Sqrt(syy), 1e-9);
        Lab14ReadoutRoll.Name(Lab14Readout.ReverseSlope, En.Lab14).ShouldBe("Slope of x on y");
        roll.Reason(Lab14Readout.ReverseSlope).ShouldBeNull();
    }

    [Fact]
    public void ForUndefined_EachNoSpreadCase_ReadsItsSentence()
    {
        // No spread in x: the extra point on the one drawn point's x. It comes first, so R², r and
        // the reverse rows read x's sentence too; your line's SSE is never NoSpread.
        var x0 = new Lab14Run(Defaults, Seed.Default).X(0);
        var flatX = SnapshotOf(Defaults with { HasExtra = true, ExtraX = x0, ShowReverse = true }, 1);
        flatX.Fit.Sxx.ShouldBe(0);
        var xRoll = new Lab14ReadoutRoll(flatX, En.Lab14);
        foreach (var readout in FitValues.Append(Lab14Readout.ExtraLeverage))
        {
            xRoll.Shown(readout, 0).ShouldBe(new Lab14ReadoutValue(null, false, "No spread in x."), readout.ToString());
        }

        xRoll.Reason(Lab14Readout.SlopeStandardError).ShouldBe(En.Lab14.NeedsThreePoints);
        xRoll.Reason(Lab14Readout.SlopeWithoutExtra).ShouldBe(En.Lab14.NeedsTwoPoints);
        xRoll.Reason(Lab14Readout.TrialSse).ShouldBeNull();

        // No spread in y: s = 0 and b₁ = 0 put every y on one level; R², r and the reverse rows
        // read y's sentence, t and p the residuals', and the theory's R² and ρ y's.
        var flatY = new Lab14ReadoutRoll(SnapshotOf(Defaults with { Noise = 0, Slope = 0, ShowReverse = true }, 50), En.Lab14);
        foreach (var readout in new[] { Lab14Readout.RSquared, Lab14Readout.Correlation, Lab14Readout.ReverseSlope, Lab14Readout.SlopeProduct })
        {
            flatY.Shown(readout, 0).ShouldBe(new Lab14ReadoutValue(null, false, "No spread in y."), readout.ToString());
        }

        flatY.Reason(Lab14Readout.SlopeT).ShouldBe("The residuals have no spread.");
        flatY.Reason(Lab14Readout.SlopePValue).ShouldBe("The residuals have no spread.");
        flatY.Shown(Lab14Readout.TheoryRSquared, 0).ShouldBe(new Lab14ReadoutValue(null, false, "No spread in y."));
        flatY.Shown(Lab14Readout.TrueCorrelation, 0).ShouldBe(new Lab14ReadoutValue(null, false, "No spread in y."));
        flatY.Reason(Lab14Readout.SlopeEstimate).ShouldBeNull();
        flatY.Reason(Lab14Readout.TrialSse).ShouldBeNull();

        // Above the level the same y case holds whatever the draws.
        var above = Lab14ReadoutRoll.AboveLevel(Defaults with { Noise = 0, Slope = 0 }, 50, En.Lab, En.Lab14);
        above.Reason(Lab14Readout.RSquared).ShouldBe(En.Lab14.YNoSpread);
        above.Reason(Lab14Readout.TheoryRSquared).ShouldBe(En.Lab14.YNoSpread);
        above.Reason(Lab14Readout.SlopeT).ShouldBe(En.Lab14.ResidualsNoSpread);
    }

    [Fact]
    public void Readouts_ZeroNoise_TAndPNameResidualsNoSpread()
    {
        var roll = new Lab14ReadoutRoll(SnapshotOf(Defaults with { Noise = 0 }, 50), En.Lab14);

        // The residuals have no spread: t and p are undefined; the standard errors are 0 and the
        // intervals have zero width; R² and r are defined.
        roll.Shown(Lab14Readout.SlopeT, 0).ShouldBe(new Lab14ReadoutValue(null, false, "The residuals have no spread."));
        roll.Shown(Lab14Readout.SlopePValue, 0).ShouldBe(new Lab14ReadoutValue(null, false, "The residuals have no spread."));
        roll.Target(Lab14Readout.SlopeStandardError).ShouldBe(0);
        roll.Target(Lab14Readout.SlopeLower).ShouldBe(roll.Target(Lab14Readout.SlopeUpper));
        roll.Reason(Lab14Readout.RSquared).ShouldBeNull();
        roll.Reason(Lab14Readout.Correlation).ShouldBeNull();
        roll.Reason(Lab14Readout.SlopeEstimate).ShouldBeNull();
    }
}
