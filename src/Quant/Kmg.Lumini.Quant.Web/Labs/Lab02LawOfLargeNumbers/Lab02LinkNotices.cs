using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The notices a LAB02 link opens with (spec Q-011, Link; ENG-42), as <see cref="Lab01LinkNotices"/>:
/// the version notice first when the link names another engine version, then one notice naming
/// every rejected key by its LAB02 panel label, in <see cref="LinkParseResult.RejectedKeys"/>
/// order. A key shared by several parameters (<c>lambda</c>) names the parameter that applies
/// under the parsed values; <c>s</c>, <c>t</c> and <c>v</c> name "Seed", "Progress" and "Engine version".
/// </summary>
public static class Lab02LinkNotices
{
    /// <summary>The notices for <paramref name="link"/> in <paramref name="text"/>'s language, version first; empty for a clean link.</summary>
    public static IReadOnlyList<LabNotice> For(LinkParseResult link, LabText text, Lab02Text lab02)
    {
        ArgumentNullException.ThrowIfNull(link);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(lab02);
        var notices = new List<LabNotice>(2);

        if (link.EngineVersionDiffers && link.LinkEngineVersion is { } linkVersion)
        {
            notices.Add(new LabNotice(
                LabNoticeKind.Version, text.VersionNotice(linkVersion, EngineVersion.Current)));
        }

        if (link.RejectedKeys.Count > 0)
        {
            var labels = link.RejectedKeys
                .Select(key => LabNotice.SharedKeyLabel(key, text) ?? lab02.RejectedKeyLabel(key, ParameterIdForKey(key, link.Values)));
            notices.Add(new LabNotice(LabNoticeKind.Rejected, text.RejectedNotice(labels)));
        }

        return notices;
    }

    /// <summary>
    /// The id of the LAB02 parameter that URL key <paramref name="key"/> stands for under
    /// <paramref name="values"/>: the applying parameter with that key, else the first with it,
    /// else null (<c>s</c>, <c>t</c>, <c>v</c> and unknown keys).
    /// </summary>
    public static string? ParameterIdForKey(string key, ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(values);

        string? first = null;
        foreach (var parameter in Lab02.Definition.Parameters)
        {
            if (!string.Equals(parameter.Key, key, StringComparison.Ordinal))
            {
                continue;
            }

            if (Lab02.Definition.Applies(parameter.Id, values))
            {
                return parameter.Id;
            }

            first ??= parameter.Id;
        }

        return first;
    }
}
