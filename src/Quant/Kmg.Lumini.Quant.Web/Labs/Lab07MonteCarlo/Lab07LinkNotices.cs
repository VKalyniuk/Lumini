using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The notices a LAB07 link opens with (spec Q-024, *Plain C# types*; ENG-42), as
/// <see cref="Lab05LinkNotices"/>: the version notice first when the link names another engine
/// version, then one notice naming every rejected key by its LAB07 panel label, in
/// <see cref="LinkParseResult.RejectedKeys"/> order. Every LAB07 key belongs to one parameter;
/// <c>s</c>, <c>t</c> and <c>v</c> name "Seed", "Progress" and "Engine version". A size over the
/// product limit <c>N x R</c> (DEC-59, R5) is dropped as a rejected key and names "Replicates R"
/// (or "Points N", which no LAB07 link can drop at the default <c>reps</c> 5: Q-024 *Open
/// questions* 16).
/// </summary>
public static class Lab07LinkNotices
{
    /// <summary>The notices for <paramref name="link"/> in <paramref name="text"/>'s language, version first; empty for a clean link.</summary>
    public static IReadOnlyList<LabNotice> For(LinkParseResult link, LabText text, Lab07Text lab07)
    {
        ArgumentNullException.ThrowIfNull(link);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(lab07);
        var notices = new List<LabNotice>(2);

        if (link.EngineVersionDiffers && link.LinkEngineVersion is { } linkVersion)
        {
            notices.Add(new LabNotice(
                LabNoticeKind.Version, text.VersionNotice(linkVersion, EngineVersion.Current)));
        }

        if (link.RejectedKeys.Count > 0)
        {
            var labels = link.RejectedKeys.Select(key => LabNotice.SharedKeyLabel(key, text) ?? lab07.RejectedKeyLabel(key, ParameterIdForKey(key)));
            notices.Add(new LabNotice(LabNoticeKind.Rejected, text.RejectedNotice(labels)));
        }

        return notices;
    }

    /// <summary>
    /// The id of the LAB07 parameter that URL key <paramref name="key"/> stands for, else null
    /// (<c>s</c>, <c>t</c>, <c>v</c> and unknown keys). LAB07 shares no key between parameters.
    /// </summary>
    public static string? ParameterIdForKey(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return Lab07.Definition.Parameters
            .FirstOrDefault(parameter => string.Equals(parameter.Key, key, StringComparison.Ordinal))?.Id;
    }
}
