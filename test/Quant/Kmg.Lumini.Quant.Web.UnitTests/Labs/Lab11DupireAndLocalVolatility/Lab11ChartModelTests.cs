using Kmg.Lumini.Quant.Web.Localisation;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB11's chart model (spec Q-038, *The heatmap*, *The slice chart*, *Stage module: layout v13*;
// DEC-352, DEC-353, question 15): the scales of the surfaces and the slice chart's y range, in the
// engine's fractions; the quote-grid cells per surface with their statuses and hatch, the held
// surfaces and the tag, the slice, the flags and the packing into layout v13's kind 13. Snapshots
// come from real runs; a state no slider reaches - an undefined implied cell - is assembled
// through the snapshot's internal constructor.
public class Lab11ChartModelTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const int Items = Lab11Grid.WorkItems;
    private const int Q = Lab11ChartModel.QuoteStrikeCount;
    private const int M = Lab11ChartModel.QuoteMaturityCount;
    private const int CellCount = M * Q;

    // The geometry's blocks (StageLayout's kind-13 table).
    private const int CellsOffset = StageLayout.LocalVolatilityGeometryHeaderLength;
    private const int StatusOffset = CellsOffset + CellCount;
    private const int SliceOffset = StatusOffset + CellCount;
    private const int SliceCurveOffset = SliceOffset + (3 * Q);
    private const int ScaleTickOffset = SliceCurveOffset + 241;

    private static readonly Lazy<Lab11Snapshot> DefaultRun = new(() => Complete(Defaults));
    private static readonly Lazy<Lab11Snapshot> NoisyRun = new(() => Complete(Noisy));

    private static Lab11Parameters Defaults => Lab11Parameters.From(Lab11.Definition.Defaults());

    // Noise and smoothing: quotes differ from the prices and some implied and recovered cells fail.
    private static Lab11Parameters Noisy => Defaults with { Noise = 0.02, Smoothing = 2 };

    private static Lab11Theory TheoryOf(Lab11Parameters parameters) => Lab11Theory.For(parameters);

    private static Lab11Parameters Flat => Defaults with { Skew = 0, Curvature = 0, TermSlope = 0 };

    [Fact]
    public void Scale_VolatilitySurfacesShareOneScale()
    {
        var scales = Lab11ChartModel.ScalesFor(TheoryOf(Defaults), Estimate.Of(0.013), 0.5);

        var local = Lab11ChartModel.ScaleOf(Lab11Surface.Local, scales);
        Lab11ChartModel.ScaleOf(Lab11Surface.Implied, scales).ShouldBe(local);
        Lab11ChartModel.ScaleOf(Lab11Surface.Recovered, scales).ShouldBe(local);
        local.ShouldBe(Lab11ChartModel.VolatilityScale(TheoryOf(Defaults)));
        local.ShouldBe((scales.VolatilityMin, scales.VolatilityMax));

        // The volatility scale reads the true local volatility only: noise, smoothing, the slice and
        // the surface shown never move it.
        var noisy = Defaults with { Noise = 0.05, Smoothing = 10, SliceMaturity = 1.98, Surface = Lab11Surface.Error };
        Lab11ChartModel.VolatilityScale(TheoryOf(noisy)).ShouldBe(local);

        // Prices and Error have their own.
        Lab11ChartModel.ScaleOf(Lab11Surface.Price, scales).ShouldBe((0, 75));
        Lab11ChartModel.ScaleOf(Lab11Surface.Error, scales).ShouldBe((0, 0.02));
    }

    [Fact]
    public void Scale_VolatilityIsFiveMultipleFloorAndTop()
    {
        // A flat 20 % gives [15 %, 25 %].
        Lab11ChartModel.VolatilityScale(TheoryOf(Flat)).ShouldBe((0.15, 0.25));

        // At the defaults and at the ranges' corners: the floor is the largest multiple of 5 % at or
        // below 0.9 times the smallest true local volatility on the quote grid, the top the smallest
        // at or above 1.1 times the largest.
        Lab11Parameters[] settings =
        [
            Defaults,
            Defaults with { BaseVolatility = 0.05, Skew = 0.5, Curvature = 0, TermSlope = -0.3 },
            Defaults with { BaseVolatility = 0.6, Skew = -0.5, Curvature = 0.5, TermSlope = 0.5 },
            Defaults with { BaseVolatility = 0.37, Skew = 0.15, Curvature = 0.35, TermSlope = 0.2 },
        ];
        foreach (var parameters in settings)
        {
            var theory = TheoryOf(parameters);
            var values = Enumerable.Range(0, Lab11Grid.QuoteMaturityCount)
                .SelectMany(m => Enumerable.Range(0, Lab11ChartModel.QuoteStrikeCount)
                    .Select(q => theory.LocalVolatility(Lab11Grid.QuoteMaturity(m), Lab11Grid.QuoteStrike(q))))
                .ToList();
            var (floor, top) = Lab11ChartModel.VolatilityScale(theory);

            IsFiveMultiple(floor).ShouldBeTrue($"{parameters}: floor {floor}");
            IsFiveMultiple(top).ShouldBeTrue($"{parameters}: top {top}");
            floor.ShouldBeGreaterThanOrEqualTo(0);
            floor.ShouldBeLessThanOrEqualTo((0.9 * values.Min()) + 1e-12);
            (floor + 0.05).ShouldBeGreaterThan(0.9 * values.Min());
            top.ShouldBeGreaterThanOrEqualTo((1.1 * values.Max()) - 1e-12);
            (top - 0.05).ShouldBeLessThan(1.1 * values.Max());
        }

        // The smallest local volatility, 0.9 times it below 5 %, floors at 0.
        Lab11ChartModel.VolatilityScale(TheoryOf(settings[1])).Min.ShouldBe(0);
    }

    [Fact]
    public void Scale_PricesAreZeroTo75()
    {
        Lab11Scales[] scales =
        [
            Lab11ChartModel.ScalesFor(TheoryOf(Defaults), Estimate.Of(0.3), 0.5),
            Lab11ChartModel.ScalesFor(TheoryOf(Flat with { BaseVolatility = 0.6 }), Estimate.Undefined(new NoValidCell()), 1.98),
        ];

        foreach (var held in scales)
        {
            Lab11ChartModel.ScaleOf(Lab11Surface.Price, held).ShouldBe((0, 75));
        }

        Lab11ChartModel.PriceScaleMin.ShouldBe(0);
        Lab11ChartModel.PriceScaleMax.ShouldBe(75);
    }

    [Theory]
    [InlineData(0.0, 0.01)]
    [InlineData(0.003, 0.01)]
    [InlineData(0.01, 0.01)]
    [InlineData(0.0101, 0.02)]
    [InlineData(0.013, 0.02)]
    [InlineData(0.02, 0.02)]
    [InlineData(0.021, 0.05)]
    [InlineData(0.05, 0.05)]
    [InlineData(0.051, 0.1)]
    [InlineData(0.15, 0.2)]
    [InlineData(0.2, 0.2)]
    [InlineData(0.7, 1)]
    [InlineData(1, 1)]
    [InlineData(1.3, 2)]
    [InlineData(3, 5)]
    [InlineData(6, 10)]
    public void Scale_ErrorIsOneTwoFiveAtOrAboveMaxError(double maxError, double top)
    {
        Lab11ChartModel.ErrorScaleTop(Estimate.Of(maxError)).ShouldBe(top);

        var scales = Lab11ChartModel.ScalesFor(TheoryOf(Defaults), Estimate.Of(maxError), 0.5);
        scales.ErrorMax.ShouldBe(top);
        Lab11ChartModel.ScaleOf(Lab11Surface.Error, scales).ShouldBe((0, top));
    }

    [Fact]
    public void Scale_ErrorWithNoValidCell_IsZeroToOnePercent()
    {
        var undefined = Estimate.Undefined(new NoValidCell());

        Lab11ChartModel.ErrorScaleTop(undefined).ShouldBe(0.01);
        var scales = Lab11ChartModel.ScalesFor(TheoryOf(Defaults), undefined, 0.5);
        Lab11ChartModel.ScaleOf(Lab11Surface.Error, scales).ShouldBe((0, 0.01));
    }

    [Fact]
    public void Slice_YAxisFitsTrueLocalPaddedWithMinimumSpan()
    {
        // The defaults at T* = 0.5: the true local volatility at the quote strikes over t in
        // [0, T*] (no term slope, so t does not move it), padded by 10 % of its span each side.
        var theory = TheoryOf(Defaults);
        var values = Enumerable.Range(0, Lab11ChartModel.QuoteStrikeCount)
            .SelectMany(q => new[] { 0, 0.25, 0.5 }.Select(t => theory.LocalVolatility(t, Lab11Grid.QuoteStrike(q))))
            .ToList();
        var span = values.Max() - values.Min();
        span.ShouldBeGreaterThan(0.04);
        var (low, high) = Lab11ChartModel.SliceYAxis(theory, 0.5);
        low.ShouldBe(values.Min() - (0.1 * span), 1e-12);
        high.ShouldBe(values.Max() + (0.1 * span), 1e-12);

        // DS-18: what the slice draws spans at least 80 % of the axis.
        ((values.Max() - values.Min()) / (high - low)).ShouldBeGreaterThanOrEqualTo(0.8);

        // A term slope moves the range with T*: the ends of t in [0, T*] count.
        var rising = TheoryOf(Defaults with { TermSlope = 0.5 });
        var (_, highAtStart) = Lab11ChartModel.SliceYAxis(rising, 0.02);
        var (_, highAtEnd) = Lab11ChartModel.SliceYAxis(rising, 1.98);
        highAtEnd.ShouldBeGreaterThan(highAtStart);

        // A flat 20 % has no span: the range widens to 4 points, centred.
        var (flatLow, flatHigh) = Lab11ChartModel.SliceYAxis(TheoryOf(Flat), 0.5);
        flatLow.ShouldBe(0.18, 1e-12);
        flatHigh.ShouldBe(0.22, 1e-12);

        // At the ranges' corners the range holds the true local volatility, never starts below 0
        // (DS-19) and spans at least 4 points.
        Lab11Parameters[] corners =
        [
            Flat with { BaseVolatility = 0.05, Skew = 0.1 },
            Defaults with { BaseVolatility = 0.05, Skew = 0.5, Curvature = 0, TermSlope = -0.3 },
            Defaults with { BaseVolatility = 0.6, Skew = -0.5, Curvature = 0.5, TermSlope = 0.5 },
        ];
        foreach (var parameters in corners)
        {
            var corner = TheoryOf(parameters);
            var (cornerLow, cornerHigh) = Lab11ChartModel.SliceYAxis(corner, 1.98);
            cornerLow.ShouldBeGreaterThanOrEqualTo(0, parameters.ToString());
            (cornerHigh - cornerLow).ShouldBeGreaterThanOrEqualTo(0.04 - 1e-12, parameters.ToString());
            foreach (var q in Enumerable.Range(0, Lab11ChartModel.QuoteStrikeCount))
            {
                foreach (var t in new[] { 0, 1, 1.98 })
                {
                    corner.LocalVolatility(t, Lab11Grid.QuoteStrike(q)).ShouldBeInRange(cornerLow, cornerHigh);
                }
            }
        }

        // The first corner spans under 4 points: widened, centred on what it draws.
        var narrow = TheoryOf(corners[0]);
        var narrowValues = Enumerable.Range(0, Lab11ChartModel.QuoteStrikeCount)
            .SelectMany(q => new[] { 0, 1.98 }.Select(t => narrow.LocalVolatility(t, Lab11Grid.QuoteStrike(q))))
            .ToList();
        (narrowValues.Max() - narrowValues.Min()).ShouldBeLessThan(0.04 / 1.2);
        var (narrowLow, narrowHigh) = Lab11ChartModel.SliceYAxis(narrow, 1.98);
        (narrowHigh - narrowLow).ShouldBe(0.04, 1e-12);
        ((narrowLow + narrowHigh) / 2).ShouldBe((narrowValues.Min() + narrowValues.Max()) / 2, 1e-12);

        // The held scales carry the same range.
        var scales = Lab11ChartModel.ScalesFor(theory, Estimate.Of(0.01), 0.5);
        (scales.SliceYMin, scales.SliceYMax).ShouldBe((low, high));
    }

    [Fact]
    public void Heatmap_IsQuoteGridMaturityMajor()
    {
        var parameters = Defaults with { Surface = Lab11Surface.Local };
        var model = Lab11ChartModel.From(DefaultRun.Value, parameters);
        var theory = TheoryOf(parameters);
        var geometry = model.Pack().Geometry.ToArray();

        model.Cells.Count.ShouldBe(CellCount);
        for (var m = 0; m < M; m++)
        {
            for (var q = 0; q < Q; q++)
            {
                var expected = theory.LocalVolatility(Lab11Grid.QuoteMaturity(m), Lab11Grid.QuoteStrike(q));
                model.Cell(m, q).ShouldBe(expected);
                model.Cells[(m * Q) + q].ShouldBe(expected);
                geometry[CellsOffset + (m * Q) + q].ShouldBe(expected);
            }
        }

        // The cell centres are the quote grid's: K_q = 25 + 4.5 q, T_m = 0.02 + 0.04 m.
        Lab11ChartModel.QuoteStrikeAt(0).ShouldBe(25);
        Lab11ChartModel.QuoteStrikeAt(50).ShouldBe(250);
        Lab11ChartModel.QuoteStrikeAt(17).ShouldBe(101.5);
        Lab11ChartModel.QuoteMaturityAt(0).ShouldBe(0.02, 1e-12);
        Lab11ChartModel.QuoteMaturityAt(49).ShouldBe(1.98, 1e-12);
        Lab11ChartModel.HalfStrikeStep.ShouldBe(2.25);
        Lab11ChartModel.HalfMaturityStep.ShouldBe(0.02, 1e-15);
    }

    [Fact]
    public void Heatmap_EachSurface_ReadsItsAccessor()
    {
        var snapshot = NoisyRun.Value;
        foreach (var surface in Enum.GetValues<Lab11Surface>())
        {
            var model = Lab11ChartModel.From(snapshot, Noisy with { Surface = surface });
            model.Surface.ShouldBe(surface);
            for (var m = 0; m < M; m++)
            {
                for (var q = 0; q < Q; q++)
                {
                    var cell = model.Cell(m, q);
                    switch (surface)
                    {
                        case Lab11Surface.Local:
                            cell.ShouldBe(snapshot.TrueLocalVolatility(m, q));
                            break;
                        case Lab11Surface.Price:
                            cell.ShouldBe(snapshot.Quote(m, q));
                            break;
                        case Lab11Surface.Implied:
                            cell.ShouldBe(snapshot.TryImpliedVolatility(m, q, out var implied) ? implied : double.NaN);
                            break;
                        case Lab11Surface.Recovered:
                            cell.ShouldBe(snapshot.TryRecovered(m, q, out var recovered) ? recovered : double.NaN);
                            break;
                        default:
                            cell.ShouldBe(snapshot.TryError(m, q, out var error) ? error : double.NaN);
                            break;
                    }
                }
            }
        }

        // Prices reads the quotes as Dupire consumes them (question 16), not the model prices.
        var prices = Lab11ChartModel.From(snapshot, Noisy with { Surface = Lab11Surface.Price });
        Enumerable.Range(0, CellCount).Any(c => prices.Cells[c] != snapshot.Price(c / Q, c % Q)).ShouldBeTrue();
    }

    [Fact]
    public void Hatch_NonValidRecoveredAndErrorCellsAreNaNWithStatus()
    {
        var snapshot = NoisyRun.Value;
        foreach (var surface in new[] { Lab11Surface.Recovered, Lab11Surface.Error })
        {
            var model = Lab11ChartModel.From(snapshot, Noisy with { Surface = surface });
            var geometry = model.Pack().Geometry.ToArray();
            var hatched = 0;
            for (var m = 0; m < M; m++)
            {
                for (var q = 0; q < Q; q++)
                {
                    var status = snapshot.RecoveredStatus(m, q);
                    model.Status(m, q).ShouldBe((int)status);
                    geometry[StatusOffset + (m * Q) + q].ShouldBe((double)(int)status);
                    if (status == Lab11CellStatus.Valid)
                    {
                        double.IsFinite(model.Cell(m, q)).ShouldBeTrue();
                        model.IsHatched(m, q).ShouldBeFalse();
                    }
                    else
                    {
                        model.Cell(m, q).ShouldBe(double.NaN);
                        model.IsHatched(m, q).ShouldBeTrue();
                        hatched += 1;
                    }
                }
            }

            // Every edge cell is invalid; the noise makes some interior cell invalid too.
            hatched.ShouldBe(snapshot.InvalidCount);
            hatched.ShouldBeGreaterThanOrEqualTo((2 * (M + Q)) - 4);
        }
    }

    [Fact]
    public void Hatch_UndefinedImpliedCellsAreNaNWithStatus255()
    {
        var defined = new bool[CellCount];
        for (var c = 0; c < CellCount; c++)
        {
            defined[c] = c % 7 != 0;
        }

        var snapshot = Assembled(defined);
        var model = Lab11ChartModel.From(snapshot, Defaults with { Surface = Lab11Surface.Implied });
        var geometry = model.Pack().Geometry.ToArray();
        for (var c = 0; c < CellCount; c++)
        {
            if (defined[c])
            {
                model.Cells[c].ShouldBe(0.2);
                model.Statuses[c].ShouldBe((byte)0);
            }
            else
            {
                model.Cells[c].ShouldBe(double.NaN);
                model.Statuses[c].ShouldBe((byte)255);
                geometry[StatusOffset + c].ShouldBe(255);
            }
        }

        StageLayout.LocalVolatilityStatusUndefined.ShouldBe(255);
        model.InvalidCount.ShouldBe(defined.Count(d => !d));
    }

    [Fact]
    public void Caption_PerSurface_CountsItsInvalidOrUndefinedCells()
    {
        var defined = new bool[CellCount];
        for (var c = 0; c < CellCount; c++)
        {
            defined[c] = c % 5 != 0;
        }

        var assembled = Assembled(defined);
        var undefined = defined.Count(d => !d);
        var implied = Lab11ChartModel.From(assembled, Defaults with { Surface = Lab11Surface.Implied });
        implied.InvalidCount.ShouldBe(undefined);
        implied.HasCaption.ShouldBeTrue();
        implied.Caption(En.Lab11).ShouldBe(En.Lab11.Caption(Lab11Surface.Implied, undefined));

        var snapshot = NoisyRun.Value;
        foreach (var surface in Enum.GetValues<Lab11Surface>())
        {
            var model = Lab11ChartModel.From(snapshot, Noisy with { Surface = surface });
            var layout = model.Pack().Layout.ToArray();
            var expected = surface switch
            {
                Lab11Surface.Recovered or Lab11Surface.Error => snapshot.InvalidCount,
                Lab11Surface.Implied => Enumerable.Range(0, CellCount).Count(c => !snapshot.TryImpliedVolatility(c / Q, c % Q, out _)),
                _ => 0,
            };

            model.InvalidCount.ShouldBe(expected, surface.ToString());
            layout[StageLayout.LocalVolatilityInvalidCountIndex].ShouldBe(expected);
            layout[StageLayout.LocalVolatilitySubstitutedCountIndex].ShouldBe(snapshot.SubstitutedCount);
            var captioned = surface is Lab11Surface.Implied or Lab11Surface.Recovered or Lab11Surface.Error;
            model.HasCaption.ShouldBe(captioned);
            (layout[StageLayout.LocalVolatilityFlagsIndex] & StageLayout.LocalVolatilityFlagHasCaption).ShouldBe(
                captioned ? StageLayout.LocalVolatilityFlagHasCaption : 0);
            model.Caption(En.Lab11).ShouldBe(captioned ? En.Lab11.Caption(surface, expected) : null);
        }
    }

    [Fact]
    public void Scales_HeldDuringDrag_RefitOnRelease()
    {
        // The drag starts at the defaults and moves sigma0 to 40 %: the held scales stay the
        // defaults' until the release refits them to the new values (DEC-353).
        var start = Defaults with { Surface = Lab11Surface.Recovered };
        var held = Lab11ChartModel.ScalesFor(TheoryOf(start), DefaultRun.Value.MaxInteriorError, start.SliceMaturity);
        var moved = start with { BaseVolatility = 0.4 };
        var snapshot = Complete(moved);
        var own = Lab11ChartModel.ScalesFor(snapshot.Theory, snapshot.MaxInteriorError, moved.SliceMaturity);
        own.ShouldNotBe(held);

        var model = Lab11ChartModel.Reusable();
        model.Update(snapshot, moved, held);
        (model.ScaleMin, model.ScaleMax).ShouldBe((held.VolatilityMin, held.VolatilityMax));
        (model.SliceYMin, model.SliceYMax).ShouldBe((held.SliceYMin, held.SliceYMax));
        model.Update(snapshot, moved with { Surface = Lab11Surface.Error }, held);
        model.ScaleMax.ShouldBe(held.ErrorMax);

        model.Update(snapshot, moved with { Surface = Lab11Surface.Error });
        (model.ScaleMin, model.ScaleMax).ShouldBe((0, own.ErrorMax));
        model.Update(snapshot, moved with { Surface = Lab11Surface.Recovered });
        (model.ScaleMin, model.ScaleMax).ShouldBe((own.VolatilityMin, own.VolatilityMax));
        (model.SliceYMin, model.SliceYMax).ShouldBe((own.SliceYMin, own.SliceYMax));

        // Prices is never held: fixed at [0, 75].
        model.Update(snapshot, moved with { Surface = Lab11Surface.Price }, held);
        (model.ScaleMin, model.ScaleMax).ShouldBe((0, 75));
    }

    [Fact]
    public void Scale_CellsBeyond_EndTicksReadAtMostOrAtLeast()
    {
        var parameters = Defaults with { Surface = Lab11Surface.Local };
        var values = Lab11ChartModel.From(DefaultRun.Value, parameters).Cells;
        var (low, high) = (values.Min(), values.Max());
        var own = Lab11ChartModel.ScalesFor(TheoryOf(parameters), Estimate.Of(0.01), parameters.SliceMaturity);

        // Its own scale holds every cell: no end tick is marked.
        var inside = Lab11ChartModel.From(DefaultRun.Value, parameters, own);
        (inside.BelowScale, inside.AboveScale).ShouldBe((false, false));

        // A narrower held scale: the cells below and above take the end colour and flag the ends.
        var narrow = own with { VolatilityMin = low + 0.01, VolatilityMax = high - 0.01 };
        var both = Lab11ChartModel.From(DefaultRun.Value, parameters, narrow);
        (both.BelowScale, both.AboveScale).ShouldBe((true, true));
        var flags = both.Pack().Layout[StageLayout.LocalVolatilityFlagsIndex];
        (flags & StageLayout.LocalVolatilityFlagBelowScale).ShouldBe(StageLayout.LocalVolatilityFlagBelowScale);
        (flags & StageLayout.LocalVolatilityFlagAboveScale).ShouldBe(StageLayout.LocalVolatilityFlagAboveScale);

        var above = Lab11ChartModel.From(DefaultRun.Value, parameters, own with { VolatilityMax = high - 0.01 });
        (above.BelowScale, above.AboveScale).ShouldBe((false, true));
        var below = Lab11ChartModel.From(DefaultRun.Value, parameters, own with { VolatilityMin = low + 0.01 });
        (below.BelowScale, below.AboveScale).ShouldBe((true, false));

        // The words go on the first and last ticks (DEC-354): the scale's ends at a fitting step, on
        // an odd scale the round tick or added end within 5 % of the scale of each end (DS-20).
        var span = narrow.VolatilityMax - narrow.VolatilityMin;
        both.ScaleTicks[0].ShouldBe(narrow.VolatilityMin, 0.05 * span);
        both.ScaleTicks[^1].ShouldBe(narrow.VolatilityMax, 0.05 * span);
        inside.ScaleTicks[0].ShouldBe(own.VolatilityMin, 1e-12);
        inside.ScaleTicks[^1].ShouldBe(own.VolatilityMax, 1e-12);

        En.Lab11.AtMost("15").ShouldBe("≤ 15");
        En.Lab11.AtLeast("25").ShouldBe("≥ 25");
    }

    [Theory]
    [InlineData(0, 75, new[] { 0.0, 25, 50, 75 })]
    [InlineData(0.15, 0.25, new[] { 0.15, 0.175, 0.2, 0.225, 0.25 })]
    [InlineData(0, 0.01, new[] { 0, 0.0025, 0.005, 0.0075, 0.01 })]
    [InlineData(0, 0.02, new[] { 0, 0.005, 0.01, 0.015, 0.02 })]
    [InlineData(0, 0.05, new[] { 0, 0.01, 0.02, 0.03, 0.04, 0.05 })]
    [InlineData(0, 0.1, new[] { 0, 0.025, 0.05, 0.075, 0.1 })]
    public void ScaleTicks_AreLargestStepGivingThreeToFiveEqualParts(double min, double max, double[] expected)
    {
        var ticks = new double[Lab11ChartModel.MaxScaleTickCount];
        var count = Lab11ChartModel.ScaleTicksFor(min, max, ticks);

        ticks[..count].ShouldBe(expected);
    }

    [Fact]
    public void ScaleLabelColumnChars_EndLongerWithPrefix_CountsPrefixedForm()
    {
        // Prices' ticks: "≥ 75" (4) is wider than any plain text (2), flagged or not (spec Q-050, B4).
        Lab11ChartModel.ScaleLabelColumnChars(["0", "25", "50", "75"], En.Lab11).ShouldBe(4);

        // A middle text longer than both prefixed ends sets the column itself ("0.25"), until the
        // prefixed top end is longer still ("≥ 100").
        Lab11ChartModel.ScaleLabelColumnChars(["0", "0.25", "0.5", "0.75", "1"], En.Lab11).ShouldBe(4);
        Lab11ChartModel.ScaleLabelColumnChars(["0", "0.25", "0.5", "0.75", "100"], En.Lab11).ShouldBe(5);
    }

    [Fact]
    public void ScaleLabelColumnChars_OneText_CountsAtMostFormOnly()
    {
        // One text is the first label: "≤ 20", never also prefixed "≥ " ("≥ ≤ 20").
        Lab11ChartModel.ScaleLabelColumnChars(["20"], En.Lab11).ShouldBe(En.Lab11.AtMost("20").Length);
        Lab11ChartModel.ScaleLabelColumnChars(["20"], En.Lab11).ShouldBe(4);
    }

    [Fact]
    public void ScaleLabelColumnChars_Empty_ReturnsZero()
    {
        Lab11ChartModel.ScaleLabelColumnChars([], En.Lab11).ShouldBe(0);
    }

    [Fact]
    public void ScaleTicks_NoFittingStep_FallsBackToRoundTicksWithEnds()
    {
        // [5 %, 40 %]: no ladder step splits 35 % into 3 to 5 equal parts; the round ticks every
        // 10 % (ChartTicks.For, target 5), the low end added (DS-20), the top a tick already.
        var ticks = new double[Lab11ChartModel.MaxScaleTickCount];
        var count = Lab11ChartModel.ScaleTicksFor(0.05, 0.4, ticks);
        ticks[..count].ShouldBe([0.05, 0.1, 0.2, 0.3, 0.4]);
        ChartTicks.WithEnds(ChartTicks.For(0.05, 0.4, 5), 0.05, 0.4).ShouldBe(ticks[..count]);

        // On the model: the Prices scale packs its four ticks.
        var prices = Lab11ChartModel.From(DefaultRun.Value, Defaults with { Surface = Lab11Surface.Price });
        prices.ScaleTicks.ShouldBe([0, 25, 50, 75]);
        prices.Pack().Layout[StageLayout.LocalVolatilityScaleTickCountIndex].ShouldBe(4);
    }

    [Fact]
    public void Slice_IsTrueLocalImpliedRecoveredAtSnappedMaturity()
    {
        // T* = 0.51 is not a quote maturity: the slice is at m = 12, T = 0.50 (R4).
        var snapshot = NoisyRun.Value;
        var model = Lab11ChartModel.From(snapshot, Noisy with { SliceMaturity = 0.51 });
        var geometry = model.Pack().Geometry.ToArray();
        var layout = model.Pack().Layout.ToArray();
        const int Row = 12;

        model.SliceRow.ShouldBe(Row);
        layout[StageLayout.LocalVolatilitySliceRowIndex].ShouldBe(Row);
        model.SliceMaturity.ShouldBe(Lab11Grid.QuoteMaturity(Row));
        var gaps = 0;
        for (var q = 0; q < Q; q++)
        {
            var implied = snapshot.TryImpliedVolatility(Row, q, out var sigma) ? sigma : double.NaN;
            var recovered = snapshot.TryRecovered(Row, q, out var hat) ? hat : double.NaN;
            gaps += double.IsNaN(recovered) ? 1 : 0;
            model.SliceTrueLocal[q].ShouldBe(snapshot.TrueLocalVolatility(Row, q));
            model.SliceImplied[q].ShouldBe(implied);
            model.SliceRecovered[q].ShouldBe(recovered);
            geometry[SliceOffset + (3 * q)].ShouldBe(snapshot.TrueLocalVolatility(Row, q));
            geometry[SliceOffset + (3 * q) + 1].ShouldBe(implied);
            geometry[SliceOffset + (3 * q) + 2].ShouldBe(recovered);
        }

        // The edge strikes are never valid (R5): a gap at each end.
        gaps.ShouldBeGreaterThanOrEqualTo(2);
        model.SliceRecovered[0].ShouldBe(double.NaN);
        model.SliceRecovered[^1].ShouldBe(double.NaN);
    }

    // The cached-bracket true local volatility (review round 1, FG-PERF) equals the theory's own
    // evaluation bit for bit, at every preset's model values.
    [Fact]
    public void Heatmap_Local_IsBitIdenticalToTheory()
    {
        foreach (var preset in Lab11.Definition.Presets)
        {
            var parameters = Lab11Parameters.From(preset.ApplyTo(Lab11.Definition.Defaults())) with { Surface = Lab11Surface.Local };
            var theory = TheoryOf(parameters);
            var model = Lab11ChartModel.From(Partial(parameters, 0), parameters);

            model.NoData.ShouldBeFalse();
            for (var m = 0; m < M; m++)
            {
                for (var q = 0; q < Q; q++)
                {
                    var expected = theory.LocalVolatility(Lab11Grid.QuoteMaturity(m), Lab11Grid.QuoteStrike(q));
                    BitConverter.DoubleToInt64Bits(model.Cell(m, q)).ShouldBe(BitConverter.DoubleToInt64Bits(expected), preset.Id);
                }
            }
        }
    }

    [Fact]
    public void Slice_TrueLocalAndCurve_AreBitIdenticalToTheory()
    {
        foreach (var preset in Lab11.Definition.Presets)
        {
            foreach (var sliceMaturity in new[] { 0.02, 0.5, 1.02, 1.98 })
            {
                var parameters = Lab11Parameters.From(preset.ApplyTo(Lab11.Definition.Defaults())) with { SliceMaturity = sliceMaturity };
                var theory = TheoryOf(parameters);
                var model = Lab11ChartModel.NotComputed(parameters);

                for (var q = 0; q < Q; q++)
                {
                    var expected = theory.LocalVolatility(model.SliceMaturity, Lab11Grid.QuoteStrike(q));
                    BitConverter.DoubleToInt64Bits(model.SliceTrueLocal[q]).ShouldBe(BitConverter.DoubleToInt64Bits(expected), preset.Id);
                }

                for (var j = 0; j < 241; j++)
                {
                    var expected = theory.LocalVolatility(model.SliceMaturity, Lab11ChartModel.CurveX(j));
                    BitConverter.DoubleToInt64Bits(model.SliceCurve[j]).ShouldBe(BitConverter.DoubleToInt64Bits(expected), preset.Id);
                }
            }
        }
    }

    [Fact]
    public void Slice_CurveIsTrueLocalVolatilityOver241Points()
    {
        var parameters = Defaults with { TermSlope = 0.3, SliceMaturity = 1.02 };
        var model = Lab11ChartModel.NotComputed(parameters);
        var theory = TheoryOf(parameters);
        var geometry = model.Pack().Geometry.ToArray();
        var layout = model.Pack().Layout.ToArray();

        model.SliceCurve.Count.ShouldBe(241);
        StageLayout.LocalVolatilitySliceCurvePointCount.ShouldBe(241);
        layout[StageLayout.LocalVolatilitySliceCurveOffsetIndex].ShouldBe(SliceCurveOffset);
        Lab11ChartModel.CurveX(0).ShouldBe(25);
        Lab11ChartModel.CurveX(240).ShouldBe(250);
        for (var j = 0; j < 241; j++)
        {
            Lab11ChartModel.CurveX(j).ShouldBe(25 + (225.0 * j / 240), 1e-12);
            var expected = theory.LocalVolatility(model.SliceMaturity, Lab11ChartModel.CurveX(j));
            model.SliceCurve[j].ShouldBe(expected);
            geometry[SliceCurveOffset + j].ShouldBe(expected);
        }

        // The curve's ends are the slice's true local volatility at the first and last strikes.
        model.SliceCurve[0].ShouldBe(model.SliceTrueLocal[0]);
        model.SliceCurve[240].ShouldBe(model.SliceTrueLocal[^1]);
    }

    [Theory]
    [InlineData(0.02, 0)]
    [InlineData(0.04, 0)]
    [InlineData(0.05, 1)]
    [InlineData(0.5, 12)]
    [InlineData(1.0, 24)]
    [InlineData(1.979, 49)]
    [InlineData(1.98, 49)]
    public void Marker_IsAtSnappedTStar(double tStar, int row)
    {
        var model = Lab11ChartModel.NotComputed(Defaults with { SliceMaturity = tStar });
        var geometry = model.Pack().Geometry;

        model.SliceRow.ShouldBe(row);
        model.SliceMaturity.ShouldBe(Lab11Grid.QuoteMaturity(row));
        geometry[StageLayout.LocalVolatilitySliceMaturityIndex].ShouldBe(Lab11Grid.QuoteMaturity(row));
        model.ViewY(model.SliceMaturity).ShouldBe(400 - (Lab11Grid.QuoteMaturity(row) / 2 * 400), 1e-9);
    }

    [Fact]
    public void HeldSurfaces_ProvisionalUsesLastCompleteForIncompleteStages()
    {
        // The last complete frame is the defaults'; a skew drag fills its new run to the quotes
        // (150 items): Forward and Quotes complete, the rest held.
        var complete = DefaultRun.Value;
        var dragged = Defaults with { Skew = 0.3 };
        var partial = Partial(dragged, 150);
        partial.CompleteStages.ShouldBe(Lab11Stages.Forward | Lab11Stages.Quotes);

        var model = Lab11ChartModel.Reusable();
        model.Update(complete, Defaults);
        model.HeldStages.ShouldBe(Lab11Stages.None);

        model.Update(partial, dragged with { Surface = Lab11Surface.Recovered });
        model.HeldStages.ShouldBe(Lab11Stages.Recovered | Lab11Stages.Repriced | Lab11Stages.Implied);
        model.NoData.ShouldBeFalse();
        for (var c = 0; c < CellCount; c++)
        {
            model.Cells[c].ShouldBe(complete.TryRecovered(c / Q, c % Q, out var recovered) ? recovered : double.NaN);
        }

        model.InvalidCount.ShouldBe(complete.InvalidCount);
        model.SubstitutedCount.ShouldBe(complete.SubstitutedCount);
        var row = model.SliceRow;
        for (var q = 0; q < Q; q++)
        {
            // The slice's implied line and dots are held; its true local volatility is the new theory.
            model.SliceImplied[q].ShouldBe(complete.TryImpliedVolatility(row, q, out var implied) ? implied : double.NaN);
            model.SliceRecovered[q].ShouldBe(complete.TryRecovered(row, q, out var hat) ? hat : double.NaN);
            model.SliceTrueLocal[q].ShouldBe(partial.TrueLocalVolatility(row, q));
        }

        // A complete stage comes from the new snapshot: Prices are the dragged run's quotes.
        model.Update(partial, dragged with { Surface = Lab11Surface.Price });
        for (var c = 0; c < CellCount; c++)
        {
            model.Cells[c].ShouldBe(partial.Quote(c / Q, c % Q));
        }

        model.Update(partial, dragged with { Surface = Lab11Surface.Local });
        model.Cell(10, 10).ShouldBe(TheoryOf(dragged).LocalVolatility(Lab11Grid.QuoteMaturity(10), Lab11Grid.QuoteStrike(10)));

        // With nothing held yet, an incomplete selected stage has nothing to draw.
        var fresh = Lab11ChartModel.Reusable().Update(partial, dragged with { Surface = Lab11Surface.Implied });
        fresh.NoData.ShouldBeTrue();
        fresh.HeldStages.ShouldBe(Lab11Stages.None);
        fresh.SliceImplied.ShouldAllBe(v => double.IsNaN(v));
    }

    [Fact]
    public void Tag_IsUpdatingOnlyWhileAVisibleElementIsHeld()
    {
        // 300 items end at Repriced: every stage but Implied is complete.
        var partial = Partial(Defaults, 300);
        partial.CompleteStages.HasFlag(Lab11Stages.Implied).ShouldBeFalse();
        partial.CompleteStages.HasFlag(Lab11Stages.Repriced).ShouldBeTrue();

        StageTagKind TagOf(Lab11Snapshot snapshot, Lab11Surface surface, bool compact, bool updating = false)
        {
            var model = Lab11ChartModel.Reusable();
            model.Update(DefaultRun.Value, Defaults);
            model.Update(snapshot, Defaults with { Surface = surface }, compact: compact);
            var tag = (StageTagKind)model.Pack(updating).Layout[StageLayout.TagKindIndex];
            tag.ShouldBe(updating ? StageTagKind.Updating : model.TagKind);
            return tag;
        }

        foreach (var surface in Enum.GetValues<Lab11Surface>())
        {
            // The full stage: the slice's implied line is held, whatever the heatmap shows.
            TagOf(partial, surface, compact: false).ShouldBe(StageTagKind.Updating, surface.ToString());

            // The card: only the selected heatmap's stage counts.
            TagOf(partial, surface, compact: true).ShouldBe(
                surface == Lab11Surface.Implied ? StageTagKind.Updating : StageTagKind.None, surface.ToString());

            // A complete frame holds nothing; the frame's own Updating still tags it.
            TagOf(DefaultRun.Value, surface, compact: false).ShouldBe(StageTagKind.None);
            TagOf(DefaultRun.Value, surface, compact: false, updating: true).ShouldBe(StageTagKind.Updating);
        }

        // Never Provisional, not even at the first items.
        foreach (var ready in new[] { 0, 99, 100, 150, 200, 1_000 })
        {
            foreach (var surface in Enum.GetValues<Lab11Surface>())
            {
                TagOf(Partial(Defaults, ready), surface, compact: false).ShouldNotBe(StageTagKind.Provisional);
            }
        }

        Lab11ChartModel.NotComputed(Defaults).TagKind.ShouldBe(StageTagKind.None);
    }

    [Fact]
    public void MeasureFlag_OnlyForPriceAndImplied()
    {
        foreach (var surface in Enum.GetValues<Lab11Surface>())
        {
            var model = Lab11ChartModel.From(DefaultRun.Value, Defaults with { Surface = surface });
            var measured = surface is Lab11Surface.Price or Lab11Surface.Implied;
            model.MeasureQ.ShouldBe(measured, surface.ToString());
            (model.Pack().Layout[StageLayout.LocalVolatilityFlagsIndex] & StageLayout.LocalVolatilityFlagMeasureQ)
                .ShouldBe(measured ? StageLayout.LocalVolatilityFlagMeasureQ : 0);
            Lab11ChartModel.NotComputed(Defaults with { Surface = surface }).MeasureQ.ShouldBe(measured);
        }
    }

    [Fact]
    public void NotComputed_HasNoCells()
    {
        foreach (var surface in Enum.GetValues<Lab11Surface>())
        {
            var model = Lab11ChartModel.NotComputed(Defaults with { Surface = surface });
            var layout = model.Pack().Layout.ToArray();

            model.NoData.ShouldBeTrue();
            (layout[StageLayout.LocalVolatilityFlagsIndex] & StageLayout.LocalVolatilityFlagNoData).ShouldBe(StageLayout.LocalVolatilityFlagNoData);
            model.Cells.ShouldAllBe(v => double.IsNaN(v));
            model.HeatRuns().ShouldBeEmpty();
            Enumerable.Range(0, CellCount).Any(c => model.IsHatched(c / Q, c % Q)).ShouldBeFalse();
            model.SliceImplied.ShouldAllBe(v => double.IsNaN(v));
            model.SliceRecovered.ShouldAllBe(v => double.IsNaN(v));
            model.SliceCurve.ShouldAllBe(v => double.IsFinite(v));
            model.SliceTrueLocal.ShouldAllBe(v => double.IsFinite(v));
            (model.InvalidCount, model.SubstitutedCount, model.HasCaption, model.Caption(En.Lab11)).ShouldBe((0, 0, false, (string?)null));
            (model.BelowScale, model.AboveScale).ShouldBe((false, false));
            layout[StageLayout.ProgressIndex].ShouldBe(Items);
            layout[StageLayout.PrefixIndex].ShouldBe(Items);
        }
    }

    [Fact]
    public void Pack_RoundTripsThroughLayoutV13KindLocalVolatility()
    {
        var models = new List<Lab11ChartModel>();
        foreach (var surface in Enum.GetValues<Lab11Surface>())
        {
            models.Add(Lab11ChartModel.From(NoisyRun.Value, Noisy with { Surface = surface, SliceMaturity = 1.3 }));
            models.Add(Lab11ChartModel.From(DefaultRun.Value, Defaults with { Surface = surface }, compact: true));
            models.Add(Lab11ChartModel.NotComputed(Defaults with { Surface = surface }));
        }

        models.Add(Lab11ChartModel.Reusable().Update(DefaultRun.Value, Defaults).Update(Partial(Defaults, 200), Defaults).Copy());

        foreach (var model in models)
        {
            var packed = model.Pack();
            var layout = packed.Layout.ToArray();
            layout[StageLayout.VersionIndex].ShouldBe(18);
            layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindLocalVolatility);
            layout[StageLayout.LocalVolatilityQuoteStrikeCountIndex].ShouldBe(51);
            layout[StageLayout.LocalVolatilityQuoteMaturityCountIndex].ShouldBe(50);
            layout[StageLayout.LocalVolatilitySurfaceIndex].ShouldBe((int)model.Surface);
            layout[StageLayout.LocalVolatilityCellsOffsetIndex].ShouldBe(CellsOffset);
            layout[StageLayout.LocalVolatilityStatusOffsetIndex].ShouldBe(StatusOffset);
            layout[StageLayout.LocalVolatilitySliceOffsetIndex].ShouldBe(SliceOffset);
            layout[StageLayout.LocalVolatilityScaleTickCountIndex].ShouldBe(model.ScaleTicks.Count);
            layout[StageLayout.LocalVolatilityScaleTickOffsetIndex].ShouldBe(ScaleTickOffset);
            packed.Geometry.Length.ShouldBe(ScaleTickOffset + model.ScaleTicks.Count);
            packed.Geometry[ScaleTickOffset..].ToArray().ShouldBe(model.ScaleTicks);
            packed.Geometry[StageLayout.LocalVolatilityStrikeMinIndex].ShouldBe(25);
            packed.Geometry[StageLayout.LocalVolatilityStrikeMaxIndex].ShouldBe(250);
            packed.Geometry[StageLayout.LocalVolatilityMaturityMinIndex].ShouldBe(0);
            packed.Geometry[StageLayout.LocalVolatilityMaturityMaxIndex].ShouldBe(2);
            packed.Geometry[9].ShouldBe(0);

            var back = Lab11ChartModel.Unpack(packed.Geometry, packed.Layout);
            back.IsReusable.ShouldBeFalse();
            (back.Surface, back.SliceRow, back.SliceMaturity, back.IsCompact, back.NoData, back.MeasureQ, back.HasCaption)
                .ShouldBe((model.Surface, model.SliceRow, model.SliceMaturity, model.IsCompact, model.NoData, model.MeasureQ, model.HasCaption));
            (back.BelowScale, back.AboveScale, back.InvalidCount, back.SubstitutedCount, back.TagKind, back.SlicePlotHeight)
                .ShouldBe((model.BelowScale, model.AboveScale, model.InvalidCount, model.SubstitutedCount, model.TagKind, model.SlicePlotHeight));
            (back.ScaleMin, back.ScaleMax, back.SliceYMin, back.SliceYMax).ShouldBe((model.ScaleMin, model.ScaleMax, model.SliceYMin, model.SliceYMax));
            back.Cells.ShouldBe(model.Cells);
            back.Statuses.ShouldBe(model.Statuses);
            back.SliceTrueLocal.ShouldBe(model.SliceTrueLocal);
            back.SliceImplied.ShouldBe(model.SliceImplied);
            back.SliceRecovered.ShouldBe(model.SliceRecovered);
            back.SliceCurve.ShouldBe(model.SliceCurve);
            back.ScaleTicks.ShouldBe(model.ScaleTicks);
            back.Pack().Geometry.ToArray().ShouldBe(packed.Geometry.ToArray());
        }

        // Anything else throws: another version or kind, a bad status code.
        var good = models[0].Pack();
        var geometry = good.Geometry.ToArray();
        var wrongVersion = good.Layout.ToArray();
        wrongVersion[StageLayout.VersionIndex] = 12;
        Should.Throw<ArgumentException>(() => Lab11ChartModel.Unpack(geometry, wrongVersion));
        var wrongKind = good.Layout.ToArray();
        wrongKind[StageLayout.KindIndex] = StageLayout.KindHedge;
        Should.Throw<ArgumentException>(() => Lab11ChartModel.Unpack(geometry, wrongKind));
        var provisional = good.Layout.ToArray();
        provisional[StageLayout.TagKindIndex] = (int)StageTagKind.Provisional;
        Should.Throw<ArgumentException>(() => Lab11ChartModel.Unpack(geometry, provisional));
        var layoutCopy = good.Layout.ToArray();
        geometry[StatusOffset] = 7;
        Should.Throw<ArgumentException>(() => Lab11ChartModel.Unpack(geometry, layoutCopy));
    }

    [Fact]
    public void Pack_FlagsCarryEveryBit()
    {
        var parameters = Defaults with { Surface = Lab11Surface.Local };
        var own = Lab11ChartModel.ScalesFor(TheoryOf(parameters), Estimate.Of(0.01), parameters.SliceMaturity);
        var values = Lab11ChartModel.From(DefaultRun.Value, parameters).Cells;
        var cases = new (Lab11ChartModel Model, int Flags)[]
        {
            (Lab11ChartModel.From(DefaultRun.Value, parameters), 0),
            (Lab11ChartModel.NotComputed(parameters), StageLayout.LocalVolatilityFlagNoData),
            (Lab11ChartModel.From(DefaultRun.Value, Defaults with { Surface = Lab11Surface.Price }), StageLayout.LocalVolatilityFlagMeasureQ),
            (Lab11ChartModel.From(DefaultRun.Value, Defaults with { Surface = Lab11Surface.Recovered }), StageLayout.LocalVolatilityFlagHasCaption),
            (Lab11ChartModel.From(DefaultRun.Value, parameters, own with { VolatilityMin = values.Min() + 0.01 }), StageLayout.LocalVolatilityFlagBelowScale),
            (Lab11ChartModel.From(DefaultRun.Value, parameters, own with { VolatilityMax = values.Max() - 0.01 }), StageLayout.LocalVolatilityFlagAboveScale),
        };

        new[]
        {
            StageLayout.LocalVolatilityFlagNoData, StageLayout.LocalVolatilityFlagMeasureQ, StageLayout.LocalVolatilityFlagHasCaption,
            StageLayout.LocalVolatilityFlagBelowScale, StageLayout.LocalVolatilityFlagAboveScale,
        }.ShouldBe([1, 2, 4, 8, 16]);
        foreach (var (model, flags) in cases)
        {
            var packed = model.Pack();
            packed.Layout[StageLayout.LocalVolatilityFlagsIndex].ShouldBe(flags);
            var back = Lab11ChartModel.Unpack(packed.Geometry, packed.Layout);
            (back.NoData, back.MeasureQ, back.HasCaption, back.BelowScale, back.AboveScale)
                .ShouldBe((model.NoData, model.MeasureQ, model.HasCaption, model.BelowScale, model.AboveScale));
        }

        // Every bit at once: Implied with undefined cells beyond a narrow scale is all but NoData.
        var all = Lab11ChartModel.From(NoisyRun.Value, Noisy with { Surface = Lab11Surface.Implied },
            own with { VolatilityMin = 0.19, VolatilityMax = 0.21 });
        all.Pack().Layout[StageLayout.LocalVolatilityFlagsIndex].ShouldBe(2 | 4 | 8 | 16);
    }

    [Fact]
    public void Pack_LastIndexIsTwentyThree()
    {
        var layout = Lab11ChartModel.From(DefaultRun.Value, Defaults with { Surface = Lab11Surface.Recovered }).Pack().Layout.ToArray();

        layout.Length.ShouldBe(24);
        StageLayout.LocalVolatilityFlagsIndex.ShouldBe(23);
        layout[23].ShouldBe(StageLayout.LocalVolatilityFlagHasCaption);
        layout[StageLayout.LocalVolatilitySlicePlotHeightIndex].ShouldBe(Lab11ChartModel.SliceViewBoxHeight);

        // The kind's own entries avoid the shared header and each other.
        int[] shared = [StageLayout.VersionIndex, StageLayout.KindIndex, StageLayout.ProgressIndex, StageLayout.TagKindIndex, StageLayout.PrefixIndex];
        int[] own =
        [
            StageLayout.LocalVolatilityQuoteStrikeCountIndex, StageLayout.LocalVolatilityQuoteMaturityCountIndex,
            StageLayout.LocalVolatilitySurfaceIndex, StageLayout.LocalVolatilitySliceRowIndex, StageLayout.LocalVolatilityInvalidCountIndex,
            StageLayout.LocalVolatilitySubstitutedCountIndex, StageLayout.LocalVolatilityCellsOffsetIndex, StageLayout.LocalVolatilityStatusOffsetIndex,
            StageLayout.LocalVolatilitySliceOffsetIndex, StageLayout.LocalVolatilitySliceCurveOffsetIndex, StageLayout.LocalVolatilityScaleTickCountIndex,
            StageLayout.LocalVolatilityScaleTickOffsetIndex, StageLayout.LocalVolatilitySlicePlotHeightIndex, StageLayout.LocalVolatilityFlagsIndex,
        ];
        own.ShouldBeUnique();
        own.ShouldAllBe(index => index >= 0 && index <= 23 && !shared.Contains(index));
        own.Max().ShouldBe(23);
        new[] { 18, 19, 20, 21, 22 }.ShouldAllBe(index => layout[index] == 0);
    }

    [Fact]
    public void Compact_DrawsSelectedHeatmapOnly()
    {
        foreach (var surface in Enum.GetValues<Lab11Surface>())
        {
            var parameters = Defaults with { Surface = surface };
            var full = Lab11ChartModel.From(DefaultRun.Value, parameters);
            var compact = Lab11ChartModel.From(DefaultRun.Value, parameters, compact: true);
            var layout = compact.Pack().Layout.ToArray();

            compact.IsCompact.ShouldBeTrue();
            full.IsCompact.ShouldBeFalse();
            compact.SlicePlotHeight.ShouldBe(0);
            layout[StageLayout.LocalVolatilitySlicePlotHeightIndex].ShouldBe(0);
            full.Pack().Layout[StageLayout.LocalVolatilitySlicePlotHeightIndex].ShouldBe(300);
            compact.Cells.ShouldBe(full.Cells);
            compact.Statuses.ShouldBe(full.Statuses);
            (compact.ScaleMin, compact.ScaleMax).ShouldBe((full.ScaleMin, full.ScaleMax));
            Lab11ChartModel.Unpack(compact.Pack().Geometry, compact.Pack().Layout).IsCompact.ShouldBeTrue();
        }
    }

    [Fact]
    public void Pack_ReusedBuffers_AllocateNothingPerFrame()
    {
        var snapshots = new[] { Partial(Defaults, 100), Partial(Defaults, 150), Partial(Defaults, 300), DefaultRun.Value, NoisyRun.Value };
        var settings = Enum.GetValues<Lab11Surface>().Select(surface => Defaults with { Surface = surface }).ToArray();
        var model = Lab11ChartModel.Reusable();
        var held = Lab11ChartModel.ScalesFor(TheoryOf(Defaults), Estimate.Of(0.01), 0.5);
        var (firstGeometry, firstLayout) = model.Update(DefaultRun.Value, settings[0]).Pack();
        var firstLength = firstGeometry.Length;

        void Frames()
        {
            for (var i = 0; i < snapshots.Length; i++)
            {
                var parameters = settings[i % settings.Length];
                model.Update(snapshots[i], parameters).Pack();
                model.Update(snapshots[i], parameters, held).Pack(updating: true);
                model.Update(snapshots[i], parameters, compact: true).Pack();
            }
        }

        var allocated = Allocations.Minimum(Frames);

        allocated.ShouldBe(0L);
        var (geometry, layout) = model.Update(DefaultRun.Value, settings[0]).Pack();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(layout), ref MemoryMarshal.GetReference(firstLayout)).ShouldBeTrue();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(geometry), ref MemoryMarshal.GetReference(firstGeometry)).ShouldBeTrue();
        geometry.Length.ShouldBe(firstLength);

        // Only a reusable model is updated.
        Should.Throw<InvalidOperationException>(() => Lab11ChartModel.From(DefaultRun.Value, Defaults).Update(DefaultRun.Value, Defaults));
    }

    [Fact]
    public void HeatClasses_AreLiteralStrings()
    {
        Lab11ChartModel.HeatClasses.ShouldBe(
        [
            "fill-heat-1", "fill-heat-2", "fill-heat-3", "fill-heat-4", "fill-heat-5",
            "fill-heat-6", "fill-heat-7", "fill-heat-8", "fill-heat-9",
        ]);

        // The nearest of the nine stops, a value beyond the scale the end stop.
        Lab11ChartModel.HeatStop(0.15, 0.15, 0.25).ShouldBe(0);
        Lab11ChartModel.HeatStop(0.25, 0.15, 0.25).ShouldBe(8);
        Lab11ChartModel.HeatStop(0.2, 0.15, 0.25).ShouldBe(4);
        Lab11ChartModel.HeatStop(0.15 + (0.1 / 16 * 0.99), 0.15, 0.25).ShouldBe(0);
        Lab11ChartModel.HeatStop(0.15 + (0.1 / 16 * 1.01), 0.15, 0.25).ShouldBe(1);
        Lab11ChartModel.HeatStop(0.01, 0.15, 0.25).ShouldBe(0);
        Lab11ChartModel.HeatStop(9, 0.15, 0.25).ShouldBe(8);
        new Lab11HeatRun(0, 0, 1, 3).Class.ShouldBe("fill-heat-4");
        new Lab11HeatRun(0, 0, 1, Lab11HeatRun.Hatch).Class.ShouldBeNull();
    }

    [Fact]
    public void HeatRuns_MergeEqualClassCellsPerRow()
    {
        foreach (var surface in new[] { Lab11Surface.Local, Lab11Surface.Recovered, Lab11Surface.Error })
        {
            var model = Lab11ChartModel.From(NoisyRun.Value, Noisy with { Surface = surface });
            var runs = model.HeatRuns();

            runs.Count.ShouldBeLessThan(CellCount);
            foreach (var row in runs.GroupBy(run => run.Row))
            {
                var ordered = row.ToArray();
                ordered[0].First.ShouldBe(0);
                ordered.Sum(run => run.Count).ShouldBe(Q);
                for (var i = 0; i < ordered.Length; i++)
                {
                    var run = ordered[i];
                    if (i > 0)
                    {
                        run.First.ShouldBe(ordered[i - 1].First + ordered[i - 1].Count);
                        run.Stop.ShouldNotBe(ordered[i - 1].Stop);
                    }

                    for (var q = run.First; q < run.First + run.Count; q++)
                    {
                        var value = model.Cell(row.Key, q);
                        var stop = double.IsNaN(value) ? Lab11HeatRun.Hatch : Lab11ChartModel.HeatStop(value, model.ScaleMin, model.ScaleMax);
                        stop.ShouldBe(run.Stop);
                    }
                }
            }

            runs.Select(run => run.Row).Distinct().Count().ShouldBe(M);
            if (surface != Lab11Surface.Local)
            {
                // The edge cells are hatched: each row starts and ends with a hatch run.
                runs.Where(run => run.IsHatch).ShouldNotBeEmpty();
                runs.First(run => run.Row == 5).IsHatch.ShouldBeTrue();
            }
        }
    }

    // The complete snapshot of parameters' run.
    private static Lab11Snapshot Complete(Lab11Parameters parameters) =>
        new Lab11Run(parameters, Seed.Default).Snapshot(Items);

    // A run of parameters filled to ready items, as a provisional frame shows it.
    private static Lab11Snapshot Partial(Lab11Parameters parameters, int ready)
    {
        var run = Lab11Run.Unfilled(parameters, Seed.Default);
        run.Fill(Items, ready);
        return run.Provisional(Items);
    }

    // Every stage complete with every value 0.2 and the implied values defined where defined says:
    // the snapshot's own constructor is internal to the engine, so it is reached by reflection.
    private static Lab11Snapshot Assembled(bool[] defined)
    {
        var values = new double[CellCount];
        Array.Fill(values, 0.2);
        var statuses = new Lab11CellStatus[CellCount];
        var all = Lab11Stages.Forward | Lab11Stages.Quotes | Lab11Stages.Recovered | Lab11Stages.Repriced | Lab11Stages.Implied;
        var constructor = typeof(Lab11Snapshot).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic).Single();
        return (Lab11Snapshot)constructor.Invoke(
            [all, Lab11Theory.For(Defaults), values, values, statuses, values, values, 0, values, defined]);
    }

    private static bool IsFiveMultiple(double value) => Math.Abs((value / 0.05) - Math.Round(value / 0.05)) < 1e-9;
}
