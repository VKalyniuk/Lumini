namespace Kmg.Lumini.Quant.LabEngine.Parameters;

/// <summary>What a <see cref="TryThis"/> experiment does to progress.</summary>
public enum ProgressDirective
{
    /// <summary>Progress is kept, clamped to the new size.</summary>
    Keep,

    /// <summary>Progress is set to the new size: the experiment opens completed.</summary>
    End,
}
