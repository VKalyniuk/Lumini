using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// The home page's strings (spec Q-007, Home; DEC-32), verbatim: the title and description, the
/// headline, the pitch, the calls to action, the "Start here" heading, and the live hero's
/// button labels, link and text alternative. Strings the whole site shares are in
/// <see cref="SiteText"/>. The class is English; a translation is a subclass that overrides every
/// virtual member (spec Q-059, R11).
/// </summary>
public class HomeText
{
    /// <summary>The <c>/</c> document title.</summary>
    public virtual string Title => "Quant - interactive labs for probability, statistics and quant finance";

    /// <summary>The <c>/</c> meta description.</summary>
    public virtual string Description =>
        "Interactive labs for probability, statistics and quantitative finance. Change a parameter, watch the model "
        + "respond, and share any state with a link.";

    /// <summary>The h1.</summary>
    public virtual string Headline => "See probability happen.";

    /// <summary>The pitch under the headline.</summary>
    public virtual string Pitch =>
        "Quant is a set of interactive labs for probability, statistics and quantitative finance. Drag a parameter and "
        + "the model reshapes in front of you; press play and watch a sample build up, one random draw at a time. Every "
        + "lab is free, runs in your browser, and gives you a link that reproduces exactly what you see.";

    /// <summary>The primary call to action, to the hero's lab.</summary>
    public virtual string PrimaryAction => "Start with Distributions";

    /// <summary>The secondary call to action, to the catalogue.</summary>
    public virtual string SecondaryAction => "Browse all labs";

    /// <summary>The h2 over the featured labs' cards.</summary>
    public virtual string StartHereHeading => "Start here";

    /// <summary>The hero's button while it plays or holds before playing.</summary>
    public virtual string PauseAnimation => "Pause animation";

    /// <summary>The hero's button at rest short of the end, or on a still that has not played.</summary>
    public virtual string PlayAnimation => "Play animation";

    /// <summary>The hero's button once it played to the end.</summary>
    public virtual string ReplayAnimation => "Replay animation";

    /// <summary>The hero's link to the lab in the shown state; an arrow follows it, hidden from assistive technology.</summary>
    public virtual string OpenInLab => "Open this in the lab";

    /// <summary>The hero's text alternative, the number grouped as the labs group it (U+202F). Not a live region.</summary>
    public virtual string HeroAlternative =>
        "Animated example: 5 000 random draws from a Normal distribution fill a histogram that settles onto the bell curve.";

    /// <summary>The label of the hero's button for <paramref name="control"/>.</summary>
    public string HeroControlLabel(HeroControl control) => control switch
    {
        HeroControl.Pause => PauseAnimation,
        HeroControl.Replay => ReplayAnimation,
        _ => PlayAnimation,
    };
}
