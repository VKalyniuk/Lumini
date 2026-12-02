// Stops the browser's own action - scrolling - for the keys a tree or a list uses to move its
// cursor, and for no other key: Tab, Enter and Esc keep theirs. Blazor's @onkeydown:preventDefault
// cannot be set per key, which is why this is script. The Blazor handler still receives the event.
// Imported by the components that use it, never by a <script> tag.

const navigationKeys = new Set(['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'Home', 'End']);

export function preventNavigationKeys(element) {
    const onKeyDown = (event) => {
        if (navigationKeys.has(event.key)) {
            event.preventDefault();
        }
    };

    element.addEventListener('keydown', onKeyDown);

    return {
        dispose() {
            element.removeEventListener('keydown', onKeyDown);
        }
    };
}
