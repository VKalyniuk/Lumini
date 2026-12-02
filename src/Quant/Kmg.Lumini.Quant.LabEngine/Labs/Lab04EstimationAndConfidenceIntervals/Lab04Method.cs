namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>LAB04's interval method; the value is the choice index of the <c>method</c> parameter.</summary>
public enum Lab04Method
{
    /// <summary><c>t</c>, index 0: the Student t interval, with the quantile of <c>t_{n-1}</c>.</summary>
    StudentT = 0,

    /// <summary><c>z</c>, index 1: the naive z interval, the normal quantile with the sample standard deviation.</summary>
    NaiveZ = 1,
}
