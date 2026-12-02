// The theme switcher (DS-01, DS-02): System, Light or Dark, default System. The choice is
// stored in localStorage on this device - never a cookie - and the theme is the data-theme
// attribute on <html>, which the tokens in app.css follow.
//
// The inline boot script in App.razor applies the stored theme before first paint; this module
// wires the switcher buttons, follows the OS for System, and re-applies the theme after
// Blazor's enhanced navigation, which patches the document against server HTML that carries no
// theme attribute. Keep the storage key and the resolution in step with the boot script.

const storageKey = "quant-theme";
const choices = ["system", "light", "dark"];
const systemDark = window.matchMedia("(prefers-color-scheme: dark)");

function readChoice() {
    try {
        const stored = window.localStorage.getItem(storageKey);
        return choices.includes(stored) ? stored : "system";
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
    const theme = choice === "system" ? (systemDark.matches ? "dark" : "light") : choice;
    document.documentElement.setAttribute("data-theme", theme);

    for (const button of document.querySelectorAll("[data-theme-choice]")) {
        button.setAttribute("aria-pressed", String(button.dataset.themeChoice === choice));
    }
}

let current = readChoice();

document.addEventListener("click", (event) => {
    const button = event.target instanceof Element ? event.target.closest("[data-theme-choice]") : null;
    if (!button || !choices.includes(button.dataset.themeChoice)) {
        return;
    }

    current = button.dataset.themeChoice;
    writeChoice(current);
    apply(current);
});

systemDark.addEventListener("change", () => {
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

function applyAfterEnhancedLoad() {
    apply(current);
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
