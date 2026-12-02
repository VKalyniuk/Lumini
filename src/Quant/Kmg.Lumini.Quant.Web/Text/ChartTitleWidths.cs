using Kmg.Lumini.Quant.Web.Text.Es;
using Kmg.Lumini.Quant.Web.Text.Uk;

namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// A y title's measured widths in em at text-label (Manrope 0.875rem): <see cref="OneLineEm"/> is
/// its one-line width L; <see cref="TwoLineEm"/> is W2, the longer line of its best two-line
/// break (the least, over every break at a space, of the wider of the two lines, without the
/// space), equal to L for a title with no space; <see cref="ThreeLineEm"/> is W3, the longer line
/// of its best three-line break likewise, equal to W2 for a title of fewer than three words. W_k
/// is the least width at which greedy wrapping gives at most k lines, so L &gt;= W2 &gt;= W3 &gt; 0.
/// </summary>
public readonly record struct ChartTitleWidth(double OneLineEm, double TwoLineEm, double ThreeLineEm);

/// <summary>
/// The widths of every LAB01-LAB15 y title (spec Q-025, DEC-190; LAB06 and LAB07 spec Q-026; LAB08 spec Q-029; LAB09 spec Q-031; LAB10 specs Q-035 and Q-036; LAB11 spec Q-038; LAB12 spec Q-040; LAB13 spec Q-064; LAB14 spec Q-066; LAB15 specs Q-069 and Q-070): the L, W2 and W3 of
/// <c>ChartYTitle</c>, from which the SVG's title column steps from one line to two and from two
/// to three, and the title's span takes its widest wrapped line, without script. CSS cannot measure text, so the widths are measured once in the
/// browser and rounded up to 0.05em: a column widens slightly early, never late. The ui-check
/// script (test/Quant/ui-check) verifies that no title is wider than its entry; a new or changed y
/// title is measured again.
/// </summary>
public static class ChartTitleWidths
{
    // LAB01's y titles are instance members (spec Q-059, R19): the English keys read the English class.
    private static readonly Lab01ChartText Lab01Chart = new();

    // The Spanish and Ukrainian LAB01 chart text (spec Q-059, R19), read from the translations.
    private static readonly Lab01ChartText Lab01ChartEs = new Lab01ChartTextEs();

    private static readonly Lab01ChartText Lab01ChartUk = new Lab01ChartTextUk();

    // LAB02-LAB12's y titles are instance members of the English classes (spec Q-060, R1).
    private static readonly Lab02Text Lab02En = new();
    private static readonly Lab02Text Lab02Es = new Lab02TextEs();
    private static readonly Lab02Text Lab02Uk = new Lab02TextUk();
    private static readonly Lab03Text Lab03En = new();
    private static readonly Lab03Text Lab03Es = new Lab03TextEs();
    private static readonly Lab03Text Lab03Uk = new Lab03TextUk();
    private static readonly Lab04Text Lab04En = new();
    private static readonly Lab04Text Lab04Es = new Lab04TextEs();
    private static readonly Lab04Text Lab04Uk = new Lab04TextUk();
    private static readonly Lab05Text Lab05En = new();
    private static readonly Lab05Text Lab05Es = new Lab05TextEs();
    private static readonly Lab05Text Lab05Uk = new Lab05TextUk();
    private static readonly Lab06Text Lab06En = new();
    private static readonly Lab06Text Lab06Es = new Lab06TextEs();
    private static readonly Lab06Text Lab06Uk = new Lab06TextUk();
    private static readonly Lab07Text Lab07En = new();
    private static readonly Lab07Text Lab07Es = new Lab07TextEs();
    private static readonly Lab07Text Lab07Uk = new Lab07TextUk();
    private static readonly Lab08Text Lab08En = new();
    private static readonly Lab08Text Lab08Es = new Lab08TextEs();
    private static readonly Lab08Text Lab08Uk = new Lab08TextUk();
    private static readonly Lab09Text Lab09En = new();
    private static readonly Lab09Text Lab09Es = new Lab09TextEs();
    private static readonly Lab09Text Lab09Uk = new Lab09TextUk();
    private static readonly Lab10Text Lab10En = new();
    private static readonly Lab10Text Lab10Es = new Lab10TextEs();
    private static readonly Lab10Text Lab10Uk = new Lab10TextUk();
    private static readonly Lab11Text Lab11En = new();
    private static readonly Lab11Text Lab11Es = new Lab11TextEs();
    private static readonly Lab11Text Lab11Uk = new Lab11TextUk();
    private static readonly Lab12Text Lab12En = new();
    private static readonly Lab12Text Lab12Es = new Lab12TextEs();
    private static readonly Lab12Text Lab12Uk = new Lab12TextUk();

