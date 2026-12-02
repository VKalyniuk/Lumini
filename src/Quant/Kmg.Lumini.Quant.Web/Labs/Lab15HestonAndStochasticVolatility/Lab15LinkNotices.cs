using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The notices a LAB15 link opens with (spec Q-069, *The per-lab contract*; ENG-42), as
/// <see cref="Lab12LinkNotices"/>: the version notice first when the link names another engine
/// version, then one notice naming every rejected key by its LAB15 label, in
/// <see cref="LinkParseResult.RejectedKeys"/> order. Every LAB15 key belongs to one parameter; a key
/// not on the Smile panel - <c>tab</c>, <c>kstar</c>, <c>paths</c>, <c>steps</c> - names its
/// <see cref="Lab15Text.ParameterLabel"/> (DEC-564); <c>s</c>, <c>t</c> and <c>v</c> name "Seed",
/// "Progress" and "Engine version". LAB15 has no product limit, so no valid value is ever dropped.
/// </summary>
public static class Lab15LinkNotices
{
    /// <summary>The notices for <paramref name="link"/> in <paramref name="text"/>'s language, version first; empty for a clean link.</summary>
    public static IReadOnlyList<LabNotice> For(LinkParseResult link, LabText text, Lab15Text lab15)
    {
        ArgumentNullException.ThrowIfNull(link);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(lab15);
        var notices = new List<LabNotice>(2);

        if (link.EngineVersionDiffers && link.LinkEngineVersion is { } linkVersion)
        {
            notices.Add(new LabNotice(
                LabNoticeKind.Version, text.VersionNotice(linkVersion, EngineVersion.Current)));
        }

        if (link.RejectedKeys.Count > 0)
        {
            var labels = link.RejectedKeys.Select(key => LabNotice.SharedKeyLabel(key, text) ?? lab15.RejectedKeyLabel(key, ParameterIdForKey(key)));
            notices.Add(new LabNotice(LabNoticeKind.Rejected, text.RejectedNotice(labels)));
        }

        return notices;
    }

    /// <summary>
    /// The id of the LAB15 parameter that URL key <paramref name="key"/> stands for, else null
    /// (<c>s</c>, <c>t</c>, <c>v</c> and unknown keys). LAB15 shares no key between parameters.
    /// </summary>
    public static string? ParameterIdForKey(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return Lab15.Definition.Parameters
            .FirstOrDefault(parameter => string.Equals(parameter.Key, key, StringComparison.Ordinal))?.Id;
    }
}
