namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// The About page's copy (spec Q-007, DEC-34): what Quant is, the roadmap and the credits. The
/// roadmap has no release numbers or dates (O-04 is open); ownership, contact and the legal
/// notice wait for O-11. The class is English; a translation is a subclass that overrides every
/// virtual member (spec Q-059, R11); the video title and the references are the same in every
/// language.
/// </summary>
public class AboutText
{
    /// <summary>The page's document title.</summary>
    public virtual string Title => "About - Quant";

    /// <summary>The page's meta description.</summary>
    public virtual string Description =>
        "What Quant is, what is available now, what comes next, and the papers and sources behind it.";

    /// <summary>The page's h1.</summary>
    public virtual string Heading => "About Quant";

    // What Quant is.

    /// <summary>Heading of the introduction.</summary>
    public virtual string WhatQuantIsHeading => "What Quant is";

    /// <summary>The introduction.</summary>
    public virtual string WhatQuantIs =>
        "Quant is a place to learn the mathematics behind chance and markets by playing with it. Each lab takes one "
        + "idea - a distribution, an average, a random walk, an option price - and turns it into a model you can "
        + "change and run. You see what the theory predicts next to what a random sample actually does, and you "
        + "can share any state with a link. Quant is for curious learners, students, developers and analysts, and "
        + "for teachers who want to show an idea in class. Every lab is free and needs no account.";

    // Roadmap.

    /// <summary>The roadmap section's anchor, linked as <c>/about#roadmap</c>.</summary>
    public const string RoadmapId = "roadmap";

    /// <summary>Heading of the roadmap.</summary>
    public virtual string RoadmapHeading => "Roadmap";

    /// <summary>The label of what is built; the built labs follow, by their catalogue title.</summary>
    public virtual string NowLabel => "Available now";

    /// <summary>The label of the next stage.</summary>
    public virtual string NextLabel => "Next";

    /// <summary>
    /// The next stage, the last one (spec Q-040, rule 5; DEC-239): Carr-Madan is available now, so
    /// the Portfolio Lab is next and there is no stage after it.
    /// </summary>
    public virtual string Next => "a Portfolio Lab for exploring long-term portfolios.";

    // Credits and references.

    /// <summary>Heading of the credits.</summary>
    public virtual string CreditsHeading => "Credits and references";

    /// <summary>The text before the video's title.</summary>
    public virtual string VideoLead => "The finance labs follow Roman Paolucci's video";

    /// <summary>The video's title, the link's text.</summary>
    public const string VideoTitle = "The 5 papers that built modern quant finance";

    /// <summary>
    /// The video's address: an ordinary link that leaves the site, never an embed (an embed would
    /// load third-party script, CLAUDE.md).
    /// </summary>
    public const string VideoUrl = "https://www.youtube.com/watch?v=ZwS1gMGegrM";

    /// <summary>The finance papers, in citation form.</summary>
    public static IReadOnlyList<string> References { get; } =
    [
        "L. Bachelier, \"Théorie de la spéculation\", Annales scientifiques de l'École Normale Supérieure, 1900.",
        "W. F. Sharpe, \"Capital asset prices: A theory of market equilibrium under conditions of risk\", Journal of "
            + "Finance 19(3), 1964.",
        "F. Black, M. Scholes, \"The pricing of options and corporate liabilities\", Journal of Political Economy "
            + "81(3), 1973.",
        "B. Dupire, \"Pricing with a smile\", Risk 7(1), 1994.",
        "P. Carr, D. B. Madan, \"Option valuation using the fast Fourier transform\", Journal of Computational "
            + "Finance 2(4), 1999.",
    ];

    /// <summary>The text before the link to Methodology (<see cref="SiteText.Methodology"/>).</summary>
    public virtual string MethodologyLead => "How the simulations work, with their own references: see";
}