    // LAB13's y titles are instance members of the English class (spec Q-064); its es and uk titles
    // are entries already in the table (see the LAB13 rows below).
    private static readonly Lab13Text Lab13En = new();

    // LAB14's y titles are instance members of the English class (spec Q-066); its es and uk titles
    // are read from the translations (see the LAB14 rows below).
    private static readonly Lab14Text Lab14En = new();
    private static readonly Lab14Text Lab14Es = new Lab14TextEs();
    private static readonly Lab14Text Lab14Uk = new Lab14TextUk();

    // LAB15's y titles are instance members of the English class (spec Q-069); its es and uk titles
    // read the translations (see the LAB15 rows below).
    private static readonly Lab15Text Lab15En = new();
    private static readonly Lab15Text Lab15Es = new Lab15TextEs();
    private static readonly Lab15Text Lab15Uk = new Lab15TextUk();

    private static readonly Dictionary<string, ChartTitleWidth> Widths = new(StringComparer.Ordinal)
    {
        [Lab01Chart.AxisYDensity] = new(3.55, 3.55, 3.55),
        [Lab01Chart.AxisYFrequency] = new(15.85, 8.05, 6.45),
        [Lab01Chart.AxisYProbabilityMass] = new(7.6, 4.9, 4.9),

        // LAB01's es and uk y titles (spec Q-059, R19): measured in headless Chrome in Manrope at
        // 14 px from the site's own font files, with ui-check's L/W2/W3 method, and rounded up. The
        // same measurement gives the English entries above.
        [Lab01ChartEs.AxisYDensity] = new(4.35, 4.35, 4.35),
        [Lab01ChartEs.AxisYFrequency] = new(8.7, 5.1, 5.1),
        [Lab01ChartEs.AxisYProbabilityMass] = new(9.8, 5.75, 5.75),
        [Lab01ChartUk.AxisYDensity] = new(4.7, 4.7, 4.7),
        [Lab01ChartUk.AxisYFrequency] = new(8.3, 4.35, 4.35),
        [Lab01ChartUk.AxisYProbabilityMass] = new(5.3, 5.3, 5.3),
        [Lab02En.RunningMeansAxisY] = new(7.65, 3.85, 3.85),
        [Lab02En.ErrorAxisY] = new(6.7, 3.55, 2.25),

        // LAB02's es and uk y titles (translation by recipe), measured as LAB01's above. The
        // Spanish ErrorAxisY is the English string, so its English entry serves it.
        [Lab02Es.RunningMeansAxisY] = new(3.85, 2.85, 2.85),
        [Lab02Uk.RunningMeansAxisY] = new(9.35, 5.1, 4.1),
        [Lab02Uk.ErrorAxisY] = new(8.45, 4.25, 4.05),

        [Lab03En.HistogramAxisY] = new(3.55, 3.55, 3.55),
        [Lab03En.SourceAxisYDensity] = new(3.55, 3.55, 3.55),
        [Lab03En.SourceAxisYProbabilityMass] = new(7.6, 4.9, 4.9),

        // LAB03's es and uk y titles (translation by recipe): measured as LAB01's above. The
        // discrete title is shortened to fit the lab's widest English W3 (DEC-443).
        [Lab03Es.HistogramAxisY] = new(4.35, 4.35, 4.35),
        [Lab03Es.SourceAxisYProbabilityMass] = new(6.45, 3.75, 2.5),
        [Lab03Uk.HistogramAxisY] = new(4.7, 4.7, 4.7),
        [Lab03Uk.SourceAxisYProbabilityMass] = new(3.75, 1.95, 1.65),

        [Lab04En.StackAxisY] = new(11.9, 6.6, 5.15),
        [Lab04En.CoverageAxisY] = new(4.45, 4.45, 4.45),
        [Lab04En.BiasAxisY] = new(4, 4, 4),

        // LAB04's es and uk y titles (translation by recipe): measured with ui-check's L/W2/W3 method, rounded up.
        [Lab04Es.StackAxisY] = new(11.1, 5.75, 4.2),
        [Lab04Es.CoverageAxisY] = new(4.75, 4.75, 4.75),
        [Lab04Es.BiasAxisY] = new(3.95, 3.95, 3.95),
        [Lab04Uk.StackAxisY] = new(13.6, 7.3, 6.1),
        [Lab04Uk.CoverageAxisY] = new(4.5, 4.5, 4.5),
        [Lab04Uk.BiasAxisY] = new(4.95, 4.95, 4.95),
        [Lab05En.StageAxisY] = new(3.55, 3.55, 3.55),
        [Lab05En.PowerAxisY] = new(4.2, 4.2, 4.2),

        // LAB05's es and uk y titles, measured as LAB01's es and uk entries; the stage's "Densidad"
        // and "Щільність" are LAB01's entries above.
        [Lab05Es.PowerAxisY] = new(5.15, 5.15, 5.15),
        [Lab05Uk.PowerAxisY] = new(6.85, 6.85, 6.85),

        // LAB06 and LAB07 (spec Q-026): measured in the browser (spec Q-047), script off at 360 px
        // (ui-check's ytitle-measured lines; the mean-value square's title with est=mean).
        [Lab06En.StageAxisY] = new(4.6, 3.8, 3.8),
        [Lab06En.PositionsAxisY] = new(4.9, 4.9, 4.9),
        [Lab06En.TimeAxisY] = new(3.55, 3.55, 3.55),

        // LAB06's es and uk y titles (translation by recipe): measured as LAB01's es and uk entries.
        [Lab06Es.StageAxisY] = new(4.75, 3.95, 3.95),
        [Lab06Es.PositionsAxisY] = new(5.75, 5.75, 5.75),
        [Lab06Es.TimeAxisY] = new(4.35, 4.35, 4.35),
        [Lab06Uk.StageAxisY] = new(6.3, 5.45, 5.45),
        [Lab06Uk.PositionsAxisY] = new(5.3, 5.3, 5.3),
        [Lab06Uk.TimeAxisY] = new(4.7, 4.7, 4.7),

        [Lab07Text.SquareAxisYHitOrMiss] = new(1.1, 1.1, 1.1),
        [Lab07En.SquareAxisYMeanValue] = new(7.5, 4.25, 3.1),
        [Lab07Text.ConvergenceAxisY] = new(0.75, 0.75, 0.75),
        [Lab07En.SpreadAxisY] = new(3.55, 3.55, 3.55),

        // LAB07's es and uk y titles (translation by recipe): measured as LAB01's above; the spread
        // chart's "Densidad" and "Щільність" are LAB01's entries.
        [Lab07Es.SquareAxisYMeanValue] = new(7.1, 4.15, 2.8),
        [Lab07Uk.SquareAxisYMeanValue] = new(7.7, 4.15, 3.35),

        // LAB08 (spec Q-029): measured in the browser (spec Q-050, G2/G3), script off at 360 px
        // (ui-check's ytitle-measured lines; the moments title with incr=on). The distribution and
        // increments charts' "Density" is the entry above.
        [Lab08En.PathsAxisY] = new(3.15, 2.35, 2.35),
        [Lab08En.DistributionAxisY] = new(3.55, 3.55, 3.55),
        [Lab08En.IncrementsAxisY] = new(3.55, 3.55, 3.55),
        [Lab08En.MomentsAxisY] = new(15.5, 8.3, 5.85),

        // LAB08's es and uk y titles: measured with ui-check's L/W2/W3 method as LAB01's. The
        // distribution chart's density is abbreviated to fit its 800 x 200 plot at 320 px; the
        // increments chart's is LAB01's entry. The Spanish moments title's W2 is raised to half its L.
        [Lab08Es.PathsAxisY] = new(3.75, 2.95, 2.95),
        [Lab08Es.DistributionAxisY] = new(2.65, 2.65, 2.65),
        [Lab08Es.MomentsAxisY] = new(14.05, 7.05, 5.6),
        [Lab08Uk.PathsAxisY] = new(2.95, 2.1, 2.1),
        [Lab08Uk.DistributionAxisY] = new(3.1, 3.1, 3.1),
        [Lab08Uk.MomentsAxisY] = new(15.7, 9.65, 5.85),

        // LAB09 (spec Q-031): measured in the browser (spec Q-050), script off at 360 px (ui-check's
        // ytitle-measured lines; the raw titles with raw=on). The decomposition's W2 is raised to
        // half its L.
        [Lab09En.ScatterAxisYExcess] = new(16.85, 9.2, 6.15),
        [Lab09En.ScatterAxisYRaw] = new(12.65, 6.7, 5.2),
        [Lab09En.SmlAxisYExcess] = new(16, 9.1, 6.05),
        [Lab09En.SmlAxisYRaw] = new(12.55, 6.7, 5.2),
        [Lab09En.DecompositionAxisY] = new(12.15, 6.1, 4.3),

        // LAB09's es and uk y titles: measured with ui-check's L/W2/W3 method as LAB01's, rounded up.
        [Lab09Es.ScatterAxisYExcess] = new(16.5, 9.15, 5.8),
        [Lab09Es.ScatterAxisYRaw] = new(15.5, 7.9, 5.8),
        [Lab09Es.SmlAxisYExcess] = new(15.45, 8.4, 5.5),
        [Lab09Es.SmlAxisYRaw] = new(13.9, 7.9, 5.8),
        [Lab09Es.DecompositionAxisY] = new(10.25, 5.9, 3.95),
        [Lab09Uk.ScatterAxisYExcess] = new(17.05, 10.95, 5.95),
        [Lab09Uk.ScatterAxisYRaw] = new(13.75, 8.45, 5.1),
        [Lab09Uk.SmlAxisYExcess] = new(15.3, 10.1, 5.05),
        [Lab09Uk.SmlAxisYRaw] = new(14.6, 9.4, 5.05),
        [Lab09Uk.DecompositionAxisY] = new(12.9, 6.9, 4.95),

        // LAB10 (spec Q-035): not yet measured in the browser - estimated as Q-031 did, at 0.5em a
        // character with each line's own characters and rounded up, so a column widens early, never
        // late; the ui-check script measures them again. The convergence chart's y title is the Price
        // chart's, and the distribution's "Density" is the measured entry.
        [Lab10En.PriceAxisY] = new(6.5, 3.5, 3.5),
        [Lab10En.DistributionAxisY] = new(3.55, 3.55, 3.55),

        // LAB10's Hedging tab (spec Q-036): not yet measured in the browser - estimated as Q-035 did,
        // at 0.5em a character with each line's own characters and rounded up, so a column widens
        // early, never late; the ui-check script measures them again. The price row's "Price S" is
        // LAB08's measured paths entry, and the hedge error histogram's "Density" is the measured
        // entry.
        [Lab10En.HedgeValueAxisY] = new(3, 3, 3),
        [Lab10En.HedgeDeltaAxisY] = new(4, 3, 3),
        [Lab10En.SpreadAxisY] = new(6, 3.5, 3.5),

        // LAB10's es and uk y titles (translation by recipe): measured in headless Chrome as LAB01's
        // above. "Densidad", "Щільність" and "Delta Δ" (the English key) already have entries. The
        // 800 x 200 distribution chart's "Densidad" and "Щільність" exceed three lines at 320 px
        // (DEC-443): its copy is "Dens." and "Щільн.".
        [Lab10Es.PriceAxisY] = new(8.05, 4.15, 3.15),
        [Lab10Es.DistributionAxisY] = new(2.65, 2.65, 2.65),
        [Lab10Es.HedgePriceAxisY] = new(3.75, 2.95, 2.95),
        [Lab10Es.HedgeValueAxisY] = new(2.35, 2.35, 2.35),
        [Lab10Es.SpreadAxisY] = new(7.1, 4.9, 4.9),
        [Lab10Uk.PriceAxisY] = new(8.05, 4.1, 4.1),
        [Lab10Uk.DistributionAxisY] = new(3.1, 3.1, 3.1),
        [Lab10Uk.HedgePriceAxisY] = new(2.95, 2.1, 2.1),
        [Lab10Uk.HedgeValueAxisY] = new(4.1, 4.1, 4.1),
        [Lab10Uk.HedgeDeltaAxisY] = new(4.35, 3.5, 3.5),
        [Lab10Uk.SpreadAxisY] = new(4.15, 3.4, 3.4),

        // LAB11 (spec Q-038): not yet measured in the browser - estimated as Q-035 did, at 0.5em a
        // character with each line's own characters and rounded up, so a column widens early, never
        // late; the ui-check script measures them again. The heatmap's "Maturity T (years)" breaks
        // best as "Maturity T" over "(years)", and in three as "Maturity" over "T" over "(years)".
        [Lab11En.HeatmapAxisY] = new(9, 5, 4),

        // LAB11's slice y title and colour scale titles (spec Q-038, review UI-4), the scale's
        // titles laid out right of the heatmap as a y title is (ChartYTitle): measured in the
        // browser (ui-check's measure). The slice's "Volatility (%)" is also the scale's title on
        // the volatility surfaces; "Absolute error (%)"'s W2 is raised to half its L.
        [Lab11En.SliceAxisY] = new(5.9, 3.95, 3.95),
        [Lab11En.PriceScaleTitle] = new(4.25, 2.35, 2.35),
        [Lab11En.ErrorScaleTitle] = new(8.55, 4.3, 4.15),

        // LAB11's es and uk y titles (translation by recipe): measured with ui-check's L/W2/W3 method
        // and rounded up, as LAB01's; the slice and the volatility scale share one title per language.
        [Lab11Es.HeatmapAxisY] = new(9.75, 5.7, 5.7),
        [Lab11Es.SliceAxisY] = new(6.75, 4.8, 4.8),
        [Lab11Es.PriceScaleTitle] = new(7.05, 3.95, 2.95),
        [Lab11Es.ErrorScaleTitle] = new(8.45, 6.05, 4.1),
        [Lab11Uk.HeatmapAxisY] = new(13.8, 9.35, 5.25),
        [Lab11Uk.SliceAxisY] = new(7.35, 5.4, 5.4),
        [Lab11Uk.PriceScaleTitle] = new(7.9, 5.6, 3.75),
        [Lab11Uk.ErrorScaleTitle] = new(11.4, 5.85, 5.4),

        // LAB12 (spec Q-040, Q-029 SR-1): the price chart's "Call price" is LAB11's measured scale
        // title. "Absolute error" and the integrand's title are not yet measured in the browser -
        // estimated as Q-035 did, at 0.5em a character with each line's own characters and rounded
        // up, "Absolute error"'s W2 from LAB11's measured "Absolute", so a column widens early, never
        // late; the ui-check script measures them again.
        [Lab12En.PriceAxisY] = new(4.25, 2.35, 2.35),
        [Lab12En.ErrorAxisY] = new(7, 4.15, 4.15),
        [Lab12Text.IntegrandAxisY] = new(9, 6, 6),

        // LAB12's es and uk y titles: measured with ui-check's L/W2/W3 method, as LAB01's.
        [Lab12Es.PriceAxisY] = new(7.05, 3.95, 2.95),
        [Lab12Es.ErrorAxisY] = new(6.5, 4.1, 4.1),
        [Lab12Uk.PriceAxisY] = new(7.9, 5.6, 3.75),
        [Lab12Uk.ErrorAxisY] = new(9.45, 5.4, 5.4),

        // LAB13 (spec Q-064): the joint scatter's "Y" is not yet measured in the browser - estimated
        // at a wide capital's 0.65em, rounded up, so the column widens early, never late; the
        // ui-check script measures it again. The slice chart's "Density" is LAB01's measured entry.
        [Lab13En.ScatterAxisY] = new(0.65, 0.65, 0.65),

        // LAB13's es and uk y titles (translation by recipe): the joint scatter's "Y" is the English
        // string, so its English entry serves it; the slice chart, taken at 800 x 200, is titled
        // "Dens." and "Щільн." (DEC-443), LAB08's and LAB10's distribution entries above. Measured
        // again with ui-check's L/W2/W3 method in headless Chrome, Manrope at 14 px with its
        // Cyrillic face loaded: "Y" 0.557em, "Dens." 2.614em, "Щільн." 3.097em, each within its entry.

        // LAB14 (spec Q-066): not yet measured in the browser - estimated as Q-035 did, at 0.5em a
        // character with each line's own characters and rounded up, "y" at LAB13's wide 0.65em, so
        // a column widens early, never late; the ui-check script measures them again. The SSE map's
        // "Slope c₁" breaks as "Slope" over "c₁"; "Residual" has no break. The map's two- and
        // three-line widths are measured (review round 1, R1-1): ui-check's W2/W3 at 320, 360 and
        // 768 px give 2.618em, over the estimated 2.5em, rounded up to 0.05em as every entry.
        [Lab14En.ScatterAxisY] = new(0.65, 0.65, 0.65),
        [Lab14En.MapAxisY] = new(4, 2.65, 2.65),
        [Lab14En.ResidualsAxisY] = new(4, 4, 4),

        // LAB14's es and uk y titles (translation by recipe): the scatter's "y" is the English string,
        // so its English entry serves it. Measured with ui-check's L/W2/W3 method in headless Chrome,
        // Manrope at 14 px with its Cyrillic face loaded, and rounded up to 0.05em: "Pendiente c₁"
        // 5.820em, its "Pendiente" 4.715em; "Residuo" 3.752em; "Нахил c₁" 4.017em, its "Нахил"
        // 2.912em; "Залишок" 4.143em. The same run gives English "Slope c₁"'s measured 2.618em.
        [Lab14Es.MapAxisY] = new(5.85, 4.75, 4.75),
        [Lab14Es.ResidualsAxisY] = new(3.8, 3.8, 3.8),
        [Lab14Uk.MapAxisY] = new(4.05, 2.95, 2.95),
        [Lab14Uk.ResidualsAxisY] = new(4.15, 4.15, 4.15),

        // LAB15 (spec Q-069, Q-029 SR-1): the smile's and the term structure's "Implied volatility",
        // breaking as "Implied" over "volatility", measured in the browser (review round 1, R1-6):
        // 7.401em on one line, "volatility" 3.883em, rounded up to 0.05em as every entry; the
        // estimated 9em stepped the SVG's title to two lines where the canvas keeps one. The
        // surface's "Maturity T (years)" is LAB11's heatmap entry above.
        [Lab15En.VolatilityAxisY] = new(7.45, 3.9, 3.9),

        // LAB15's Paths tab (spec Q-070): "Spot S", breaking as "Spot" over "S", measured in the
        // browser (review round 1, R1-4): ui-check at 320, 360 and 768 px gives 3.018em on one line
        // and 2.201em for "Spot", rounded up to 0.05em as every entry; the estimated 3em and 2em
        // wrapped the title in a one-line column, outside its span. "Variance v", breaking as
        // "Variance" over "v", is not yet measured - estimated as Q-035 did, at 0.5em a character
        // with each line's own characters and rounded up, so a column widens early, never late.
        [Lab15En.SpotAxisY] = new(3.05, 2.25, 2.25),
        [Lab15En.VarianceAxisY] = new(5, 4, 4),

        // LAB15's es and uk y titles (translation by recipe): measured with ui-check's L/W2/W3 method
        // in headless Chrome, Manrope at 14 px with its Cyrillic face loaded, rounded up to 0.05em.
        // The surface's "Vencimiento T (años)" and "Строк до погашення T (роки)" are LAB11's heatmap
        // entries, and the spot chart's "Precio S" and "Ціна S" LAB08's and LAB10's price entries.
        // "Імпліцитна волатильність" (W3 6.835em, "волатильність" alone) and "Дисперсія v" (W3
        // 4.931em) exceed three lines at 320 px on the smile, term structure and variance charts
        // (DEC-443): their copy is "Імпліцитна волатильн." (LAB11's "Волатильн.") and "Дисп. v".
        // "Імпліцитна волатильн."'s W2, and so its W3, is raised to half its L.
        [Lab15Es.VolatilityAxisY] = new(8.85, 4.8, 4.8),
        [Lab15Es.VarianceAxisY] = new(4.65, 3.95, 3.95),
        [Lab15Uk.VolatilityAxisY] = new(10.65, 5.35, 5.35),
        [Lab15Uk.VarianceAxisY] = new(3.4, 2.7, 2.7),
    };

    /// <summary>Every title in the table, with its widths.</summary>
    public static IReadOnlyDictionary<string, ChartTitleWidth> All => Widths;

    /// <summary>The widths of <paramref name="title"/> in em at text-label.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The title is not in the table.</exception>
    public static ChartTitleWidth For(string title) =>
        Widths.TryGetValue(title, out var width)
            ? width
            : throw new ArgumentOutOfRangeException(nameof(title), title, "The y title has no measured width.");
}
