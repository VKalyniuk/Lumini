namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// Whether a lab shortcut applies (spec Q-006, Shortcuts; DEC-27 as refined by DEC-31): Space
/// play/pause, ArrowRight step, Home restart, End run to end - never with Ctrl, Alt or Meta held,
/// never on a repeated Space, and not where the focused element uses the key itself.
/// <para>
/// <b>Key</b> - what the JS module passes: zero or more prefixes <c>Ctrl+</c>, <c>Alt+</c>,
/// <c>Meta+</c> (a held modifier) and <c>Repeat+</c> (<c>KeyboardEvent.repeat</c>), in any order,
/// then the key: <c>Space</c> (for <c>KeyboardEvent.key</c> " "), <c>ArrowRight</c>,
/// <c>Home</c> or <c>End</c>. Shift is not passed and does not matter. Example: <c>Repeat+Space</c>.
/// </para>
/// <para>
/// <b>Focus kind</b> - the focused element (<c>document.activeElement</c>) as
/// <c>tag|type|role</c>, each part lowercase and empty when absent: the tag name, the
/// <c>type</c> attribute (inputs and buttons), and the <c>role</c> attribute. An element with
/// <c>contenteditable</c> and no role passes role <c>textbox</c>. Nothing focused is the body:
/// <c>body||</c>. Examples: <c>button|button|</c>, <c>input|range|</c>, <c>input|text|</c>,
/// <c>select||</c>, <c>div||radiogroup</c>, <c>a||</c>. A segmented control is marked with role
/// <c>radiogroup</c> and its options with role <c>radio</c>, so ArrowRight stays theirs. A lab's
/// tab strip is marked with role <c>tablist</c> and its tabs (links) with role <c>tab</c>
/// (<c>a||tab</c>, spec Q-042, rule 3).
/// </para>
/// Exclusions by focus: Space on a button, checkbox, radio or segmented-control option (a radio
/// selects with Space, DEC-27), link, tab or tab list, text field, select, or role
/// menu/menuitem/listbox; ArrowRight on a slider (the scrubber included), a radio group or
/// segmented control, a tab or tab list, a select/listbox/menu/menuitem, a text field; Home/End on
/// a text field, a slider, a tab or tab list, a select/listbox/menu. So after clicking Play,
/// ArrowRight steps.
/// </summary>
public static class ShortcutPolicy
{
    /// <summary>The play/pause key.</summary>
    public const string Space = "Space";

    /// <summary>The step key.</summary>
    public const string ArrowRight = "ArrowRight";

    /// <summary>The restart key.</summary>
    public const string Home = "Home";

    /// <summary>The run-to-end key.</summary>
    public const string End = "End";

    // Input types that are not text fields.
    private static readonly HashSet<string> NonTextInputTypes = new(StringComparer.Ordinal)
    {
        "button", "submit", "reset", "image", "checkbox", "radio", "range", "color", "file", "hidden",
    };

    /// <summary>Whether <paramref name="key"/> (see the key format above) is a shortcut while <paramref name="focusKind"/> has focus.</summary>
    public static bool Applies(string key, string focusKind)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(focusKind);

        var repeat = false;
        var name = key;
        while (true)
        {
            if (name.StartsWith("Ctrl+", StringComparison.Ordinal)
                || name.StartsWith("Alt+", StringComparison.Ordinal)
                || name.StartsWith("Meta+", StringComparison.Ordinal))
            {
                return false;
            }

            if (name.StartsWith("Repeat+", StringComparison.Ordinal))
            {
                repeat = true;
                name = name["Repeat+".Length..];
                continue;
            }

            break;
        }

        var focus = Focus.Parse(focusKind);
        return name switch
        {
            Space => !repeat
                && !(focus.IsButton || focus.IsCheckbox || focus.IsRadio || focus.IsLink || focus.IsTab || focus.IsTextField
                     || focus.IsSelect || focus.IsMenu || focus.IsMenuItem || focus.IsListbox),
            ArrowRight => !(focus.IsSlider || focus.IsRadio || focus.IsTab || focus.IsSelect || focus.IsListbox
                            || focus.IsMenu || focus.IsMenuItem || focus.IsTextField),
            Home or End => !(focus.IsTextField || focus.IsSlider || focus.IsTab || focus.IsSelect || focus.IsListbox
                             || focus.IsMenu || focus.IsMenuItem),
            _ => false,
        };
    }

    private readonly record struct Focus(string Tag, string Type, string Role)
    {
        public static Focus Parse(string focusKind)
        {
            var parts = focusKind.Split('|');
            string Part(int i) => i < parts.Length ? parts[i].Trim().ToLowerInvariant() : string.Empty;
            return new Focus(Part(0), Part(1), Part(2));
        }

        private bool IsInput => Tag == "input";

        public bool IsButton =>
            Role == "button"
            || (Role.Length == 0 && (Tag == "button" || (IsInput && Type is "button" or "submit" or "reset" or "image")));

        public bool IsCheckbox => Role is "checkbox" or "switch" || (Role.Length == 0 && IsInput && Type == "checkbox");

        public bool IsLink => Role == "link" || (Role.Length == 0 && Tag == "a");

        public bool IsTextField =>
            Role is "textbox" or "searchbox"
            || (Role.Length == 0 && (Tag == "textarea" || (IsInput && !NonTextInputTypes.Contains(Type))));

        public bool IsSelect => Role == "combobox" || (Role.Length == 0 && Tag == "select");

        public bool IsSlider => Role == "slider" || (Role.Length == 0 && IsInput && Type == "range");

        public bool IsRadio => Role is "radio" or "radiogroup" || (Role.Length == 0 && IsInput && Type == "radio");

        public bool IsTab => Role is "tab" or "tablist";

        public bool IsListbox => Role is "listbox" or "option";

        public bool IsMenu => Role is "menu" or "menubar";

        public bool IsMenuItem => Role is "menuitem" or "menuitemcheckbox" or "menuitemradio";
    }
}
