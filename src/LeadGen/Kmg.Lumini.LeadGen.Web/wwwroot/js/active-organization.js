// Reloads this tab when another tab of the same browser switched the organization. Tabs share one
// session, so after a switch the service already stands this tab in the new organization; a
// reload is what makes the screen say so too. The browser raises 'storage' only in the tabs that
// did not write, so the tab that switched is not reloaded twice. Imported by the layout.
// The key is LeadGen's own, equal to LocalStorageActiveOrganizationBroadcast.Key: should the two
// applications ever share an origin, a Platform switch is not this session's and must not reload it.

const key = 'lumini.leadgen.activeOrganization';

export function reloadOnSwitch() {
    const onStorage = (event) => {
        if (event.key === key && event.newValue) {
            window.location.reload();
        }
    };

    window.addEventListener('storage', onStorage);

    return {
        dispose() {
            window.removeEventListener('storage', onStorage);
        }
    };
}
