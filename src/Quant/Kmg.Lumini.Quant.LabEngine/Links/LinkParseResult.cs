using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Links;

/// <summary>
/// What <see cref="LabLink.Parse"/> read from a lab link (ENG-42): valid values, a seed and a
/// progress the caller still clamps to the size (ENG-13), the keys whose values were rejected in
/// the order they appear in the query, whether the link names another engine version, and that
/// version: the parsed <c>v</c> when it is present, digits only and fits an <c>int</c>; null when
/// <c>v</c> is absent or rejected.
/// </summary>
public sealed record LinkParseResult(
    ParameterValues Values,
    Seed Seed,
    int Progress,
    IReadOnlyList<string> RejectedKeys,
    bool EngineVersionDiffers,
    int? LinkEngineVersion);
