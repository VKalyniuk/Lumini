namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// Thinning tick labels without script (DEC-40, spec Q-008 task 7): the SVG prerender cannot
/// measure its width, so the chart's wrapper is a CSS container and each tick label carries one
/// visibility class per band of container widths, decided by <see cref="ChartTicks.Thin"/> at the
/// band's lower edge - the narrowest the band can be, so a label shown in a band fits all of it.
/// The classes are literal strings in this table, so Tailwind's source scan emits them.
/// </summary>
public static class ChartTickBands
{
    /// <summary>
    /// The floor band's width in rem: the chart container at a 320 px viewport (the page's 16 px
    /// gutters, the stage box's border and 12 px padding, the wrapper's 12 px right padding).
    /// </summary>
    public const double FloorRem = 15.625;

    /// <summary>The bands, narrowest first; each applies from its <see cref="ChartTickBand.MinRem"/> up.</summary>
    public static IReadOnlyList<ChartTickBand> Bands { get; } =
    [
        new(FloorRem, Show: "inline", Hide: "hidden"),
        new(24, Show: "@min-[24rem]:inline", Hide: "@min-[24rem]:hidden"),
        new(32, Show: "@min-[32rem]:inline", Hide: "@min-[32rem]:hidden"),
        new(40, Show: "@min-[40rem]:inline", Hide: "@min-[40rem]:hidden"),
        new(48, Show: "@min-[48rem]:inline", Hide: "@min-[48rem]:hidden"),
    ];

    /// <summary>
    /// The bands of a chart that keeps growing with the stage up to its widest container (spec
    /// Q-027 rule 9, spec Q-056 rule 10): the floor band, then one band per rem from 16rem to 63rem,
    /// as the chart container at the widest stage is 63.625rem (a 1056 px stage box less its
    /// border, padding and the wrapper's right padding). Every <see cref="Bands"/> entry is among
    /// them, in order. The canvas thins at its real plot width, so a band is at most 1rem wide: the
    /// SVG and the canvas part on a label only within 1rem of where the canvas changes its decision.
    /// </summary>
    public static IReadOnlyList<ChartTickBand> StageBands { get; } =
    [
        new(FloorRem, Show: "inline", Hide: "hidden"),
        new(16, Show: "@min-[16rem]:inline", Hide: "@min-[16rem]:hidden"),
        new(17, Show: "@min-[17rem]:inline", Hide: "@min-[17rem]:hidden"),
        new(18, Show: "@min-[18rem]:inline", Hide: "@min-[18rem]:hidden"),
        new(19, Show: "@min-[19rem]:inline", Hide: "@min-[19rem]:hidden"),
        new(20, Show: "@min-[20rem]:inline", Hide: "@min-[20rem]:hidden"),
        new(21, Show: "@min-[21rem]:inline", Hide: "@min-[21rem]:hidden"),
        new(22, Show: "@min-[22rem]:inline", Hide: "@min-[22rem]:hidden"),
        new(23, Show: "@min-[23rem]:inline", Hide: "@min-[23rem]:hidden"),
        new(24, Show: "@min-[24rem]:inline", Hide: "@min-[24rem]:hidden"),
        new(25, Show: "@min-[25rem]:inline", Hide: "@min-[25rem]:hidden"),
        new(26, Show: "@min-[26rem]:inline", Hide: "@min-[26rem]:hidden"),
        new(27, Show: "@min-[27rem]:inline", Hide: "@min-[27rem]:hidden"),
        new(28, Show: "@min-[28rem]:inline", Hide: "@min-[28rem]:hidden"),
        new(29, Show: "@min-[29rem]:inline", Hide: "@min-[29rem]:hidden"),
        new(30, Show: "@min-[30rem]:inline", Hide: "@min-[30rem]:hidden"),
        new(31, Show: "@min-[31rem]:inline", Hide: "@min-[31rem]:hidden"),
        new(32, Show: "@min-[32rem]:inline", Hide: "@min-[32rem]:hidden"),
        new(33, Show: "@min-[33rem]:inline", Hide: "@min-[33rem]:hidden"),
        new(34, Show: "@min-[34rem]:inline", Hide: "@min-[34rem]:hidden"),
        new(35, Show: "@min-[35rem]:inline", Hide: "@min-[35rem]:hidden"),
        new(36, Show: "@min-[36rem]:inline", Hide: "@min-[36rem]:hidden"),
        new(37, Show: "@min-[37rem]:inline", Hide: "@min-[37rem]:hidden"),
        new(38, Show: "@min-[38rem]:inline", Hide: "@min-[38rem]:hidden"),
        new(39, Show: "@min-[39rem]:inline", Hide: "@min-[39rem]:hidden"),
        new(40, Show: "@min-[40rem]:inline", Hide: "@min-[40rem]:hidden"),
        new(41, Show: "@min-[41rem]:inline", Hide: "@min-[41rem]:hidden"),
        new(42, Show: "@min-[42rem]:inline", Hide: "@min-[42rem]:hidden"),
        new(43, Show: "@min-[43rem]:inline", Hide: "@min-[43rem]:hidden"),
        new(44, Show: "@min-[44rem]:inline", Hide: "@min-[44rem]:hidden"),
        new(45, Show: "@min-[45rem]:inline", Hide: "@min-[45rem]:hidden"),
        new(46, Show: "@min-[46rem]:inline", Hide: "@min-[46rem]:hidden"),
        new(47, Show: "@min-[47rem]:inline", Hide: "@min-[47rem]:hidden"),
        new(48, Show: "@min-[48rem]:inline", Hide: "@min-[48rem]:hidden"),
        new(49, Show: "@min-[49rem]:inline", Hide: "@min-[49rem]:hidden"),
        new(50, Show: "@min-[50rem]:inline", Hide: "@min-[50rem]:hidden"),
        new(51, Show: "@min-[51rem]:inline", Hide: "@min-[51rem]:hidden"),
        new(52, Show: "@min-[52rem]:inline", Hide: "@min-[52rem]:hidden"),
        new(53, Show: "@min-[53rem]:inline", Hide: "@min-[53rem]:hidden"),
        new(54, Show: "@min-[54rem]:inline", Hide: "@min-[54rem]:hidden"),
        new(55, Show: "@min-[55rem]:inline", Hide: "@min-[55rem]:hidden"),
        new(56, Show: "@min-[56rem]:inline", Hide: "@min-[56rem]:hidden"),
        new(57, Show: "@min-[57rem]:inline", Hide: "@min-[57rem]:hidden"),
        new(58, Show: "@min-[58rem]:inline", Hide: "@min-[58rem]:hidden"),
        new(59, Show: "@min-[59rem]:inline", Hide: "@min-[59rem]:hidden"),
        new(60, Show: "@min-[60rem]:inline", Hide: "@min-[60rem]:hidden"),
        new(61, Show: "@min-[61rem]:inline", Hide: "@min-[61rem]:hidden"),
        new(62, Show: "@min-[62rem]:inline", Hide: "@min-[62rem]:hidden"),
        new(63, Show: "@min-[63rem]:inline", Hide: "@min-[63rem]:hidden"),
    ];

