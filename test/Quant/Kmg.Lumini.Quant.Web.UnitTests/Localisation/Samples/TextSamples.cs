using System.Reflection;

namespace Kmg.Lumini.Quant.Web.UnitTests.Localisation.Samples;

/// <summary>One parameter's sample arguments: every value the gate passes for it.</summary>
/// <param name="Method">The virtual method's name.</param>
/// <param name="Parameter">The parameter's name.</param>
/// <param name="Values">The arguments, at least one; null is a value.</param>
public sealed record TextSample(string Method, string Parameter, IReadOnlyList<object?> Values);

/// <summary>
/// The sample arguments of one text class's virtual methods (spec Q-060, R12): an entry for every
/// parameter of every virtual method with arguments, keyed by (class, method, parameter). Each text
/// class has its own file, so a conversion adds a file and never edits a shared one;
/// <c>QuantTextTests.Translation_EveryVirtualMethod_RendersEveryArgument</c> finds them by reflection.
/// </summary>
public abstract class TextSamples
{
    /// <summary>Every samples class in this assembly, one per text class.</summary>
    public static IReadOnlyList<TextSamples> All { get; } =
    [
        .. typeof(TextSamples).Assembly.GetTypes()
            .Where(type => type.IsSubclassOf(typeof(TextSamples)) && !type.IsAbstract)
            .Select(type => (TextSamples)Activator.CreateInstance(type, nonPublic: true)!),
    ];

    /// <summary>The English text class the samples are for.</summary>
    public abstract Type Text { get; }

    /// <summary>The samples, one entry per (method, parameter).</summary>
    public abstract IReadOnlyList<TextSample> Samples { get; }

    /// <summary>The samples of <paramref name="parameter"/> of <paramref name="method"/>; null when none is written.</summary>
    public IReadOnlyList<object?>? For(MethodInfo method, ParameterInfo parameter) =>
        Samples.SingleOrDefault(sample => sample.Method == method.Name && sample.Parameter == parameter.Name)?.Values;
}
