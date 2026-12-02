namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// The strings the whole site shares (spec Q-007, top bar and footer, DEC-35): the link labels,
/// the Display dropdown's labels, the footer line, and the roadmap line under the home page and
/// the catalogue. A page's own strings are in its own class (<see cref="CatalogueText"/>, ...);
/// the shell's paths are in <see cref="SitePaths"/>. The class is English; a translation is a
/// subclass that overrides every virtual member (spec Q-059, R11).
/// </summary>
public class SiteText
{
    /// <summary>The product name, also the logo's text.</summary>
    public const string Name = "Quant";

    /// <summary>The separator between items of one line, for example the footer nav and a card's meta line.</summary>
    public const string Separator = " · ";

    // Link labels of the top bar and the footer.

    /// <summary>The Labs menu's button, and the footer's link to the catalogue.</summary>
    public virtual string Labs => "Labs";

    /// <summary>The Labs menu's first item, the link to the catalogue.</summary>
    public virtual string AllLabs => "All labs";

    /// <summary>The link to the methodology page.</summary>
    public virtual string Methodology => "Methodology";

    /// <summary>The link to the about page.</summary>
    public virtual string About => "About";

    /// <summary>The muted line of the footer.</summary>
    public virtual string FooterLine => "Every lab runs in your browser. Same link, same numbers.";

    /// <summary>The line after the home page's "Start here" and the catalogue's last group, linking to <see cref="SitePaths.RoadmapPath"/>.</summary>
    public virtual string RoadmapLine => "More labs are on the way - see the roadmap.";

    /// <summary>The footer nav's accessible name.</summary>
    public virtual string FooterNav => "Footer";

    // The Display dropdown (spec Q-057): its button, its two sections and their choices.

    /// <summary>The Display button.</summary>
    public virtual string Display => "Display";

    /// <summary>The theme section's label.</summary>
    public virtual string Theme => "Theme";

    /// <summary>The theme choice that follows the system.</summary>
    public virtual string ThemeSystem => "System";

    /// <summary>The light theme choice.</summary>
    public virtual string ThemeLight => "Light";

    /// <summary>The dark theme choice.</summary>
    public virtual string ThemeDark => "Dark";

    /// <summary>The motion section's label.</summary>
    public virtual string Motion => "Motion";

    /// <summary>The motion choice that follows the system.</summary>
    public virtual string MotionSystem => "System";

    /// <summary>The reduced motion choice.</summary>
    public virtual string MotionReduced => "Reduced";

    /// <summary>The full motion choice.</summary>
    public virtual string MotionFull => "Full";

    // The language switcher (spec Q-059, R15, R17).

    /// <summary>The switcher's accessible name before the current language's endonym: "Language: English".</summary>
    public virtual string Language => "Language";

    /// <summary>The tag after a link to a page offered in English only.</summary>
    public virtual string EnglishTag => "English";
}
