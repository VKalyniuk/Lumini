using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A typed view of LAB02's <see cref="ParameterValues"/>. It holds every parameter, applying or
/// not, so switching the distribution back restores the other distribution's values (DEC-29).
/// <see cref="ShowBand"/> is <c>band == 0</c>: choice index 0 is <c>on</c>.
/// </summary>
public sealed record Lab02Parameters(
    Lab02Distribution Distribution,
    double Mu,
    double Sigma,
    double A,
    double B,
    double ExponentialRate,
    double PoissonRate,
    int Trials,
    double Probability,
    double CauchyLocation,
    double CauchyScale,
    int Observations,
    int Sequences,
    Lab02XAxis XAxis,
    bool ShowBand)
{
    private const int BandOn = 0;
    private const int BandOff = 1;

    /// <summary>
    /// The typed view of <paramref name="values"/>. Throws when an applying value is not valid
    /// (<see cref="LabDefinition.Violations"/>). A value that does not apply is carried without
    /// a range or constraint check; it must still be representable by its typed property, so a
    /// non-applying integer or choice value that is not a whole number within <c>int</c> range
    /// throws as well, and so does a non-applying <c>band</c> value other than 0 (<c>on</c>) or
    /// 1 (<c>off</c>), since <see cref="ShowBand"/> is a <see langword="bool"/>.
    /// </summary>
    public static Lab02Parameters From(ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var violations = Lab02.Definition.Violations(values);
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB02 parameter values are not valid: {string.Join(", ", violations)}.", nameof(values));
        }

        var band = Whole(values, Lab02.BandId);
        if (band is not (BandOn or BandOff))
        {
            throw new ArgumentException(
                $"LAB02 parameter '{Lab02.BandId}' must be 0 (on) or 1 (off), got {band}.", nameof(values));
        }

        return new Lab02Parameters(
            (Lab02Distribution)Whole(values, Lab02.DistributionId),
            values[Lab02.MuId],
            values[Lab02.SigmaId],
            values[Lab02.AId],
            values[Lab02.BId],
            values[Lab02.ExponentialRateId],
            values[Lab02.PoissonRateId],
            Whole(values, Lab02.TrialsId),
            values[Lab02.ProbabilityId],
            values[Lab02.CauchyLocationId],
            values[Lab02.CauchyScaleId],
            Whole(values, Lab02.ObservationsId),
            Whole(values, Lab02.SequencesId),
            (Lab02XAxis)Whole(values, Lab02.XAxisId),
            band == BandOn);
    }

    /// <summary>These parameters as <see cref="ParameterValues"/> of <see cref="Lab02.Definition"/>.</summary>
    public ParameterValues ToValues() =>
        Lab02.Definition.Defaults()
            .With(Lab02.DistributionId, (int)Distribution)
            .With(Lab02.MuId, Mu)
            .With(Lab02.SigmaId, Sigma)
            .With(Lab02.AId, A)
            .With(Lab02.BId, B)
            .With(Lab02.ExponentialRateId, ExponentialRate)
            .With(Lab02.PoissonRateId, PoissonRate)
            .With(Lab02.TrialsId, Trials)
            .With(Lab02.ProbabilityId, Probability)
            .With(Lab02.CauchyLocationId, CauchyLocation)
            .With(Lab02.CauchyScaleId, CauchyScale)
            .With(Lab02.ObservationsId, Observations)
            .With(Lab02.SequencesId, Sequences)
            .With(Lab02.XAxisId, (int)XAxis)
            .With(Lab02.BandId, ShowBand ? BandOn : BandOff);

    private static int Whole(ParameterValues values, string id)
    {
        var value = values[id];
        if (!double.IsFinite(value) || Math.Floor(value) != value || value < int.MinValue || value > int.MaxValue)
        {
            throw new ArgumentException(
                $"LAB02 parameter '{id}' must be a whole number within the int range, got {value}.", nameof(values));
        }

        return (int)value;
    }
}
