// The motion switcher (A11Y-03): System, Reduced or Full, default System. The choice is stored
// in localStorage on this device - never a cookie - and the motion is the data-motion attribute
// on <html> ("reduce" or "full"), which the motion tokens and the reduce-motion variant in
// app.css follow, and which the lab's chart module reads.
//
// The inline boot script in App.razor applies the stored motion before first paint; this
// module wires the switcher buttons, follows the OS for System, and re-applies the motion after
// Blazor's enhanced navigation, which patches the document against server HTML that carries no
// motion attribute. Keep the storage key and the resolution in step with the boot script.

const storageKey = "quant-motion";
const choices = ["system", "reduce", "full"];
const systemReduce = window.matchMedia("(prefers-reduced-motion: reduce)");

function readChoice() {
    try {
        const stored = window.localStorage.getItem(storageKey);
        return stored === "reduce" || stored === "full" ? stored : "system";
    } catch {
        return "system";
    }
}

function writeChoice(choice) {
    try {
        if (choice === "system") {
            window.localStorage.removeItem(storageKey);
        } else {
            window.localStorage.setItem(storageKey, choice);
        }
    } catch {
        // Storage refused (private mode, blocked site data): the choice holds for this page.
    }
}

function apply(choice) {
    const motion = choice === "system" ? (systemReduce.matches ? "reduce" : "full") : choice;
    document.documentElement.setAttribute("data-motion", motion);

    for (const button of document.querySelectorAll("[data-motion-choice]")) {
        button.setAttribute("aria-pressed", String(button.dataset.motionChoice === choice));
    }
}

let current = readChoice();

document.addEventListener("click", (event) => {
    const button = event.target instanceof Element ? event.target.closest("[data-motion-choice]") : null;
    if (!button || !choices.includes(button.dataset.motionChoice)) {
        return;
    }

    current = button.dataset.motionChoice;
    writeChoice(current);
    apply(current);
});

systemReduce.addEventListener("change", () => {
    if (current === "system") {
        apply(current);
    }
});

// Another tab changed the choice.
window.addEventListener("storage", (event) => {
    if (event.key === storageKey || event.key === null) {
        current = readChoice();
        apply(current);
    }
});

// A link picked in a popover (the Labs menu) closes the popover before the navigation starts.
// Closed later - by the DOM patch or below - the popover hands focus back to its button
// during the navigation, and FocusOnNavigate, which yields to any focus change made while a
// navigation is under way, then leaves focus there instead of on the new page's h1. The
// capture phase runs this ahead of Blazor's own click handler on the document. A modified or
// non-primary click opens elsewhere, so the menu stays open for it; Escape is untouched.
document.addEventListener("click", (event) => {
    if (event.defaultPrevented || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) {
        return;
    }

    const link = event.target instanceof Element ? event.target.closest("a[href]") : null;
    const popover = link?.closest("[popover]");
    if (popover?.matches(":popover-open")) {
        popover.hidePopover();
    }
}, true);

function applyAfterEnhancedLoad() {
    apply(current);

    // The top bar's popovers (Labs, Display) survive the DOM patch open: close them.
    document.querySelectorAll(":popover-open").forEach((popover) => popover.hidePopover());
}

// blazor.web.js loads before this module, so Blazor is normally present; if not, wait for it.
if (window.Blazor) {
    window.Blazor.addEventListener("enhancedload", applyAfterEnhancedLoad);
} else {
    document.addEventListener("DOMContentLoaded", () => {
        window.Blazor?.addEventListener("enhancedload", applyAfterEnhancedLoad);
    });
}

apply(current);
