namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// Draws one packed LAB01 chart: <paramref name="geometry"/> and <paramref name="layout"/> per
/// <see cref="Lab01ChartModel"/>'s layout table, moving there by <paramref name="transition"/>.
/// In the browser it is the stage module's <c>draw</c>; in a test, a recorder. The views are
/// valid only during the call: the frame reuses the buffers behind them for the next frame, so a
/// draw copies what it keeps (the module copies them before it returns).
/// </summary>
public delegate void LabStageDraw(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout, Transition transition);
