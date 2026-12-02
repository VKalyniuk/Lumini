namespace Kmg.Lumini.Quant.LabEngine.Parameters;

/// <summary>
/// How a parameter change acts on a run (ENG-11): a model change re-transforms the same base
/// uniforms, a size change is prefix-stable, a structure change keeps progress, a view change
/// draws nothing new.
/// </summary>
public enum ParameterClass
{
    /// <summary>A parameter of the model the observations are transformed by.</summary>
    Model,

    /// <summary>The sample size.</summary>
    Size,

    /// <summary>A parameter that changes the run's structure, such as the distribution.</summary>
    Structure,

    /// <summary>A parameter of the presentation only.</summary>
    View,
}
