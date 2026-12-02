using Kmg.Lumini.Quant.Web.Localisation;
using System.Reflection;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB11's readouts (spec Q-038, question 10; DEC-45, DEC-340): the invalid cells, the largest
// error, the at-the-money group at K = 101.5, the repricing difference, the checks rows and their
// caption, the reasons a value is undefined, the values held while their stage is incomplete
// (question 15) and the phone strip. Snapshots come from real runs at the defaults and from small
// changes to them; a state no slider reaches - no valid cell, an undefined implied value at the
// money - is assembled through the snapshot's internal constructor.
public class Lab11ReadoutRollTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const int Items = Lab11Grid.WorkItems;
    private const int QuoteStrikes = Lab11ChartModel.QuoteStrikeCount;
    private const int Cells = Lab11Grid.QuoteMaturityCount * QuoteStrikes;
    private const int AtTheMoney = Lab11ReadoutRoll.AtTheMoneyQuoteStrikeIndex;

    private static readonly Lab11Parameters Defaults = Lab11Parameters.From(Lab11.Definition.Defaults());

    private static Lab11Snapshot Complete(Lab11Parameters parameters) =>
        new Lab11Run(parameters, Seed.Default).Snapshot(Items);

    // A run of parameters filled to ready items, as a provisional frame shows it.
    private static Lab11Snapshot Partial(Lab11Parameters parameters, int ready)
    {
        var run = Lab11Run.Unfilled(parameters, Seed.Default);
        run.Fill(Items, ready);
        return run.Provisional(Items);
    }

    // Every stage complete, from arrays a test chooses: the snapshot's own constructor is internal
    // to the engine, so it is reached by reflection.
    private static Lab11Snapshot Assembled(
        Lab11CellStatus status, double[]? repriced, int substituted, bool impliedDefined)
    {
        var values = new double[Cells];
        Array.Fill(values, 1.0);
        var statuses = new Lab11CellStatus[Cells];
        Array.Fill(statuses, status);
        var defined = new bool[Cells];
        Array.Fill(defined, impliedDefined);
        var all = Lab11Stages.Forward | Lab11Stages.Quotes | Lab11Stages.Recovered | Lab11Stages.Repriced | Lab11Stages.Implied;
        var constructor = typeof(Lab11Snapshot).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic).Single();
        return (Lab11Snapshot)constructor.Invoke(
            [all, Lab11Theory.For(Defaults), values, values, statuses, values, repriced, substituted, values, defined]);
    }

    private static int CountStatus(Lab11Snapshot snapshot, Lab11CellStatus status)
    {
        var count = 0;
        for (var m = 0; m < Lab11Grid.QuoteMaturityCount; m++)
        {
            for (var q = 0; q < QuoteStrikes; q++)
            {
                count += snapshot.RecoveredStatus(m, q) == status ? 1 : 0;
            }
        }

        return count;
    }

    [Fact]
    public void Readouts_AreInvalidCountErrorSliceValuesAndRepricing()
    {
        var parameters = Defaults with { Noise = 0.01, SliceMaturity = 1.02 };
        var snapshot = new Lab11Run(parameters, new Seed(0xabcd)).Snapshot(Items);
        var m = Lab11Grid.QuoteMaturityIndexOf(1.02);

        var roll = new Lab11ReadoutRoll(snapshot, parameters, En.Lab11);

        roll.Target(Lab11Readout.InvalidCells).ShouldBe(snapshot.InvalidCount);
        roll.Target(Lab11Readout.EdgeCells).ShouldBe(CountStatus(snapshot, Lab11CellStatus.Edge));
        roll.Target(Lab11Readout.EdgeCells).ShouldBe((2 * QuoteStrikes) + (2 * (Lab11Grid.QuoteMaturityCount - 2)));
        roll.Target(Lab11Readout.LargestError).ShouldBe(snapshot.MaxInteriorError.Value);
        roll.Target(Lab11Readout.TrueLocal).ShouldBe(snapshot.TrueLocalVolatility(m, AtTheMoney));
        snapshot.TryImpliedVolatility(m, AtTheMoney, out var implied).ShouldBeTrue();
        roll.Target(Lab11Readout.Implied).ShouldBe(implied);
        snapshot.TryRecovered(m, AtTheMoney, out var recovered).ShouldBeTrue();
        roll.Target(Lab11Readout.Recovered).ShouldBe(recovered);
        roll.Target(Lab11Readout.RepricingDifference).ShouldBe(snapshot.MaxInteriorRepricingDifference.Value);
        roll.Target(Lab11Readout.SubstitutedCells).ShouldBe(snapshot.SubstitutedCount);
        roll.Target(Lab11Readout.BoundViolations).ShouldBe(snapshot.Checks.BoundViolations);
        roll.Target(Lab11Readout.MonotonicityViolations).ShouldBe(snapshot.Checks.MonotonicityViolations);
        roll.Target(Lab11Readout.ConvexityViolations).ShouldBe(snapshot.Checks.ConvexityViolations);
        roll.Target(Lab11Readout.CalendarViolations).ShouldBe(snapshot.Checks.CalendarViolations);
        roll.Target(Lab11Readout.Violations).ShouldBe(
            snapshot.Checks.BoundViolations + snapshot.Checks.MonotonicityViolations + snapshot.Checks.ConvexityViolations
            + snapshot.Checks.CalendarViolations);
        foreach (var readout in Enum.GetValues<Lab11Readout>())
        {
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
            roll.Reason(readout).ShouldBeNull(readout.ToString());
        }

        // The copy's names, values and lines.
        Lab11ReadoutRoll.Name(Lab11Readout.InvalidCells, En.Lab11).ShouldBe("Invalid cells");
        Lab11ReadoutRoll.Name(Lab11Readout.LargestError, En.Lab11).ShouldBe("Largest absolute error");
        Lab11ReadoutRoll.Name(Lab11Readout.TrueLocal, En.Lab11).ShouldBe("True local");
        Lab11ReadoutRoll.Name(Lab11Readout.Implied, En.Lab11).ShouldBe("Implied");
        Lab11ReadoutRoll.Name(Lab11Readout.Recovered, En.Lab11).ShouldBe("Recovered");
        Lab11ReadoutRoll.Name(Lab11Readout.RepricingDifference, En.Lab11).ShouldBe("Repricing difference");
        Lab11ReadoutRoll.Tooltip(Lab11Readout.LargestError, En.Lab11).ShouldBe(En.Lab11.LargestErrorTooltip);
        Lab11ReadoutRoll.BadgeOf(Lab11Readout.Implied).ShouldBe(LabMeasure.Q);
        Lab11ReadoutRoll.BadgeOf(Lab11Readout.RepricingDifference).ShouldBe(LabMeasure.Q);
        Lab11ReadoutRoll.BadgeOf(Lab11Readout.Recovered).ShouldBeNull();
        roll.InvalidCellsLine(0).ShouldBe(En.Lab11.InvalidCellsValue(snapshot.InvalidCount));
        roll.EdgeCellsLine(0).ShouldBe(En.Lab11.InvalidCellsOnEdge(CountStatus(snapshot, Lab11CellStatus.Edge)));
        roll.SubstitutedCellsLine(0).ShouldBe(En.Lab11.CellsSubstituted(snapshot.SubstitutedCount));
        Lab11ReadoutRoll.Unit(Lab11Readout.LargestError).ShouldBe("%");
        Lab11ReadoutRoll.Unit(Lab11Readout.RepricingDifference).ShouldBeNull();
        Lab11ReadoutRoll.Format(Lab11Readout.Recovered, 0.19873).ShouldBe("19.87");
        Lab11ReadoutRoll.Format(Lab11Readout.InvalidCells, 1234).ShouldBe(NumberFormat.Integer(1234));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("try-noise")]
    public void Readouts_EdgeCells_IsTheGridBorderCount(string? tryThis)
    {
        var values = Lab11.Definition.Defaults();
        if (tryThis is not null)
        {
            values = Lab11.Definition.TryThis.Single(t => t.Id == tryThis).ApplyTo(values);
        }

        var snapshot = Complete(Lab11Parameters.From(values));

        var edge = Lab11ReadoutRoll.TargetOf(Lab11Readout.EdgeCells, snapshot, 0.5);

        edge.ShouldBe(198);
        edge.ShouldBe(CountStatus(snapshot, Lab11CellStatus.Edge));
        Should.Throw<InvalidOperationException>(
            () => Lab11ReadoutRoll.TargetOf(Lab11Readout.EdgeCells, Partial(Lab11Parameters.From(values), 100), 0.5));
    }

    [Fact]
    public void Readouts_AtTheMoneyGroup_UsesStrike101Point5()
    {
        Lab11Grid.QuoteStrike(AtTheMoney).ShouldBe(101.5);
        Lab11Grid.QuoteStrike(AtTheMoney - 1).ShouldBeLessThan(100);
        (101.5 - 100).ShouldBeLessThan(100 - Lab11Grid.QuoteStrike(AtTheMoney - 1));

        foreach (var sliceMaturity in new[] { 0.02, 0.5, 1.38, 1.98 })
        {
            var parameters = Defaults with { TermSlope = 0.4, SliceMaturity = sliceMaturity };
            var snapshot = Complete(parameters);
            var m = Lab11Grid.QuoteMaturityIndexOf(sliceMaturity);

            var roll = new Lab11ReadoutRoll(snapshot, parameters, En.Lab11);

            roll.Target(Lab11Readout.TrueLocal).ShouldBe(
                Lab11Theory.For(parameters).LocalVolatility(Lab11Grid.QuoteMaturity(m), 101.5));
            snapshot.TryImpliedVolatility(m, AtTheMoney, out var implied).ShouldBeTrue();
            roll.Target(Lab11Readout.Implied).ShouldBe(implied);
            roll.SliceMaturity.ShouldBe(sliceMaturity);
            roll.GroupHeading.ShouldBe(En.Lab11.AtTheMoneyGroup(sliceMaturity));
            roll.GroupHeading.ShouldEndWith("K = 101.5");
        }

        // A new T* moves the group to its slice.
        var defaults = Complete(Defaults);
        var moved = new Lab11ReadoutRoll(defaults, Defaults, En.Lab11);
        var at = Defaults with { SliceMaturity = 1.38 };
        moved.Set(defaults, at, 0, ReadoutChange.Discrete, reducedMotion: true);
        moved.Target(Lab11Readout.TrueLocal).ShouldBe(defaults.TrueLocalVolatility(Lab11Grid.QuoteMaturityIndexOf(1.38), AtTheMoney));
        moved.GroupHeading.ShouldBe("At T* = 1.38, K = 101.5");
    }

    [Fact]
    public void Readouts_IncompleteStage_HoldsValueAsProvisional()
    {
        var before = Complete(Defaults);
        var roll = new Lab11ReadoutRoll(before, Defaults, En.Lab11);
        var dragged = Defaults with { Skew = 0 };

        // A model drag's preview frame: every stage but the implied volatilities.
        var preview = Partial(dragged, 300);
        preview.CompleteStages.HasFlag(Lab11Stages.Implied).ShouldBeFalse();
        roll.Set(preview, dragged, 16, ReadoutChange.Drag, reducedMotion: false);

        var m = Lab11Grid.QuoteMaturityIndexOf(Defaults.SliceMaturity);
        before.TryImpliedVolatility(m, AtTheMoney, out var heldImplied).ShouldBeTrue();
        roll.Target(Lab11Readout.Implied).ShouldBe(heldImplied);
        roll.IsProvisional(Lab11Readout.Implied).ShouldBeTrue();
        roll.Shown(Lab11Readout.Implied, 16).ShouldBe(new Lab11ReadoutValue(heldImplied, true, null));
        Lab11ReadoutRoll.IsProvisionalIn(Lab11Readout.Implied, preview).ShouldBeTrue();
        foreach (var readout in Enum.GetValues<Lab11Readout>().Where(r => r != Lab11Readout.Implied))
        {
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
            Lab11ReadoutRoll.IsProvisionalIn(readout, preview).ShouldBeFalse(readout.ToString());
        }

        roll.Target(Lab11Readout.InvalidCells).ShouldBe(preview.InvalidCount);
        roll.Target(Lab11Readout.TrueLocal).ShouldBe(preview.TrueLocalVolatility(m, AtTheMoney));
        roll.Target(Lab11Readout.TrueLocal).ShouldNotBe(before.TrueLocalVolatility(m, AtTheMoney));

        // Only the forward solve: everything but the true local volatility is held.
        var forward = Partial(dragged, Lab11Grid.MaturityStepCount);
        forward.CompleteStages.ShouldBe(Lab11Stages.Forward);
        roll.Set(forward, dragged, 32, ReadoutChange.Drag, reducedMotion: false);
        foreach (var readout in Enum.GetValues<Lab11Readout>())
        {
            roll.IsProvisional(readout).ShouldBe(readout != Lab11Readout.TrueLocal, readout.ToString());
        }

        roll.Target(Lab11Readout.InvalidCells).ShouldBe(preview.InvalidCount);
        roll.Target(Lab11Readout.BoundViolations).ShouldBe(before.Checks.BoundViolations);

        // The complete snapshot clears every mark in the same call as its values.
        var after = Complete(dragged);
        roll.Set(after, dragged, 48, ReadoutChange.Discrete, reducedMotion: true);
        after.TryImpliedVolatility(m, AtTheMoney, out var finalImplied).ShouldBeTrue();
        roll.Target(Lab11Readout.Implied).ShouldBe(finalImplied);
        Enum.GetValues<Lab11Readout>().ShouldAllBe(readout => !roll.IsProvisional(readout));
        Lab11ReadoutRoll.CanBeProvisional(Lab11Readout.Implied).ShouldBeTrue();
        Lab11ReadoutRoll.CanBeProvisional(Lab11Readout.TrueLocal).ShouldBeFalse();
    }

    [Fact]
    public void Readouts_NoValidCell_UndefinedWithReason()
    {
        var snapshot = Assembled(Lab11CellStatus.LowConvexity, repriced: null, substituted: 0, impliedDefined: true);
        snapshot.MaxInteriorError.IsDefined.ShouldBeFalse();
        snapshot.TryRepricedPrice(10, AtTheMoney, out _).ShouldBeFalse();

        var roll = new Lab11ReadoutRoll(snapshot, Defaults, En.Lab11);

        foreach (var readout in new[] { Lab11Readout.LargestError, Lab11Readout.RepricingDifference })
        {
            roll.Target(readout).ShouldBeNull(readout.ToString());
            roll.Reason(readout).ShouldBe("No valid cell.", readout.ToString());
            roll.Shown(readout, 0).ShouldBe(new Lab11ReadoutValue(null, false, "No valid cell."), readout.ToString());
        }

        // The recovered value at the money is invalid, with its reason; the counts still show.
        roll.Target(Lab11Readout.Recovered).ShouldBeNull();
        roll.Reason(Lab11Readout.Recovered).ShouldBe("Invalid: too little convexity");
        roll.Target(Lab11Readout.InvalidCells).ShouldBe(Cells);
        roll.Target(Lab11Readout.SubstitutedCells).ShouldBe(0);

        // A valid cell again: the reasons clear with the values.
        var valid = Complete(Defaults);
        roll.Set(valid, Defaults, 0, ReadoutChange.Discrete, reducedMotion: true);
        roll.Reason(Lab11Readout.LargestError).ShouldBeNull();
        roll.Reason(Lab11Readout.RepricingDifference).ShouldBeNull();
        roll.Target(Lab11Readout.LargestError).ShouldBe(valid.MaxInteriorError.Value);
    }

    [Fact]
    public void Readouts_UndefinedImplied_ShowsReason()
    {
        var snapshot = Assembled(Lab11CellStatus.Valid, repriced: new double[Cells], substituted: 0, impliedDefined: false);
        var m = Lab11Grid.QuoteMaturityIndexOf(Defaults.SliceMaturity);
        snapshot.TryImpliedVolatility(m, AtTheMoney, out _).ShouldBeFalse();

        var roll = new Lab11ReadoutRoll(snapshot, Defaults, En.Lab11);

        roll.Target(Lab11Readout.Implied).ShouldBeNull();
        roll.Reason(Lab11Readout.Implied).ShouldBe("No implied volatility at this price.");
        roll.IsProvisional(Lab11Readout.Implied).ShouldBeFalse();
        roll.Reason(Lab11Readout.Recovered).ShouldBeNull();
        roll.Target(Lab11Readout.Recovered).ShouldBe(1.0);
    }

    [Fact]
    public void Checks_PassOrViolationCountPerRule()
    {
        Lab11ReadoutRoll.CheckRows(En.Lab11).ShouldBe(
        [
            new Lab11CheckRow("Within bounds", "max(S₀ − K, 0) ≤ C ≤ S₀", Lab11Readout.BoundViolations),
            new Lab11CheckRow("Falls with strike", "−1 ≤ ∂C/∂K ≤ 0", Lab11Readout.MonotonicityViolations),
            new Lab11CheckRow("Convex in strike", "∂²C/∂K² ≥ 0", Lab11Readout.ConvexityViolations),
            new Lab11CheckRow("Rises with maturity", "∂C/∂T ≥ 0", Lab11Readout.CalendarViolations),
        ]);

        // With no noise every check passes; with noise each row reads its own count.
        var clean = Complete(Defaults);
        clean.Checks.AllPass.ShouldBeTrue();
        var roll = new Lab11ReadoutRoll(clean, Defaults, En.Lab11);
        foreach (var row in Lab11ReadoutRoll.CheckRows(En.Lab11))
        {
            roll.CheckLine(row.Readout, 0).ShouldBe("pass", row.Label);
        }

        roll.CheckLine(Lab11Readout.Violations, 0).ShouldBe("pass");

        var noisy = Defaults with { Noise = 0.05 };
        var snapshot = Complete(noisy);
        roll.Set(snapshot, noisy, 0, ReadoutChange.Discrete, reducedMotion: true);
        var checks = snapshot.Checks;
        checks.AllPass.ShouldBeFalse();
        roll.CheckLine(Lab11Readout.BoundViolations, 0).ShouldBe(En.Lab11.Violations(checks.BoundViolations));
        roll.CheckLine(Lab11Readout.MonotonicityViolations, 0).ShouldBe(En.Lab11.Violations(checks.MonotonicityViolations));
        roll.CheckLine(Lab11Readout.ConvexityViolations, 0).ShouldBe(En.Lab11.Violations(checks.ConvexityViolations));
        roll.CheckLine(Lab11Readout.CalendarViolations, 0).ShouldBe(En.Lab11.Violations(checks.CalendarViolations));
        roll.CheckLine(Lab11Readout.Violations, 0).ShouldBe(En.Lab11.Violations(
            checks.BoundViolations + checks.MonotonicityViolations + checks.ConvexityViolations + checks.CalendarViolations));
        roll.CheckLine(Lab11Readout.ConvexityViolations, 0).ShouldNotBe("pass");
    }

    [Fact]
    public void Checks_SmoothingCaption_OnlyWhenHAboveZero()
    {
        var snapshot = Complete(Defaults);
        var roll = new Lab11ReadoutRoll(snapshot, Defaults, En.Lab11);

        roll.SmoothingCaption.ShouldBeNull();

        foreach (var smoothing in new[] { 0.5, 4.0, 10.0 })
        {
            roll.Set(snapshot, Defaults with { Smoothing = smoothing }, 0, ReadoutChange.Discrete, reducedMotion: true);
            roll.Smoothing.ShouldBe(smoothing);
            roll.SmoothingCaption.ShouldBe(En.Lab11.SmoothingCaption);
        }

        roll.Set(snapshot, Defaults, 0, ReadoutChange.Discrete, reducedMotion: true);
        roll.SmoothingCaption.ShouldBeNull();
    }

    [Fact]
    public void PhoneStrip_IsInvalidErrorChecks()
    {
        Lab11ReadoutRoll.PhoneStrip(En.Lab11).ShouldBe(
        [
            new Lab11StripEntry("Invalid", Lab11Readout.InvalidCells),
            new Lab11StripEntry("Largest error", Lab11Readout.LargestError),
            new Lab11StripEntry("Checks", Lab11Readout.Violations),
        ]);
    }
}
