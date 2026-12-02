using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB13's readouts, their marks and reasons from the shown snapshot (spec Q-064, rule 4 and the
// copy's *Readouts* and *Island text*; LAB13-2, LAB13-5; DEC-45, DEC-54).
public class Lab13ReadoutRollTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    // The sample values of the correlated pairs, outside the slice.
    private static readonly Lab13Readout[] Correlated =
    [
        Lab13Readout.Covariance, Lab13Readout.Correlation, Lab13Readout.VarianceX, Lab13Readout.VarianceY,
        Lab13Readout.SampleSigma11, Lab13Readout.SampleSigma12, Lab13Readout.SampleSigma22,
        Lab13Readout.SampleL11, Lab13Readout.SampleL21, Lab13Readout.SampleL22,
    ];

    private static readonly Lab13Readout[] Cholesky =
    [
        Lab13Readout.SampleL11, Lab13Readout.SampleL21, Lab13Readout.SampleL22,
    ];

    private static readonly Lab13Readout[] Theory =
    [
        Lab13Readout.TrueCovariance, Lab13Readout.TrueCorrelation, Lab13Readout.TrueVarianceX,
        Lab13Readout.TrueVarianceY, Lab13Readout.TrueSliceMean, Lab13Readout.TrueSliceStandardDeviation,
        Lab13Readout.TheorySigma11, Lab13Readout.TheorySigma12, Lab13Readout.TheorySigma22,
        Lab13Readout.TheoryL11, Lab13Readout.TheoryL21, Lab13Readout.TheoryL22,
    ];

    // The defaults: normal, rho 0.6, sigma_x = sigma_y = 1, n 500, x0 1, z off, ellipses on.
    private static Lab13Parameters Defaults() => Lab13Parameters.From(Lab13.Definition.Defaults());

    private static Lab13Snapshot SnapshotOf(Lab13Parameters parameters, int k) =>
        new Lab13Run(parameters, Seed.Default).Snapshot(k);

    // The first progress from 1 whose snapshot satisfies the condition: the engine is deterministic,
    // so the search always ends at the same k.
    private static Lab13Snapshot FirstAt(Lab13Parameters parameters, Func<Lab13Snapshot, bool> condition)
    {
        var run = new Lab13Run(parameters, Seed.Default);
        for (var k = 1; k <= parameters.Points; k++)
        {
            var snapshot = run.Snapshot(k);
            if (condition(snapshot))
            {
                return snapshot;
            }
        }

        throw new InvalidOperationException("No progress satisfies the condition.");
    }

    [Fact]
    public void Readouts_AreCovarianceCorrelationVariancesAndSliceAgainstTheory()
    {
        var parameters = Defaults();
        var snapshot = SnapshotOf(parameters, 500);

        var roll = new Lab13ReadoutRoll(snapshot, 500, En.Lab13);

        // The progress row first.
        roll.Target(Lab13Readout.Points).ShouldBe(500);
        roll.TotalPoints.ShouldBe(500);
        roll.PointsLine(0).ShouldBe(En.Lab13.PointsProgress(500, 500));

        // The sample values, the snapshot's own.
        roll.Target(Lab13Readout.Covariance).ShouldBe(snapshot.Covariance.Value);
        roll.Target(Lab13Readout.Correlation).ShouldBe(snapshot.Correlation.Value);
        roll.Target(Lab13Readout.VarianceX).ShouldBe(snapshot.VarianceX.Value);
        roll.Target(Lab13Readout.VarianceY).ShouldBe(snapshot.VarianceY.Value);
        roll.Target(Lab13Readout.SliceCount).ShouldBe(snapshot.SliceCount);
        roll.Target(Lab13Readout.SliceMean).ShouldBe(snapshot.SliceMean.Value);
        roll.Target(Lab13Readout.SliceStandardDeviation).ShouldBe(snapshot.SliceStandardDeviation.Value);

        // The theory: rho sigma_x sigma_y, rho, the variances, the normal slice at x0 = 1.
        roll.Target(Lab13Readout.TrueCovariance).ShouldBe(0.6);
        roll.Target(Lab13Readout.TrueCorrelation).ShouldBe(0.6);
        roll.Target(Lab13Readout.TrueVarianceX).ShouldBe(1);
        roll.Target(Lab13Readout.TrueVarianceY).ShouldBe(1);
        roll.Target(Lab13Readout.TrueSliceMean)!.Value.ShouldBe(0.6, 1e-12);
        roll.Target(Lab13Readout.TrueSliceStandardDeviation)!.Value.ShouldBe(0.8, 1e-12);
        foreach (var readout in Enum.GetValues<Lab13Readout>())
        {
            roll.Reason(readout).ShouldBeNull(readout.ToString());
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        // The rows in the copy's order; the slice count has no theory and says why.
        Lab13ReadoutRoll.Rows.ShouldBe(
        [
            new Lab13ReadoutRow(Lab13Readout.Covariance, Lab13Readout.TrueCovariance),
            new Lab13ReadoutRow(Lab13Readout.Correlation, Lab13Readout.TrueCorrelation),
            new Lab13ReadoutRow(Lab13Readout.VarianceX, Lab13Readout.TrueVarianceX),
            new Lab13ReadoutRow(Lab13Readout.VarianceY, Lab13Readout.TrueVarianceY),
            new Lab13ReadoutRow(Lab13Readout.SliceCount, null),
            new Lab13ReadoutRow(Lab13Readout.SliceMean, Lab13Readout.TrueSliceMean),
            new Lab13ReadoutRow(Lab13Readout.SliceStandardDeviation, Lab13Readout.TrueSliceStandardDeviation),
        ]);
        Lab13ReadoutRoll.Rows.Select(row => Lab13ReadoutRoll.Name(row.Sample, En.Lab13)).ShouldBe(
        [
            "Covariance", "Correlation r", "Variance of X", "Variance of Y", "Points in the slice",
            "Mean of Y in the slice", "SD of Y in the slice",
        ]);
        Lab13ReadoutRoll.NoTheoryReason(Lab13Readout.SliceCount, En.Lab13).ShouldBe("A count has no theory value.");
        Lab13ReadoutRoll.NoTheoryReason(Lab13Readout.Covariance, En.Lab13).ShouldBeNull();

        // Names and tooltips from the copy.
        Lab13ReadoutRoll.Name(Lab13Readout.Points, En.Lab13).ShouldBe("Points");
        Lab13ReadoutRoll.Name(Lab13Readout.TrueCorrelation, En.Lab13).ShouldBe("ρ");
        Lab13ReadoutRoll.Tooltip(Lab13Readout.Points, En.Lab13).ShouldBe(En.Lab13.PointsTooltip);
        Lab13ReadoutRoll.Tooltip(Lab13Readout.Covariance, En.Lab13).ShouldBe(En.Lab13.CovarianceTooltip);
        Lab13ReadoutRoll.Tooltip(Lab13Readout.TrueCovariance, En.Lab13).ShouldBe("The true covariance ρσₓσᵧ; 0 for the parabola family.");
        Lab13ReadoutRoll.Tooltip(Lab13Readout.TrueVarianceX, En.Lab13).ShouldBe("σₓ².");
        Lab13ReadoutRoll.Tooltip(Lab13Readout.SliceStandardDeviation, En.Lab13).ShouldBe(En.Lab13.SliceSdTooltip);
        Lab13ReadoutRoll.Tooltip(Lab13Readout.TrueSliceMean, En.Lab13).ShouldBe(En.Lab13.TrueSliceMeanTooltip);
        Should.Throw<ArgumentOutOfRangeException>(() => Lab13ReadoutRoll.Name(Lab13Readout.SampleL11, En.Lab13));
        Should.Throw<ArgumentOutOfRangeException>(() => Lab13ReadoutRoll.Tooltip(Lab13Readout.TheorySigma12, En.Lab13));

        // A provisional snapshot marks the sample values only (DEC-45).
        var run = Lab13Run.Unfilled(parameters, Seed.Default);
        run.Fill(200, int.MaxValue);
        var provisional = new Lab13ReadoutRoll(run.Provisional(500), 500, En.Lab13);
        foreach (var readout in Enum.GetValues<Lab13Readout>())
        {
            var empirical = readout != Lab13Readout.Points && !Theory.Contains(readout);
            provisional.IsProvisional(readout).ShouldBe(empirical, readout.ToString());
            Lab13ReadoutRoll.CanBeProvisional(readout).ShouldBe(empirical, readout.ToString());
        }

        provisional.Target(Lab13Readout.Points).ShouldBe(500);
    }

    [Fact]
    public void Readouts_MatricesAreSixEntriesEachSampleAndTheory()
    {
        var snapshot = SnapshotOf(Defaults() with { ScaleX = 1.5, ScaleY = 0.8 }, 300);
        var theory = snapshot.Theory;
        var roll = new Lab13ReadoutRoll(snapshot, 500, En.Lab13);

        foreach (var column in new[] { false, true })
        {
            var entries = new List<Lab13Readout>();
            foreach (var matrix in Enum.GetValues<Lab13Matrix>())
            {
                for (var i = 1; i <= 2; i++)
                {
                    for (var j = 1; j <= 2; j++)
                    {
                        if (Lab13ReadoutRoll.EntryOf(matrix, column, i, j) is { } entry)
                        {
                            entries.Add(entry);
                        }
                    }
                }
            }

            entries.Distinct().Count().ShouldBe(6);
        }

        // Sigma is symmetric: (1, 2) and (2, 1) are one readout.
        Lab13ReadoutRoll.EntryOf(Lab13Matrix.Covariance, false, 2, 1).ShouldBe(Lab13ReadoutRoll.EntryOf(Lab13Matrix.Covariance, false, 1, 2));
        Lab13ReadoutRoll.EntryOf(Lab13Matrix.Covariance, true, 2, 1).ShouldBe(Lab13ReadoutRoll.EntryOf(Lab13Matrix.Covariance, true, 1, 2));

        // The sample column: Sigma from the sample variances and covariance, L the snapshot's.
        roll.MatrixShown(Lab13Matrix.Covariance, false, 1, 1, 0).Value.ShouldBe(snapshot.VarianceX.Value);
        roll.MatrixShown(Lab13Matrix.Covariance, false, 1, 2, 0).Value.ShouldBe(snapshot.Covariance.Value);
        roll.MatrixShown(Lab13Matrix.Covariance, false, 2, 1, 0).Value.ShouldBe(snapshot.Covariance.Value);
        roll.MatrixShown(Lab13Matrix.Covariance, false, 2, 2, 0).Value.ShouldBe(snapshot.VarianceY.Value);
        roll.MatrixShown(Lab13Matrix.Cholesky, false, 1, 1, 0).Value.ShouldBe(snapshot.SampleL11.Value);
        roll.MatrixShown(Lab13Matrix.Cholesky, false, 2, 1, 0).Value.ShouldBe(snapshot.SampleL21.Value);
        roll.MatrixShown(Lab13Matrix.Cholesky, false, 2, 2, 0).Value.ShouldBe(snapshot.SampleL22.Value);

        // The theory column.
        roll.MatrixShown(Lab13Matrix.Covariance, true, 1, 1, 0).Value.ShouldBe(theory.Sigma11);
        roll.MatrixShown(Lab13Matrix.Covariance, true, 2, 1, 0).Value.ShouldBe(theory.Sigma12);
        roll.MatrixShown(Lab13Matrix.Covariance, true, 2, 2, 0).Value.ShouldBe(theory.Sigma22);
        roll.MatrixShown(Lab13Matrix.Cholesky, true, 1, 1, 0).Value.ShouldBe(theory.L11);
        roll.MatrixShown(Lab13Matrix.Cholesky, true, 2, 1, 0).Value.ShouldBe(theory.L21);
        roll.MatrixShown(Lab13Matrix.Cholesky, true, 2, 2, 0).Value.ShouldBe(theory.L22);
        theory.Sigma11.ShouldBe(1.5 * 1.5, 1e-12);
        theory.L22.ShouldBe(0.8 * 0.8, 1e-12);

        // Each matrix has its name, symbol and the copy's tooltips.
        Lab13ReadoutRoll.MatrixName(Lab13Matrix.Covariance, En.Lab13).ShouldBe("Covariance matrix Σ");
        Lab13ReadoutRoll.MatrixName(Lab13Matrix.Cholesky, En.Lab13).ShouldBe("Cholesky factor L");
        Lab13ReadoutRoll.MatrixTooltip(Lab13Matrix.Covariance, false, En.Lab13).ShouldBe(En.Lab13.SigmaTooltip);
        Lab13ReadoutRoll.MatrixTooltip(Lab13Matrix.Covariance, true, En.Lab13).ShouldBe(En.Lab13.TrueSigmaTooltip);
        Lab13ReadoutRoll.MatrixTooltip(Lab13Matrix.Cholesky, false, En.Lab13).ShouldBe(En.Lab13.CholeskyTooltip);
        Lab13ReadoutRoll.MatrixTooltip(Lab13Matrix.Cholesky, true, En.Lab13).ShouldBe(En.Lab13.TrueCholeskyTooltip);
        Should.Throw<ArgumentOutOfRangeException>(() => Lab13ReadoutRoll.EntryOf(Lab13Matrix.Covariance, false, 3, 1));
    }

    [Fact]
    public void Readouts_LUpperRightIsZero()
    {
        foreach (var k in new[] { 0, 2, 300 })
        {
            var roll = new Lab13ReadoutRoll(SnapshotOf(Defaults(), k), 500, En.Lab13);

            foreach (var theory in new[] { false, true })
            {
                Lab13ReadoutRoll.EntryOf(Lab13Matrix.Cholesky, theory, 1, 2).ShouldBeNull();
                roll.MatrixShown(Lab13Matrix.Cholesky, theory, 1, 2, 0).ShouldBe(new Lab13ReadoutValue(0, false, null));
            }
        }

        Lab13ReadoutRoll.LiteralZero.ShouldBe("0");
    }

    [Fact]
    public void Readouts_UndefinedReasons_AreTheCopyReasons()
    {
        var parameters = Defaults();

        // k = 0 and k = 1: every sample value outside the slice needs two points.
        foreach (var k in new[] { 0, 1 })
        {
            var roll = new Lab13ReadoutRoll(SnapshotOf(parameters, k), 500, En.Lab13);
            foreach (var readout in Correlated)
            {
                roll.Shown(readout, 0).ShouldBe(new Lab13ReadoutValue(null, false, "Needs at least 2 points."), readout.ToString());
            }

            foreach (var readout in Theory)
            {
                roll.Reason(readout).ShouldBeNull(readout.ToString());
            }

            roll.Target(Lab13Readout.Points).ShouldBe(k);
        }

        // An empty slice: its mean needs one point, its standard deviation two.
        var empty = new Lab13ReadoutRoll(FirstAt(parameters, s => s.Progress >= 2 && s.SliceCount == 0), 500, En.Lab13);
        empty.Target(Lab13Readout.SliceCount).ShouldBe(0);
        empty.Reason(Lab13Readout.SliceCount).ShouldBeNull();
        empty.Shown(Lab13Readout.SliceMean, 0).ShouldBe(new Lab13ReadoutValue(null, false, "Needs at least 1 point in the slice."));
        empty.Reason(Lab13Readout.SliceStandardDeviation).ShouldBe("Needs at least 2 points in the slice.");

        // One point in the slice: the mean has a value, the standard deviation needs two.
        var one = new Lab13ReadoutRoll(FirstAt(parameters, s => s.SliceCount == 1), 500, En.Lab13);
        one.Target(Lab13Readout.SliceMean).ShouldNotBeNull();
        one.Reason(Lab13Readout.SliceMean).ShouldBeNull();
        one.Shown(Lab13Readout.SliceStandardDeviation, 0).ShouldBe(
            new Lab13ReadoutValue(null, false, "Needs at least 2 points in the slice."));

        // k = 2: two points have a covariance and an r, but a singular sample Sigma has no L.
        var two = new Lab13ReadoutRoll(SnapshotOf(parameters, 2), 500, En.Lab13);
        two.Target(Lab13Readout.Covariance).ShouldNotBeNull();
        two.Target(Lab13Readout.Correlation).ShouldNotBeNull();
        foreach (var readout in Cholesky)
        {
            two.Shown(readout, 0).ShouldBe(
                new Lab13ReadoutValue(null, false, "The sample covariance is singular."), readout.ToString());
        }

        // Above the level (DEC-54): too few points still say so; the rest wait for the run.
        var above = Lab13ReadoutRoll.AboveLevel(parameters, 1, En.Lab, En.Lab13);
        above.Reason(Lab13Readout.Covariance).ShouldBe("Needs at least 2 points.");
        above.Reason(Lab13Readout.SliceMean).ShouldBe(En.Lab.AboveLevelReason);
        above.Target(Lab13Readout.TrueCorrelation).ShouldBe(0.6);
        var computing = Lab13ReadoutRoll.AboveLevel(parameters, 500, En.Lab, En.Lab13, computing: true);
        computing.Reason(Lab13Readout.Covariance).ShouldBe(En.Lab.Computing);
        computing.Target(Lab13Readout.Points).ShouldBe(500);
        computing.TotalPoints.ShouldBe(500);
    }

    [Fact]
    public void Readouts_IndependentOn_CovarianceRAndMatricesStayOnCorrelatedSample()
    {
        var correlated = Defaults();
        var independent = correlated with { ShowsIndependent = true };
        independent.IndependentView.ShouldBeTrue();
        var off = new Lab13ReadoutRoll(SnapshotOf(correlated, 300), 300, En.Lab13);
        var on = new Lab13ReadoutRoll(SnapshotOf(independent, 300), 300, En.Lab13);

        foreach (var readout in Correlated)
        {
            on.Target(readout).ShouldBe(off.Target(readout), readout.ToString());
        }

        on.Target(Lab13Readout.TrueCovariance).ShouldBe(0.6);
        on.Target(Lab13Readout.TrueCorrelation).ShouldBe(0.6);

        // The slice rows follow the shown pair: the independent one, with its own theory.
        var shown = SnapshotOf(independent, 300);
        on.Target(Lab13Readout.SliceCount).ShouldBe(shown.SliceCount);
        on.Target(Lab13Readout.SliceMean).ShouldBe(shown.SliceMean.Value);
        on.Target(Lab13Readout.TrueSliceMean).ShouldBe(0);
        on.Target(Lab13Readout.TrueSliceStandardDeviation).ShouldBe(1);
    }

    [Fact]
    public void Readouts_SliceTheoryOutsideNormal_IsDashWithNote()
    {
        foreach (var family in new[] { Lab13Family.StudentT, Lab13Family.Mixture, Lab13Family.Parabola })
        {
            var parameters = Defaults() with { Family = family };
            var roll = new Lab13ReadoutRoll(SnapshotOf(parameters, 300), 500, En.Lab13);
            var above = Lab13ReadoutRoll.AboveLevel(parameters, 300, En.Lab, En.Lab13);

            foreach (var readout in new[] { Lab13Readout.TrueSliceMean, Lab13Readout.TrueSliceStandardDeviation })
            {
                var expected = new Lab13ReadoutValue(null, false, "Theory not available for this family");
                roll.Shown(readout, 0).ShouldBe(expected, $"{family} {readout}");
                above.Shown(readout, 0).ShouldBe(expected, $"{family} {readout}");
            }

            // The other theory values and the slice's sample values still show.
            roll.Target(Lab13Readout.TrueCovariance).ShouldNotBeNull();
            roll.Reason(Lab13Readout.TrueCorrelation).ShouldBeNull();
            roll.Target(Lab13Readout.SliceMean).ShouldNotBeNull();
        }

        var normal = new Lab13ReadoutRoll(SnapshotOf(Defaults(), 300), 500, En.Lab13);
        normal.Reason(Lab13Readout.TrueSliceMean).ShouldBeNull();
        normal.Target(Lab13Readout.TrueSliceMean).ShouldNotBeNull();
    }

    [Fact]
    public void Readouts_ThreeSignificantDigits()
    {
        Lab13ReadoutRoll.SignificantDigits.ShouldBe(3);
        Lab13ReadoutRoll.Format(Lab13Readout.Covariance, 0.61234).ShouldBe("0.612");
        Lab13ReadoutRoll.Format(Lab13Readout.TrueCorrelation, 0.6).ShouldBe("0.600");
        Lab13ReadoutRoll.Format(Lab13Readout.VarianceX, 1.23456).ShouldBe("1.23");
        Lab13ReadoutRoll.Format(Lab13Readout.SampleL21, -0.45678).ShouldBe(NumberFormat.Real(-0.45678, 3));
        Lab13ReadoutRoll.Format(Lab13Readout.TheorySigma11, 4).ShouldBe("4.00");
        Lab13ReadoutRoll.Format(Lab13Readout.Points, 500).ShouldBe("500");
        Lab13ReadoutRoll.Format(Lab13Readout.SliceCount, 37).ShouldBe("37");
        Lab13ReadoutRoll.FormatSpoken(Lab13Readout.Covariance, 0.61234, En.Lab13)
            .ShouldBe(NumberFormat.RealSpoken(0.61234, En.Lab13.Powers, 3));
        Lab13ReadoutRoll.FormatSpoken(Lab13Readout.SliceCount, 37, En.Lab13).ShouldBe("37");
    }

    [Fact]
    public void Readouts_ScaleChange_KeepsRAndScalesCovariance()
    {
        var unit = Defaults();
        var scaled = unit with { ScaleX = 2, ScaleY = 1.5 };
        var before = new Lab13ReadoutRoll(SnapshotOf(unit, 300), 300, En.Lab13);
        var after = new Lab13ReadoutRoll(SnapshotOf(scaled, 300), 300, En.Lab13);

        // r is the same in any units (LAB13-2); the covariance scales by sigma_x sigma_y.
        after.Target(Lab13Readout.Correlation)!.Value.ShouldBe(before.Target(Lab13Readout.Correlation)!.Value, 1e-12);
        after.Target(Lab13Readout.Covariance)!.Value.ShouldBe(3 * before.Target(Lab13Readout.Covariance)!.Value, 1e-12);
        after.Target(Lab13Readout.VarianceX)!.Value.ShouldBe(4 * before.Target(Lab13Readout.VarianceX)!.Value, 1e-12);
        after.Target(Lab13Readout.VarianceY)!.Value.ShouldBe(2.25 * before.Target(Lab13Readout.VarianceY)!.Value, 1e-12);
        after.Target(Lab13Readout.TrueCorrelation).ShouldBe(before.Target(Lab13Readout.TrueCorrelation));
        after.Target(Lab13Readout.TrueCovariance)!.Value.ShouldBe(0.6 * 3, 1e-12);
    }

    [Fact]
    public void PhoneStrip_IsPointsCorrelationAndSliceCount()
    {
        Lab13ReadoutRoll.PhoneStrip(En.Lab13).ShouldBe(
        [
            new Lab13StripEntry("Points", Lab13Readout.Points, null),
            new Lab13StripEntry("r | ρ", Lab13Readout.Correlation, Lab13Readout.TrueCorrelation),
            new Lab13StripEntry("In the slice", Lab13Readout.SliceCount, null),
        ]);
    }

    [Fact]
    public void Readouts_MatrixEntries_HaveScreenReaderNames()
    {
        Lab13ReadoutRoll.MatrixEntryName(Lab13Matrix.Covariance, false, 1, 2, "0.600", En.Lab13)
            .ShouldBe("Sample Σ, row 1, column 2: 0.600");
        Lab13ReadoutRoll.MatrixEntryName(Lab13Matrix.Cholesky, true, 2, 1, "0.600", En.Lab13)
            .ShouldBe("Theory L, row 2, column 1: 0.600");
        Lab13ReadoutRoll.MatrixEntryName(Lab13Matrix.Cholesky, false, 1, 2, Lab13ReadoutRoll.LiteralZero, En.Lab13)
            .ShouldBe("Sample L, row 1, column 2: 0");
        Lab13ReadoutRoll.MatrixSymbol(Lab13Matrix.Covariance).ShouldBe(Lab13Text.CovarianceMatrixSymbol);
        Lab13ReadoutRoll.MatrixSymbol(Lab13Matrix.Cholesky).ShouldBe(Lab13Text.CholeskyFactorSymbol);
    }
}
