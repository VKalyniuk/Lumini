namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The entries of <see cref="Lab14StageLegend"/> that depend on the drawn state (the copy's
/// *Charts*, *Legend*): the squared errors with squares, the extra point and its residual with the
/// extra point, the line without it while it is drawn, the regression of x on y with reverse.
/// </summary>
/// <param name="Squares">The trial line's errors are drawn as squares (flag bit 4).</param>
/// <param name="Extra">The extra point is on (flag bit 2).</param>
/// <param name="WithoutExtra">The least-squares line without the extra point is drawn (flag bit 3).</param>
/// <param name="Reverse">The regression of x on y is drawn (flag bit 5).</param>
public readonly record struct Lab14LegendState(bool Squares, bool Extra, bool WithoutExtra, bool Reverse)
{
    /// <summary>The entries of the drawn <paramref name="model"/>.</summary>
    public static Lab14LegendState Of(Lab14ChartModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return new Lab14LegendState(model.ShowSquares, model.HasExtra, model.HasWithoutExtraLine, model.ShowReverse);
    }
}
