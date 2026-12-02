using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// The per-key shortcut exclusions (spec Q-006, Shortcuts; DEC-31). Focus kinds are "tag|type|role".
public class ShortcutPolicyTests
{
    private const string Body = "body||";
    private const string Button = "button|button|";
    private const string TextField = "input|text|";
    private const string NumberField = "input|number|";
    private const string Link = "a||";
    private const string Checkbox = "input|checkbox|";
    private const string Select = "select||";
    private const string Slider = "input|range|";
    private const string Scrubber = "div||slider";
    private const string Segmented = "button|button|radio";
    private const string Listbox = "ul||listbox";
    private const string MenuItem = "button|button|menuitem";

    [Fact]
    public void Space_OnButtonOrTextFieldOrLink_IsExcluded()
    {
        foreach (var focus in new[] { Button, TextField, NumberField, Link, Checkbox, Select, Listbox, MenuItem, "textarea||" })
        {
            ShortcutPolicy.Applies("Space", focus).ShouldBeFalse(focus);
        }

        ShortcutPolicy.Applies("Space", Body).ShouldBeTrue();
        ShortcutPolicy.Applies("Space", Slider).ShouldBeTrue();
        ShortcutPolicy.Applies("Space", "div||").ShouldBeTrue();
    }

    [Fact]
    public void Space_OnRadioOrSegmented_IsExcluded()
    {
        // A radio selects with Space (DEC-27: a key the focused control uses is excluded).
        foreach (var focus in new[] { "input|radio|", Segmented, "div||radiogroup" })
        {
            ShortcutPolicy.Applies("Space", focus).ShouldBeFalse(focus);
        }
    }

    [Fact]
    public void ArrowRight_OnButton_Applies()
    {
        // After clicking Play, ArrowRight steps.
        ShortcutPolicy.Applies("ArrowRight", Button).ShouldBeTrue();
        ShortcutPolicy.Applies("ArrowRight", Body).ShouldBeTrue();
        ShortcutPolicy.Applies("ArrowRight", Link).ShouldBeTrue();
    }

    [Fact]
    public void ArrowRight_OnSliderOrSegmentedOrTextField_IsExcluded()
    {
        foreach (var focus in new[] { Slider, Scrubber, Segmented, "div||radiogroup", "input|radio|", TextField, Select, Listbox, MenuItem, "div||menu" })
        {
            ShortcutPolicy.Applies("ArrowRight", focus).ShouldBeFalse(focus);
        }
    }

    [Fact]
    public void FocusOnTab_ArrowRightHomeEndSpace_AreNotPlaybackShortcuts()
    {
        // A lab tab is a link with role tab; its strip routes the arrows, Home and End (spec Q-042, rule 3).
        foreach (var key in new[] { "Space", "ArrowRight", "Home", "End" })
        {
            foreach (var focus in new[] { "a||tab", "div||tablist" })
            {
                ShortcutPolicy.Applies(key, focus).ShouldBeFalse($"{key} on {focus}");
            }
        }
    }

    [Fact]
    public void HomeEnd_OnTextFieldSliderOrListbox_IsExcluded()
    {
        foreach (var key in new[] { "Home", "End" })
        {
            foreach (var focus in new[] { TextField, Slider, Scrubber, Listbox, Select, "div||menu", "div||textbox" })
            {
                ShortcutPolicy.Applies(key, focus).ShouldBeFalse($"{key} on {focus}");
            }

            ShortcutPolicy.Applies(key, Button).ShouldBeTrue(key);
            ShortcutPolicy.Applies(key, Body).ShouldBeTrue(key);
        }
    }

    [Fact]
    public void AnyKey_WithModifier_IsExcluded()
    {
        foreach (var key in new[] { "Space", "ArrowRight", "Home", "End" })
        {
            ShortcutPolicy.Applies(key, Body).ShouldBeTrue(key);
            ShortcutPolicy.Applies("Ctrl+" + key, Body).ShouldBeFalse(key);
            ShortcutPolicy.Applies("Alt+" + key, Body).ShouldBeFalse(key);
            ShortcutPolicy.Applies("Meta+" + key, Body).ShouldBeFalse(key);
            ShortcutPolicy.Applies("Repeat+Ctrl+" + key, Body).ShouldBeFalse(key);
        }

        ShortcutPolicy.Applies("ArrowLeft", Body).ShouldBeFalse();
        ShortcutPolicy.Applies("Enter", Body).ShouldBeFalse();
    }

    [Fact]
    public void Space_Repeated_IsExcluded()
    {
        ShortcutPolicy.Applies("Repeat+Space", Body).ShouldBeFalse();

        // Only Space ignores a repeat: holding ArrowRight keeps stepping.
        ShortcutPolicy.Applies("Repeat+ArrowRight", Body).ShouldBeTrue();
    }
}
