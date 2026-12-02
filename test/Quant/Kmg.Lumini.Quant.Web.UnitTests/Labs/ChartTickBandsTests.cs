using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// Thinning without script (DEC-40, spec Q-008 task 7): one visibility class per band of container
// widths, decided by ChartTicks.Thin at the band's floor.
public class ChartTickBandsTests
{
    // Nine x labels of four characters ("0.25"), reserved as the SVG does, on the plot left of a
    // five-character y labels' column.
    private const int Count = 9;
    private const int YLabelChars = 5;

    private static IReadOnlyCollection<int> VisibleAt(double containerRem)
    {
        var length = Lab01ChartModel.PlotWidthRem(containerRem, YLabelChars);
        var positions = Enumerable.Range(0, Count).Select(i => i * length / (Count - 1)).ToArray();
        var widths = Enumerable.Repeat(4 * Lab01ChartModel.CharRem, Count).ToArray();
        return ChartTicks.Thin(positions, widths, length, Lab01ChartModel.ThinGapRem).ToHashSet();
    }

    // The labels a class list shows in a band: the last band at or below it that names the label
    // decides, as the container queries cascade.
    private static HashSet<int> ShownIn(IReadOnlyList<string> classes, ChartTickBand band)
    {
        var shown = new HashSet<int>();
        for (var i = 0; i < classes.Count; i++)
        {
            var tokens = classes[i].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            bool? visible = null;
            foreach (var candidate in ChartTickBands.Bands.Where(b => b.MinRem <= band.MinRem))
            {
                if (tokens.Contains(candidate.Show))
                {
                    visible = true;
                }
                else if (tokens.Contains(candidate.Hide))
                {
                    visible = false;
                }
            }

            visible.ShouldNotBeNull($"label {i} has no class for the floor band");
            if (visible.Value)
            {
                shown.Add(i);
            }
        }

        return shown;
    }

    [Fact]
    public void ClassesFor_EveryBand_ShownSetEqualsThinAtBandFloor()
    {
        var classes = ChartTickBands.ClassesFor(Count, VisibleAt);

        foreach (var band in ChartTickBands.Bands)
        {
            ShownIn(classes, band).Order().ShouldBe(VisibleAt(band.MinRem).Order(), $"band {band.MinRem}rem");
        }

        // The floor band thins (the phone), the widest shows all.
        ShownIn(classes, ChartTickBands.Bands[0]).Count.ShouldBeLessThan(Count);
        ShownIn(classes, ChartTickBands.Bands[^1]).Count.ShouldBe(Count);
    }

    [Fact]
    public void ClassesFor_FirstAndLast_VisibleInEveryBand()
    {
        var classes = ChartTickBands.ClassesFor(Count, VisibleAt);

        foreach (var band in ChartTickBands.Bands)
        {
            var shown = ShownIn(classes, band);
            shown.ShouldContain(0);
            shown.ShouldContain(Count - 1);
        }

        classes[0].ShouldNotContain("hidden");
        classes[^1].ShouldNotContain("hidden");
    }

    [Fact]
    public void ClassesFor_OnlyLiteralClassesFromTable()
    {
        var literal = ChartTickBands.Bands.SelectMany(band => new[] { band.Show, band.Hide }).ToHashSet(StringComparer.Ordinal);

        var classes = ChartTickBands.ClassesFor(Count, VisibleAt);

        classes.SelectMany(list => list.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .ShouldAllBe(name => literal.Contains(name));
    }

    [Fact]
    public void Bands_AscendFromTheFloor()
    {
        ChartTickBands.Bands[0].MinRem.ShouldBe(ChartTickBands.FloorRem);
        ChartTickBands.Bands.Select(band => band.MinRem).ShouldBeInOrder(SortDirection.Ascending);
    }

    [Fact]
    public void StageBands_ExtendBandsToWidestStageInSteps()
    {
        var stage = ChartTickBands.StageBands;

        // The floor first, then every Bands entry among them, in order (spec Q-056, rule 10).
        stage[0].ShouldBe(ChartTickBands.Bands[0]);
        var at = ChartTickBands.Bands.Select(band => stage.ToList().IndexOf(band)).ToArray();
        at.ShouldAllBe(index => index >= 0);
        at.ShouldBeInOrder(SortDirection.Ascending);

        // Every step after the floor at most 1rem, so the SVG parts from the canvas on a label
        // only within 1rem of where the canvas changes its decision.
        stage.Select(band => band.MinRem).ShouldBeInOrder(SortDirection.Ascending);
        for (var i = 1; i < stage.Count; i++)
        {
            (stage[i].MinRem - stage[i - 1].MinRem).ShouldBeLessThanOrEqualTo(1);
        }

        // The chart container at the widest stage (1056 px box) is 63.625rem.
        stage[^1].MinRem.ShouldBe(63);
    }
}
