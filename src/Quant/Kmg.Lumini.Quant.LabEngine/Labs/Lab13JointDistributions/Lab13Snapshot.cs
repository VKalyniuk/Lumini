namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// What LAB13 shows at point <c>k</c> (spec Q-063 Domain items 4 to 8), over the first <c>k</c>
/// points: the sample covariance, correlation and variances, the sample Cholesky factor, the
/// conditional slice around x0, the marginal histograms of the shown points and the slice's
/// histogram, and the theory. Every object in it is fresh and owned by the caller; it depends only
/// on the parameters, the seed and the prefix.
/// </summary>
public sealed class Lab13Snapshot
{
    internal Lab13Snapshot(
        int progress,
        int prefix,
        Estimate covariance,
        Estimate correlation,
        Estimate varianceX,
        Estimate varianceY,
        Estimate sampleL11,
        Estimate sampleL21,
        Estimate sampleL22,
        int sliceCount,
        Estimate sliceMean,
        Estimate sliceStandardDeviation,
        ContinuousHistogram marginalX,
        ContinuousHistogram marginalY,
        ContinuousHistogram sliceHistogram,
        Lab13Theory theory)
    {
        Progress = progress;
        Prefix = prefix;
        Covariance = covariance;
        Correlation = correlation;
        VarianceX = varianceX;
        VarianceY = varianceY;
        SampleL11 = sampleL11;
        SampleL21 = sampleL21;
        SampleL22 = sampleL22;
        SliceCount = sliceCount;
        SliceMean = sliceMean;
        SliceStandardDeviation = sliceStandardDeviation;
        MarginalX = marginalX;
        MarginalY = marginalY;
        SliceHistogram = sliceHistogram;
        Theory = theory;
    }

    /// <summary>The progress shown, <c>k</c>: the number of points.</summary>
    public int Progress { get; }

    /// <summary>
    /// The computed prefix every value is taken at: <see cref="Progress"/> in a final snapshot,
    /// <c>min(k, Ready)</c> in a provisional one.
    /// </summary>
    public int Prefix { get; }

    /// <summary><c>true</c> when the values are taken at fewer points than <see cref="Progress"/>.</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>
    /// The sample covariance of x and y (divisor <c>k - 1</c>), <c>sigma_x sigma_y s_UV</c>;
    /// undefined, needing 2 points, below <c>k = 2</c>.
    /// </summary>
    public Estimate Covariance { get; }

    /// <summary>
    /// The sample correlation r, <c>s_UV / sqrt(s_UU s_VV)</c>, clamped to [-1, 1] and the same
    /// for every sigma; undefined, needing 2 points, below <c>k = 2</c>, and with
    /// <see cref="LabEngine.NoSpread"/> when U or V has no spread.
    /// </summary>
    public Estimate Correlation { get; }

    /// <summary>The sample variance of x, <c>sigma_x^2 s_UU</c>; undefined, needing 2 points, below <c>k = 2</c>.</summary>
    public Estimate VarianceX { get; }

    /// <summary>The sample variance of y, <c>sigma_y^2 s_VV</c>; undefined, needing 2 points, below <c>k = 2</c>.</summary>
    public Estimate VarianceY { get; }

    /// <summary>
    /// The sample Cholesky factor's entry (1, 1), <c>sqrt(S11)</c>; undefined, needing 2 points,
    /// below <c>k = 2</c>, then with <see cref="LabEngine.SingularCovariance"/> when the sample
    /// covariance matrix is singular.
    /// </summary>
    public Estimate SampleL11 { get; }

    /// <summary>The sample Cholesky factor's entry (2, 1), <c>S12 / L11</c>; undefined as <see cref="SampleL11"/> is.</summary>
    public Estimate SampleL21 { get; }

    /// <summary>The sample Cholesky factor's entry (2, 2), <c>sqrt(det / S11)</c>; undefined as <see cref="SampleL11"/> is.</summary>
    public Estimate SampleL22 { get; }

    /// <summary>The number of points whose shown x lies within <see cref="Lab13.SliceHalfWidth"/> of x0.</summary>
    public int SliceCount { get; }

    /// <summary>The mean of the slice's y; undefined, needing 1 point, when the slice is empty.</summary>
    public Estimate SliceMean { get; }

    /// <summary>
    /// The sample standard deviation of the slice's y (divisor <c>count - 1</c>); undefined,
    /// needing 2 points, below 2.
    /// </summary>
    public Estimate SliceStandardDeviation { get; }

    /// <summary>
    /// The histogram of the shown x over <c>[-AxisRange sigma_x, AxisRange sigma_x]</c> in
    /// <see cref="Lab13.MarginalBinCount"/> bins; points outside count in its Below and Above.
    /// </summary>
    public ContinuousHistogram MarginalX { get; }

    /// <summary>
    /// The histogram of the shown y over <c>[-AxisRange sigma_y, AxisRange sigma_y]</c> in
    /// <see cref="Lab13.MarginalBinCount"/> bins; points outside count in its Below and Above.
    /// </summary>
    public ContinuousHistogram MarginalY { get; }

    /// <summary>
    /// The histogram of the slice's y over <c>[-AxisRange sigma_y, AxisRange sigma_y]</c> in
    /// <see cref="Lab13.SliceBinCount"/> bins.
    /// </summary>
    public ContinuousHistogram SliceHistogram { get; }

    /// <summary>The theoretical values for the current parameters.</summary>
    public Lab13Theory Theory { get; }
}
