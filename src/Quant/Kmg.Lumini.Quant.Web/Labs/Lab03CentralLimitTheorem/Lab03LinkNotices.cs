using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The notices a LAB03 link opens with (spec Q-014, Contracts; ENG-42), as <see cref="Lab02LinkNotices"/>:
/// the version notice first when the link names another engine version, then one notice naming
/// every rejected key by its LAB03 panel label, in <see cref="LinkParseResult.RejectedKeys"/>
/// order. A key shared by several parameters (<c>lambda</c>) names the parameter that applies
/// under the parsed values, so it follows the source; <c>s</c>, <c>t</c> and <c>v</c> name
/// "Seed", "Progress" and "Engine version". A <c>reps</c> over the product limit (DEC-59) is a
/// rejected key and names "Replicates R".
/// </summary>
public static class Lab03LinkNotices
{
    /// <summary>The notices for <paramref name="link"/> in <paramref name="text"/>'s language, version first; empty for a clean link.</summary>
    public static IReadOnlyList<LabNotice> For(LinkParseResult link, LabText text, Lab03Text lab03)
    {
        ArgumentNullException.ThrowIfNull(link);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(lab03);
        var notices = new List<LabNotice>(2);

        if (link.EngineVersionDiffers && link.LinkEngineVersion is { } linkVersion)
        {
            notices.Add(new LabNotice(
                LabNoticeKind.Version, text.VersionNotice(linkVersion, EngineVersion.Current)));
        }

        if (link.RejectedKeys.Count > 0)
        {
            var labels = link.RejectedKeys
                .Select(key => LabNotice.SharedKeyLabel(key, text) ?? lab03.RejectedKeyLabel(key, ParameterIdForKey(key, link.Values)));
            notices.Add(new LabNotice(LabNoticeKind.Rejected, text.RejectedNotice(labels)));
        }

        return notices;
    }

    /// <summary>
    /// The id of the LAB03 parameter that URL key <paramref name="key"/> stands for under
    /// <paramref name="values"/>: the applying parameter with that key, else the first with it,
    /// else null (<c>s</c>, <c>t</c>, <c>v</c> and unknown keys).
    /// </summary>
    public static string? ParameterIdForKey(string key, ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(values);

        string? first = null;
        foreach (var parameter in Lab03.Definition.Parameters)
        {
            if (!string.Equals(parameter.Key, key, StringComparison.Ordinal))
            {
                continue;
            }

            if (Lab03.Definition.Applies(parameter.Id, values))
            {
                return parameter.Id;
            }

            first ??= parameter.Id;
        }

        return first;
    }
}