    /// <summary>
    /// The visibility classes of <paramref name="count"/> tick labels in <see cref="Bands"/>, as
    /// <see cref="ClassesFor(int, Func{double, IReadOnlyCollection{int}}, IReadOnlyList{ChartTickBand})"/>.
    /// </summary>
    public static IReadOnlyList<string> ClassesFor(int count, Func<double, IReadOnlyCollection<int>> visibleAt) =>
        ClassesFor(count, visibleAt, Bands);

    /// <summary>
    /// The visibility classes of <paramref name="count"/> tick labels, one string per label:
    /// <paramref name="visibleAt"/> gives the labels shown at a container width in rem (the
    /// caller runs <see cref="ChartTicks.Thin"/> there). The floor band always gets a class; a
    /// wider band only where the label's visibility changes, since a container query cascades
    /// up from the narrower bands. <paramref name="bands"/> are <see cref="Bands"/> or
    /// <see cref="StageBands"/>, narrowest first.
    /// </summary>
    public static IReadOnlyList<string> ClassesFor(
        int count, Func<double, IReadOnlyCollection<int>> visibleAt, IReadOnlyList<ChartTickBand> bands)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentNullException.ThrowIfNull(visibleAt);
        ArgumentNullException.ThrowIfNull(bands);

        var classes = new List<string>[count];
        var shown = new bool?[count];
        for (var i = 0; i < count; i++)
        {
            classes[i] = [];
        }

        foreach (var band in bands)
        {
            var visible = visibleAt(band.MinRem);
            for (var i = 0; i < count; i++)
            {
                var show = visible.Contains(i);
                if (shown[i] != show)
                {
                    classes[i].Add(show ? band.Show : band.Hide);
                    shown[i] = show;
                }
            }
        }

        return classes.Select(list => string.Join(' ', list)).ToArray();
    }
}

/// <summary>A band of chart container widths from <see cref="MinRem"/> up, and the classes that show or hide a label in it.</summary>
public sealed record ChartTickBand(double MinRem, string Show, string Hide);
