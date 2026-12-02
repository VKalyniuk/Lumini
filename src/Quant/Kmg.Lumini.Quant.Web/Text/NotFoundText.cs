namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// The not-found page's strings (spec Q-059, R10, R12): its heading and the link to the home
/// page. The class is English; a translation is a subclass that overrides every virtual member
/// (spec Q-059, R11).
/// </summary>
public class NotFoundText
{
    /// <summary>The page's h1.</summary>
    public virtual string Heading => "Page not found";

    /// <summary>The link to the home page.</summary>
    public virtual string HomeLink => "Go to the home page";
}
