namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>LAB13's bivariate family; the value is the choice index of the <c>family</c> parameter.</summary>
public enum Lab13Family
{
    /// <summary><c>normal</c>, index 0: the bivariate normal pair.</summary>
    Normal = 0,

    /// <summary><c>student-t</c>, index 1: the normal pair over a chi-squared 3 scale.</summary>
    StudentT = 1,

    /// <summary><c>mixture</c>, index 2: an independent normal pair with a unit-spread cluster.</summary>
    Mixture = 2,

    /// <summary><c>parabola</c>, index 3: y a noisy parabola of x, theory correlation 0.</summary>
    Parabola = 3,
}
