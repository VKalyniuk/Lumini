// Keeps Tab inside an open dialog and gives focus back to where it was when the dialog closes.
// Blazor can do neither on its own: it cannot read document.activeElement, and it cannot list an
// element's focusable descendants. Imported by Components/Dialog.razor, never by a <script> tag.

const focusable = [
    'a[href]',
    'button:not([disabled])',
    'input:not([disabled])',
    'select:not([disabled])',
    'textarea:not([disabled])',
    '[tabindex]:not([tabindex="-1"])'
].join(',');

// Called synchronously as the dialog opens, before its content renders and can take focus, so
// what it remembers is the element that opened it.
export function begin() {
    const opener = document.activeElement;
    let onKeyDown = null;

    return {
        trap(panel) {
            onKeyDown = (event) => {
                if (event.key !== 'Tab') {
                    return;
                }

                const items = [...panel.querySelectorAll(focusable)]
                    .filter((element) => element.getClientRects().length > 0);

                if (items.length === 0) {
                    event.preventDefault();
                    panel.focus();
                    return;
                }

                const first = items[0];
                const last = items[items.length - 1];
                const inside = panel.contains(document.activeElement);

                if (event.shiftKey && (!inside || document.activeElement === first || document.activeElement === panel)) {
                    event.preventDefault();
                    last.focus();
                } else if (!event.shiftKey && (!inside || document.activeElement === last)) {
                    event.preventDefault();
                    first.focus();
                }
            };

            document.addEventListener('keydown', onKeyDown, true);

            if (!panel.contains(document.activeElement)) {
                panel.focus();
            }
        },

        end() {
            if (onKeyDown) {
                document.removeEventListener('keydown', onKeyDown, true);
                onKeyDown = null;
            }

            if (opener instanceof HTMLElement && opener.isConnected) {
                opener.focus();
            }
        }
    };
}
