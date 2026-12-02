// The browser journeys of the LeadGen ui-check (spec LG-019, task 2): keyboard, dialog, dynamic
// state, layout and context-change checks of the real built client, over the runner and its
// request boundary in check.mjs and the synthetic fixtures in fixtures.mjs.
//
// Every case drives the page the way a keyboard user does (Tab, Shift+Tab, Enter, Space, Escape,
// arrow keys) wherever the case is about activation or focus; plain clicks and fills only set a
// page up. Writes are counted at the request boundary (`boundary.received`), so a request that
// was dispatched is counted whether or not its answer was gated. Assertions look at the DOM -
// focus, roles, labels, relationships, text, geometry - never at a screen reader's speech.

import { business, ORGANIZATIONS, SYNTHETIC, LONG, socialDto, failure, ok } from './fixtures.mjs';

const WRITE = Object.freeze({
    run: 'POST /api/searches',
    saveLead: 'POST /api/leads',
    updateLead: 'PUT /api/leads/([0-9a-fA-F-]{36})',
    deleteLead: 'DELETE /api/leads/([0-9a-fA-F-]{36})',
    signIn: 'POST /auth/sign-in',
    switchOrganization: 'POST /auth/active-organization',
    discover: 'POST /api/searches/([0-9a-fA-F-]{36})/results/([0-9]+)/social-discovery',
});

const GET = Object.freeze({
    allowance: 'GET /api/searches/allowance',
    searches: 'GET /api/searches',
    leads: 'GET /api/leads',
});

export const ALPHA_LEAD = '0b0c0000-0000-4000-8000-00000000a201';
const ALPHA_LEAD_LONG = '0b0c0000-0000-4000-8000-00000000a202';
const ALPHA_SEARCH = '0b0c0000-0000-4000-8000-00000000a101';
const ALPHA_SEARCH_LONG = '0b0c0000-0000-4000-8000-00000000a102';

const threeBusinesses = () => [
    business(1, { attributions: [] }),
    business(2, { name: 'Synthetic Business With A Considerably Longer Name ' + 'Wrapping '.repeat(8), attributions: [] }),
    business(3, { phone: null, websiteUrl: null, rating: null, reviewCount: null, category: null, attributions: [] }),
];

// ---------------------------------------------------------------------------------------------
// Page and focus helpers.

export async function open(env, s, route, heading) {
    await s.page.goto(`${env.origin}${route}`);
    await s.page.locator('h1', heading ? { hasText: heading } : undefined).first().waitFor();
}

// What has focus, as a plain object, and whether the browser draws a focus indicator on it.
async function active(page) {
    return page.evaluate(() => {
        const e = document.activeElement;
        if (!e || e === document.body || e === document.documentElement) return { tag: 'body', text: '', inDialog: false };
        const style = getComputedStyle(e);
        const outline = style.outlineStyle !== 'none' && parseFloat(style.outlineWidth) > 0;
        const ring = style.boxShadow !== 'none' && style.boxShadow !== '';
        const labelled = e.getAttribute('aria-label') ?? e.labels?.[0]?.innerText ?? '';
        return {
            tag: e.tagName.toLowerCase(),
            id: e.id,
            role: e.getAttribute('role'),
            type: e.type ?? null,
            text: (labelled || e.innerText || e.value || '').trim().replace(/\s+/g, ' ').slice(0, 90),
            inDialog: !!e.closest('[role="dialog"]'),
            visibleFocus: outline || ring,
            rect: e.getBoundingClientRect().toJSON(),
        };
    });
}

const describe = (a) => `${a.tag}${a.id ? `#${a.id}` : ''}${a.role ? `[role=${a.role}]` : ''} "${a.text}"`;

// Presses Tab (or Shift+Tab) until `locator` has focus; the focus indicator is checked on every
// stop of the way, because a keyboard user has to see where they are. Fails if the target is not
// reached in `max` presses: a control that Tab cannot reach is not keyboard-operable.
async function tabTo(page, locator, { max = 80, backwards = false, label } = {}) {
    const handle = await locator.first().elementHandle({ timeout: 10000 });
    const key = backwards ? 'Shift+Tab' : 'Tab';
    const stops = [];
    for (let i = 0; i < max; i++) {
        if (await page.evaluate((el) => document.activeElement === el, handle)) {
            const a = await active(page);
            if (!a.visibleFocus) throw new Error(`${label ?? describe(a)} has focus but no visible focus indicator`);
            return stops;
        }
        await page.keyboard.press(key);
        const a = await active(page);
        stops.push(describe(a));
    }
    throw new Error(`${label ?? 'the target'} was not reached by ${max} ${key} presses; stops: ${stops.slice(-6).join(' > ')}`);
}

// Every stop of `count` Tab presses must keep focus visible and (when `inside`) inside the dialog.
async function tabAround(page, count, { backwards = false, inside = false } = {}) {
    const seen = new Set();
    for (let i = 0; i < count; i++) {
        await page.keyboard.press(backwards ? 'Shift+Tab' : 'Tab');
        const a = await active(page);
        if (inside && !a.inDialog) throw new Error(`focus left the dialog on ${backwards ? 'Shift+Tab' : 'Tab'} press ${i + 1}: ${describe(a)}`);
        if (a.tag === 'body') continue;
        if (!a.visibleFocus && a.tag !== 'div') throw new Error(`no visible focus indicator on ${describe(a)}`);
        seen.add(describe(a));
    }
    return [...seen];
}

async function isFocused(page, locator) {
    const handle = await locator.first().elementHandle({ timeout: 5000 });
    return page.evaluate((el) => document.activeElement === el, handle);
}

// Waits until the page-side predicate holds; a failure carries what was being waited for.
async function waitFor(page, what, fn, arg, timeout = 8000) {
    try {
        await page.waitForFunction(fn, arg, { timeout });
    } catch {
        throw new Error(`timed out waiting for ${what}`);
    }
}

export const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

// Activates the focused control with `key` and waits for the page to follow the address it moved
// to: the URL is `url` and `ready` shows. A page that stays on the old view with the new address
// is a finding, recorded in `problems`; the journey then loads the address itself and goes on, so
// what comes after is still checked.
async function follow(page, problems, what, key, url, ready) {
    await page.keyboard.press(key);
    await page.waitForURL(url);
    try {
        await ready.waitFor({ timeout: 4000 });
    } catch {
        problems.push(`${what}: the address changed to ${new URL(url).pathname.replace(/[0-9a-f-]{36}/g, ':id')} but the page still shows the previous view`);
        await page.goto(url);
        await ready.waitFor();
    }
}

// A deferred answer: a fixture handler awaits `gate.promise`; the case releases it when ready.
function gate() {
    let release;
    const promise = new Promise((resolve) => { release = resolve; });
    return { promise, release };
}

// Fills the New search form and runs it with plain clicks (set-up, not the check) and waits for
// the live results of the run to be on its Search detail page.
async function runLiveSearch(env, s, query = 'synthetic bakeries', location = 'Synthetic City') {
    await open(env, s, '/searches/new', 'New search');
    await s.page.getByLabel('Query', { exact: false }).first().fill(query);
    await s.page.getByLabel('Location', { exact: false }).first().fill(location);
    await s.page.getByRole('button', { name: /^Run search/ }).click();
    await s.page.locator('#live-results-heading').waitFor();
}

// Resolves a route key's received count after a short settle, for "nothing was sent" checks.
async function quiet(boundary, ms = 300) {
    await sleep(ms);
}

// The layout problems of what is on the page now (R6), as sentences. Page-wide horizontal
// overflow; a visible control or notice outside the viewport width, or a notice clipped by its
// own box; a region that scrolls sideways without a name. A region that scrolls inside itself is
// allowed - a wide table - when something names it.
async function auditLayout(page) {
    return page.evaluate(() => {
        const problems = [];
        const w = window.innerWidth;
        const root = document.scrollingElement;
        if (root.scrollWidth > w + 1) problems.push(`the page scrolls horizontally (${root.scrollWidth} > ${w})`);
        const label = (e) => `${e.tagName.toLowerCase()}${e.id ? `#${e.id}` : ''} "${(e.getAttribute('aria-label') || e.innerText || e.value || '').trim().replace(/\s+/g, ' ').slice(0, 40)}"`;
        const visible = (e) => { const r = e.getBoundingClientRect(); const s = getComputedStyle(e); return r.width > 0 && r.height > 0 && s.visibility !== 'hidden' && s.display !== 'none' && !e.closest('.sr-only'); };
        const scroller = (e) => { for (let p = e.parentElement; p && p !== document.body; p = p.parentElement) { const o = getComputedStyle(p).overflowX; if ((o === 'auto' || o === 'scroll') && p.scrollWidth > p.clientWidth + 1) return p; } return null; };
        const controls = document.querySelectorAll('a[href], button, input:not([type="hidden"]), select, textarea, [role="checkbox"], [role="radio"]');
        for (const e of controls) {
            if (!visible(e) || scroller(e)) continue;
            const r = e.getBoundingClientRect();
            if (r.left < -1 || r.right > w + 1) problems.push(`${label(e)} is outside the viewport width (${Math.round(r.left)}..${Math.round(r.right)} of ${w})`);
        }
        for (const e of document.querySelectorAll('[role="status"], [role="alert"], dd, p, h1, h2, h3, h4, h5, label, legend')) {
            if (!visible(e)) continue;
            const r = e.getBoundingClientRect();
            const clipped = e.scrollWidth > e.clientWidth + 1 && ['hidden', 'clip'].includes(getComputedStyle(e).overflowX);
            if (clipped) problems.push(`${label(e)} is clipped by its own box`);
            if (!scroller(e) && (r.left < -1 || r.right > w + 1)) problems.push(`${label(e)} is outside the viewport width`);
        }
        for (const e of document.querySelectorAll('*')) {
            const o = getComputedStyle(e).overflowX;
            if ((o === 'auto' || o === 'scroll') && e.scrollWidth > e.clientWidth + 1 && visible(e)) {
                const named = e.getAttribute('aria-label') || e.getAttribute('aria-labelledby') || (e.getAttribute('role') === 'region' && e.getAttribute('aria-label'));
                if (!named) problems.push(`${e.tagName.toLowerCase()}${e.id ? `#${e.id}` : ''} scrolls sideways without a name`);
            }
        }
        return [...new Set(problems)];
    });
}

export function registerJourneys({ defineCase, check, assert, until }) {
    const CASE = {
        journey: 'Keyboard_SearchToLeadJourney_RequiresExplicitActivation',
        permitted: 'Keyboard_ReadOnlyAndLeadOnlyContexts_ShowOnlyPermittedActions',
        dialog: 'Dialog_OpenTabEscapeAndCancel_PreservesFocusWithoutWriting',
        busy: 'Dialog_ConfirmWhileBusy_DispatchesOnlyOneIntendedWrite',
        states: 'DynamicStates_ErrorsAndOutcomes_HaveLabelsRelationshipsAndText',
        filtered: 'DynamicStates_FilteredSelection_KeepsCountAndMeaningfulFocus',
        layout: 'Layout_LongContentAcrossViewports_KeepsControlsAndNoticesReachable',
        zoom: 'Layout_ZoomedDialogAndErrors_RemainsOperable',
        context: 'ContextChange_DelayedReplies_DiscardsOldContentWithoutWriteReplay',
    };

    // -----------------------------------------------------------------------------------------
    // R3: sign-in, organization switcher, new Search, live results, inline details, social
    // discovery, single save, Lead pages, explicit rerun and history filters, by keyboard.
    // Nothing is sent by selecting, expanding or opening a form; each write waits for its own
    // explicit activation. The Lead edit/cancel/delete steps come last.
    defineCase(CASE.journey, async (env) => [
        await check(env, CASE.journey, '1280x800', async ({ session }) => {
            const social = (rank, req, searchId) => ok(socialDto(searchId, rank, { instagram: 'found' }));
            const s = await session({ fixtures: { signedIn: false, live: threeBusinesses(), social } });
            const { page, boundary } = s;

            // 1. Sign-in: Enter on an empty form sends nothing and marks the field invalid; a
            // wrong password is a labelled alert; the right one signs in.
            await page.goto(`${env.origin}/`);
            await page.getByRole('heading', { name: 'Sign in' }).waitFor();
            const email = page.getByLabel('Email');
            const password = page.getByLabel('Password');
            await tabTo(page, email, { label: 'Email' });
            await page.keyboard.press('Enter');
            await sleep(300);
            assert(boundary.received(WRITE.signIn) === 0, 'an empty sign-in form was sent');
            assert(await email.evaluate((e) => e.matches(':invalid') && e.validity.valueMissing), 'the empty Email field is not marked invalid');
            await page.keyboard.type(SYNTHETIC.email);
            await tabTo(page, password, { label: 'Password' });
            await page.keyboard.type('synthetic-wrong-password');
            await page.keyboard.press('Enter');
            const alert = page.getByRole('alert');
            await alert.waitFor();
            assert((await alert.innerText()).trim().length > 0, 'a refused sign-in shows an empty alert');
            assert(boundary.received(WRITE.signIn) === 1, 'the refused sign-in was not sent exactly once');
            await tabTo(page, password, { label: 'Password' });
            await page.keyboard.type(SYNTHETIC.password);
            await page.keyboard.press('Enter');
            await page.locator('header button[aria-haspopup="dialog"]').waitFor();
            assert(boundary.received(WRITE.signIn) === 2, 'the sign-in was not sent exactly twice');

            // 2. Organization switcher: Escape leaves where you are; Enter on another node moves.
            const switcher = page.locator('header button[aria-haspopup="dialog"]');
            const openSwitcher = async () => {
                await tabTo(page, switcher, { label: 'the organization switcher' });
                await page.keyboard.press('Enter');
                await page.getByRole('dialog').waitFor();
                await waitFor(page, 'focus on an organization', () => document.activeElement?.getAttribute('role') === 'treeitem');
            };
            await openSwitcher();
            await page.keyboard.press('Escape');
            await page.getByRole('dialog').waitFor({ state: 'detached' });
            assert(await isFocused(page, switcher), 'after Escape, focus did not return to the organization switcher');
            assert(boundary.received(WRITE.switchOrganization) === 0, 'Escape switched the organization');
            for (const [from, to] of [[ORGANIZATIONS.alpha.name, ORGANIZATIONS.beta.name], [ORGANIZATIONS.beta.name, ORGANIZATIONS.alpha.name]]) {
                await openSwitcher();
                let seen = (await active(page)).text;
                for (const arrow of ['ArrowDown', 'ArrowUp']) {
                    if (seen.includes(to)) break;
                    await page.keyboard.press(arrow);
                    seen = (await active(page)).text;
                }
                assert(seen.includes(to), `the arrow keys never reached ${to}; on ${seen}`);
                const before = boundary.received(WRITE.switchOrganization);
                await page.keyboard.press('Enter');
                await until(() => boundary.received(WRITE.switchOrganization) > before, 5000);
                await page.waitForFunction((name) => document.querySelector('header button[aria-haspopup="dialog"]')?.innerText.includes(name), to, { timeout: 15000 });
                assert(boundary.received(WRITE.switchOrganization) === before + 1, `moving from ${from} to ${to} sent ${boundary.received(WRITE.switchOrganization) - before} switches, not 1`);
            }

            // 3. New search by keyboard: the allowance refresh and typing send no run.
            await page.locator('main h1').first().waitFor();
            await tabTo(page, page.getByRole('navigation', { name: 'Main' }).getByRole('link', { name: 'Searches' }), { label: 'the Searches link' });
            await page.keyboard.press('Enter');
            await page.getByRole('heading', { name: 'Searches', level: 1 }).waitFor();
            await tabTo(page, page.getByRole('link', { name: 'New search' }), { label: 'New search' });
            await page.keyboard.press('Enter');
            await page.waitForURL(`${env.origin}/searches/new`);
            const query = page.getByLabel('Query');
            const location = page.getByLabel('Location');
            await tabTo(page, query, { label: 'Query' });
            await page.keyboard.type('synthetic bakeries');
            await tabTo(page, location, { label: 'Location' });
            await page.keyboard.type('Synthetic City');
            assert(boundary.received(WRITE.run) === 0, 'typing the form sent a run');
            const refresh = page.getByRole('button', { name: 'Refresh allowance' });
            await tabTo(page, refresh, { label: 'Refresh allowance' });
            const allowanceBefore = boundary.received(GET.allowance);
            await page.keyboard.press('Enter');
            await until(() => boundary.received(GET.allowance) > allowanceBefore, 5000);
            assert(boundary.received(WRITE.run) === 0, 'refreshing the allowance sent a run');
            assert(await query.inputValue() === 'synthetic bakeries' && await location.inputValue() === 'Synthetic City', 'refreshing the allowance changed the typed form');
            assert(await isFocused(page, refresh), 'focus left Refresh allowance after it was activated');
            await tabTo(page, page.getByRole('button', { name: 'Run search' }), { label: 'Run search' });
            await page.keyboard.press('Space');
            await page.waitForURL(/\/searches\/[0-9a-f-]{36}$/);
            await page.locator('#live-results-heading').waitFor();
            assert(boundary.received(WRITE.run) === 1, `${boundary.received(WRITE.run)} runs were sent, not 1`);

            // 4. Results: selecting and expanding save and discover nothing.
            const results = page.locator('section[aria-labelledby="search-results-heading"]');
            await tabTo(page, results.locator('input[type="checkbox"]').first(), { label: 'the first result checkbox' });
            await page.keyboard.press('Space');
            await page.getByText(/1 result selected/).waitFor();
            assert(boundary.received(WRITE.saveLead) === 0, 'selecting a result saved it');
            const toggle = page.locator('button[aria-expanded][aria-controls]').first();
            await tabTo(page, toggle, { label: 'View business' });
            const urlBefore = page.url();
            await page.keyboard.press('Enter');
            assert((await toggle.getAttribute('aria-expanded')) === 'true', 'Enter did not expand the details');
            assert(page.url() === urlBefore, 'expanding the details navigated');
            assert(await isFocused(page, toggle), 'expanding moved focus away from its toggle');
            assert(boundary.received(WRITE.discover) === 0 && boundary.received(WRITE.saveLead) === 0, 'expanding the details sent a request');
            const discover = page.getByRole('button', { name: /Discover social links/ });
            await tabTo(page, discover, { label: 'Discover social links' });
            await page.keyboard.press('Enter');
            await until(() => boundary.received(WRITE.discover) === 1, 5000);
            await page.getByText('Link found - not verified').first().waitFor();
            assert(boundary.received(WRITE.discover) === 1, 'discovery was not sent exactly once');
            const close = page.getByRole('button', { name: 'Close business details' }).or(page.locator('section[id] button', { hasText: /^Close/ }));
            await tabTo(page, close.first(), { label: 'Close' });
            await page.keyboard.press('Enter');
            assert((await toggle.getAttribute('aria-expanded')) === 'false', 'Close did not collapse the details');
            assert(await isFocused(page, toggle), 'closing the details did not return focus to its toggle');
            // Re-opened, the details' own Save lead link opens the New lead page; it saves nothing.
            await page.keyboard.press('Enter');
            assert((await toggle.getAttribute('aria-expanded')) === 'true', 'Enter did not re-open the details');
            const saveLink = page.locator(`#${await toggle.getAttribute('aria-controls')}`).getByRole('link', { name: /Save result 1 as a lead/ });
            await tabTo(page, saveLink, { label: 'Save lead (in the details)' });
            await page.keyboard.press('Enter');
            await page.waitForURL(/\/leads\/new\?searchId=/);

            // 5. Single save: the Lead page proves its source, then Save is explicit.
            const saveOne = page.getByRole('button', { name: 'Save lead', exact: true });
            await saveOne.waitFor();
            await sleep(300);
            assert(boundary.received(WRITE.saveLead) === 0, 'opening the New lead page saved the lead');
            await tabTo(page, saveOne, { label: 'Save' });
            await page.keyboard.press('Enter');
            await page.waitForURL(/\/leads\/[0-9a-f-]{36}$/);
            assert(boundary.received(WRITE.saveLead) === 1, `${boundary.received(WRITE.saveLead)} lead saves were sent, not 1`);
            const outcome = page.getByRole('status').filter({ hasText: /\S/ });
            await outcome.first().waitFor();
            assert((await outcome.count()) === 1, `${await outcome.count()} status messages are shown for one save, not 1`);

            // 6. Rerun is a link: opening it prefills the form and runs nothing.
            await tabTo(page, page.getByRole('navigation', { name: 'Main' }).getByRole('link', { name: 'Searches' }), { label: 'the Searches link', backwards: true });
            await page.keyboard.press('Enter');
            await page.locator('table').waitFor();
            await tabTo(page, page.getByRole('link', { name: 'synthetic bakeries' }).first(), { label: 'the stored search' });
            await page.keyboard.press('Enter');
            await page.waitForURL(/\/searches\/[0-9a-f-]{36}$/);
            await tabTo(page, page.getByRole('link', { name: 'Rerun' }), { label: 'Rerun' });
            await page.keyboard.press('Enter');
            await page.waitForURL(/fromSearch=/);
            await query.waitFor();
            await waitFor(page, 'the prefilled query', () => document.getElementById('search-query')?.value === 'synthetic bakeries');
            await sleep(400);
            assert(boundary.received(WRITE.run) === 1, 'opening Rerun ran the search again');

            // 7. History filters: nothing is requested until Apply (or Enter); Clear resets.
            await page.goto(`${env.origin}/searches`);
            await page.locator('table').waitFor();
            const filterCalls = () => boundary.arrived.filter((e) => e.key === GET.searches);
            const base = filterCalls().length;
            const status = page.getByLabel('Status');
            await tabTo(page, status, { label: 'the status filter' });
            await page.keyboard.press('ArrowDown');
            await tabTo(page, page.getByLabel('Query or location'), { label: 'the text filter' });
            await page.keyboard.type('bak');
            await sleep(300);
            assert(filterCalls().length === base, 'choosing or typing a filter requested the list before Apply');
            await page.keyboard.press('Enter');
            await until(() => filterCalls().length > base, 5000);
            assert(/status=|text=/i.test(filterCalls().at(-1).search), `Enter in the text field did not apply the filters: ${filterCalls().at(-1).search}`);
            await tabTo(page, page.getByRole('button', { name: 'Clear filters' }), { label: 'Clear filters' });
            const applied = filterCalls().length;
            await page.keyboard.press('Enter');
            await until(() => filterCalls().length > applied, 5000);
            assert(!/status=|text=/i.test(filterCalls().at(-1).search), 'Clear filters still requested a filtered list');
            assert((await page.getByLabel('Query or location').inputValue()) === '', 'Clear filters left the text in its field');

            // 8. Lead edit, cancel and delete, last: a lead opens, edits and goes by keyboard. A
            // step that cannot go on is recorded with what was found before it, not instead of it.
            const problems = [];
            if (s.clientErrors.length > 0) problems.push(`unhandled client exception: ${s.clientErrors[0]}`);
            try {
            await open(env, s, '/leads', 'Leads');
            await page.locator('table').waitFor();
            await tabTo(page, page.getByRole('link', { name: /Saved business synthetic-place-a1/ }), { label: 'a lead row' });
            await page.keyboard.press('Enter');
            await page.waitForURL(`${env.origin}/leads/${ALPHA_LEAD}`);
            const detailUrl = `${env.origin}/leads/${ALPHA_LEAD}`;
            const editLink = page.getByRole('link', { name: 'Edit' });
            const note = page.getByLabel('Note');
            await tabTo(page, editLink, { label: 'Edit' });
            await follow(page, problems, 'Edit', 'Enter', `${detailUrl}/edit`, note);
            assert(boundary.received(WRITE.updateLead) === 0, 'opening the edit form submitted it');
            await tabTo(page, page.getByRole('button', { name: 'Cancel' }), { label: 'Cancel' });
            await follow(page, problems, 'Cancel', 'Enter', detailUrl, editLink);
            assert(boundary.received(WRITE.updateLead) === 0, 'Cancel sent an update');
            await tabTo(page, editLink, { label: 'Edit' });
            await follow(page, problems, 'Edit (again)', 'Enter', `${detailUrl}/edit`, note);
            await tabTo(page, note, { label: 'Note' });
            await page.keyboard.type('Synthetic note.');
            await tabTo(page, page.locator('form button[type="submit"]'), { label: 'Save' });
            await follow(page, problems, 'Save', 'Enter', detailUrl, editLink);
            assert(boundary.received(WRITE.updateLead) === 1, `${boundary.received(WRITE.updateLead)} updates were sent, not 1`);
            await tabTo(page, page.getByRole('button', { name: 'Delete' }), { label: 'Delete' });
            await page.keyboard.press('Enter');
            await page.getByRole('dialog').waitFor();
            await page.keyboard.press('Escape');
            assert(boundary.received(WRITE.deleteLead) === 0, 'Escape sent a delete');
            } catch (e) {
                problems.push(`Lead edit/delete step: ${e.message.split('\n')[0]}`);
            }
            if (s.clientErrors.length > 0 && problems.every((p) => !p.startsWith('unhandled'))) problems.push(`unhandled client exception: ${s.clientErrors[0]}`);
            assert(problems.length === 0, problems.join(' || '));
        }),
    ]);

    // -----------------------------------------------------------------------------------------
    // R5: labelled fields, error associations, textual loading/partial/failed states, one status
    // announcement per outcome, expanded-state relationships and distinct social check texts.
    defineCase(CASE.states, async (env) => [
        await check(env, CASE.states, '1280x800', async ({ session }) => {
            // An error is associated with its field: aria-invalid, an aria-describedby naming an
            // element that exists and says something, and the field reachable by its label.
            const associated = async (page, field, errorId, what) => {
                assert((await field.count()) === 1, `${what} is not exactly one labelled field`);
                assert((await field.getAttribute('aria-invalid')) === 'true', `${what} is not marked invalid`);
                const described = ((await field.getAttribute('aria-describedby')) ?? '').split(/\s+/);
                assert(described.includes(errorId), `${what} does not point at its error ${errorId}: ${described.join(' ')}`);
                assert((await page.locator(`#${errorId}`).innerText()).trim().length > 0, `the error ${errorId} of ${what} is empty`);
            };

            // New search: an empty form is refused with both fields' errors and sends nothing.
            const s = await session({ fixtures: { live: threeBusinesses(), social: undefined } });
            const { page, boundary } = s;
            await open(env, s, '/searches/new', 'New search');
            const query = page.getByLabel('Query');
            const location = page.getByLabel('Location');
            await tabTo(page, page.getByRole('button', { name: 'Run search' }), { label: 'Run search' });
            await page.keyboard.press('Enter');
            await page.locator('#search-query-error').waitFor();
            await associated(page, query, 'search-query-error', 'Query');
            await associated(page, location, 'search-location-error', 'Location');
            assert(boundary.received(WRITE.run) === 0, 'an empty form was sent');

            // Allowance: a failed read says so in words and shows no count; each refresh
            // outcome is announced once in one polite region.
            let reads = 0;
            const a = await session({
                fixtures: { override: { [GET.allowance]: async (req, params, base) => (++reads === 1 ? failure(500, 'Synthetic failure.') : base(req, params)) } },
            });
            await open(env, a, '/searches/new', 'New search');
            const panel = a.page.locator('section[aria-labelledby="search-allowance-heading"]');
            await panel.getByText(/unavailable|could not/i).first().waitFor();
            assert((await panel.locator('dt').count()) === 0, 'a failed allowance read still shows counts');
            const announcements = () => panel.locator('div[role="status"][aria-live="polite"] > *').evaluateAll((els) => els.map((e) => e.textContent.trim()).filter(Boolean));
            const refreshButton = panel.getByRole('button', { name: 'Refresh allowance' });
            for (let round = 1; round <= 2; round++) {
                await tabTo(a.page, refreshButton, { label: 'Refresh allowance' });
                const before = a.boundary.received(GET.allowance);
                await a.page.keyboard.press('Enter');
                await until(() => a.boundary.received(GET.allowance) > before, 5000);
                await panel.locator('dt').first().waitFor();
                const spoken = await announcements();
                assert(spoken.length === 1, `refresh ${round} announced ${spoken.length} messages, not 1: ${spoken.join(' | ')}`);
            }

            // Search history: partial and failed searches are named in words; a partial one says
            // why it is incomplete.
            const h = await session();
            await open(env, h, '/searches', 'Searches');
            await h.page.locator('table').waitFor();
            for (const word of ['Completed', 'Partial', 'Failed']) {
                assert((await h.page.locator('tbody td', { hasText: new RegExp(`^${word}$`) }).count()) >= 1, `the history shows no ${word} status as text`);
            }
            await open(env, h, `/searches/${ALPHA_SEARCH_LONG}`);
            await h.page.locator('#search-results-heading').waitFor();
            const outcome = await h.page.locator('main').innerText();
            assert(/Partial/i.test(outcome) && /(time|incomplete|did not finish|stopped)/i.test(outcome), 'a partial search does not say in words that it is incomplete and why');

            // Loading and failure of a list are text with a way forward.
            const release = gate();
            let leadReads = 0;
            const t = await session({
                fixtures: {
                    override: {
                        [GET.leads]: async (req, params, base) => {
                            leadReads++;
                            if (leadReads === 1) { await release.promise; return failure(500, 'Synthetic failure.'); }
                            if (leadReads === 2) return { abort: true };
                            return base(req, params);
                        },
                    },
                },
            });
            await t.page.goto(`${env.origin}/leads`);
            await t.page.getByRole('status').filter({ hasText: /Loading/i }).first().waitFor();
            release.release();
            await t.page.getByRole('alert').waitFor();
            assert((await t.page.getByRole('alert').innerText()).trim().length > 0, 'an enveloped failure shows an empty alert');
            await tabTo(t.page, t.page.getByRole('button', { name: 'Try again' }), { label: 'Try again' });
            await t.page.keyboard.press('Enter');
            await until(() => t.boundary.received(GET.leads) === 2, 5000);
            await t.page.getByRole('alert').waitFor();
            assert((await t.page.getByRole('alert').innerText()).trim().length > 0, 'network loss shows an empty alert');
            await tabTo(t.page, t.page.getByRole('button', { name: 'Try again' }), { label: 'Try again after network loss' });
            await t.page.keyboard.press('Enter');
            await t.page.locator('table').waitFor();
            assert(t.boundary.received(GET.leads) === 3, `${t.boundary.received(GET.leads)} list reads were sent for failure, loss and recovery, not 3`);

            // Lead edit: a too-long note is refused with its error tied to the note, and the
            // note's own guidance stays in its description.
            const e = await session();
            await open(env, e, `/leads/${ALPHA_LEAD}/edit`, 'Edit');
            const note = e.page.getByLabel('Note');
            await note.fill('x'.repeat(4001));
            await tabTo(e.page, e.page.locator('form button[type="submit"]'), { label: 'Save' });
            await e.page.keyboard.press('Enter');
            await e.page.locator('#lead-note-error').waitFor();
            await associated(e.page, note, 'lead-note-error', 'Note');
            assert(((await note.getAttribute('aria-describedby')) ?? '').includes('lead-note-guidance'), 'the note lost its guidance description');
            assert(e.boundary.received(WRITE.updateLead) === 0, 'an invalid note was sent');
            assert((await e.page.getByLabel('Status').count()) === 1, 'Status is not one labelled field');

            // Live results: the toggle names what it controls; the section it opens is named by
            // its own heading.
            const r = await session({
                fixtures: {
                    live: threeBusinesses(),
                    social: (rank, req, searchId) => (rank === 1
                        ? ok(socialDto(searchId, rank, { instagram: 'found' }))
                        : ok(socialDto(searchId, rank, {}, 'failed', 'fetchFailed'))),
                },
            });
            await runLiveSearch(env, r);
            const toggle = r.page.locator('button[aria-expanded][aria-controls]').first();
            assert((await toggle.getAttribute('aria-expanded')) === 'false', 'the details start expanded');
            const controlled = await toggle.getAttribute('aria-controls');
            assert((await r.page.locator(`#${controlled}`).count()) === 0, 'a collapsed toggle controls a section that is already there');
            await tabTo(r.page, toggle, { label: 'View business' });
            await r.page.keyboard.press('Enter');
            const section = r.page.locator(`#${controlled}`);
            await section.waitFor();
            const labelled = await section.getAttribute('aria-labelledby');
            assert(labelled && (await r.page.locator(`#${labelled}`).innerText()).trim().length > 0, 'the details section is not named by a heading');
            assert(/result 1/.test((await toggle.innerText())), 'the toggle does not name its result for a screen reader');

            // Social check states are distinct words: Not checked, found, not found, Failed.
            const texts = async () => section.locator('ul[aria-label] > li').evaluateAll((els) => els.map((e) => e.textContent.replace(/\s+/g, ' ').trim()));
            const before = await texts();
            assert(before.length === 4 && before.every((x) => /Not checked/.test(x)), `before a check, the platforms read: ${before.join(' | ')}`);
            await tabTo(r.page, section.getByRole('button', { name: /Discover social links/ }), { label: 'Discover social links' });
            await r.page.keyboard.press('Enter');
            await section.getByText('Link found - not verified').first().waitFor();
            const after = await texts();
            const want = [/Instagram:.*Link found - not verified/, /Facebook:.*No link found on the checked homepage/, /LinkedIn:.*No link found on the checked homepage/, /YouTube:.*No link found on the checked homepage/];
            for (const [i, pattern] of want.entries()) assert(pattern.test(after[i] ?? ''), `platform ${i + 1} reads "${after[i]}", not ${pattern}`);

            // A failed check reads Failed on every platform: not "No link found", not "Not checked".
            const second = r.page.locator('button[aria-expanded][aria-controls]').nth(1);
            await tabTo(r.page, second, { label: 'View business, result 2' });
            await r.page.keyboard.press('Enter');
            const section2 = r.page.locator(`#${await second.getAttribute('aria-controls')}`);
            await section2.waitFor();
            await tabTo(r.page, section2.getByRole('button', { name: /Discover social links/ }), { label: 'Discover social links, result 2' });
            await r.page.keyboard.press('Enter');
            await until(() => r.boundary.received(WRITE.discover) === 2, 5000);
            await waitFor(r.page, 'the failed check', (id) => /Failed/.test(document.getElementById(id)?.querySelector('ul[aria-label]')?.textContent ?? ''), await second.getAttribute('aria-controls'));
            const failed = await section2.locator('ul[aria-label] > li').evaluateAll((els) => els.map((x) => x.textContent.replace(/\s+/g, ' ').trim()));
            assert(failed.length === 4 && failed.every((x) => /:\s*Failed$/.test(x)), `a failed check reads: ${failed.join(' | ')}`);
            const states = new Set([/Not checked/.exec(before[0])?.[0], 'Link found - not verified', 'No link found on the checked homepage', 'Failed']);
            assert(states.size === 4, 'two social check states read the same');

            // Bulk save outcome: one status line, focus on the result heading.
            await r.page.keyboard.press('Escape').catch(() => {});
            const boxes = r.page.locator('section[aria-labelledby="search-results-heading"] input[type="checkbox"]');
            await tabTo(r.page, boxes.first(), { label: 'the first result checkbox' });
            await r.page.keyboard.press('Space');
            await tabTo(r.page, r.page.getByRole('button', { name: 'Save selected' }), { label: 'Save selected' });
            await r.page.keyboard.press('Enter');
            const confirm = r.page.getByRole('dialog');
            await confirm.waitFor();
            await tabTo(r.page, confirm.locator('button:not([aria-label="Close"])').first(), { label: 'the confirming button' });
            await r.page.keyboard.press('Enter');
            const batch = r.page.locator('section[aria-labelledby="lead-batch-heading"]');
            await batch.getByText(/saved|added/i).first().waitFor();
            assert((await batch.locator('[role="status"]').count()) === 1, `${await batch.locator('[role="status"]').count()} status announcements for one bulk save, not 1`);
            await waitFor(r.page, 'focus on the bulk-save result heading', () => document.activeElement?.id === 'lead-batch-heading');
            assert(r.boundary.received(WRITE.saveLead) === 1, `${r.boundary.received(WRITE.saveLead)} saves were sent, not 1`);
            const clientErrors = [s, a, h, t, e, r].flatMap((x) => x.clientErrors);
            assert(clientErrors.length === 0, `unhandled client exception: ${clientErrors[0]}`);
        }),
    ]);

    // -----------------------------------------------------------------------------------------
    // R5: a selection survives filtering and is counted with the rows the filters hide; focus
    // never lands on a hidden row, nothing navigates, and a row stays identifiable when sorted.
    defineCase(CASE.filtered, async (env) => [
        await check(env, CASE.filtered, '1280x800', async ({ session }) => {
            const live = [
                business(1, { name: 'Alpha Bakery', rating: 3.1, attributions: [] }),
                business(2, { name: 'Beta Florist', rating: 4.9, attributions: [] }),
                business(3, { name: 'Gamma Bakery', rating: 4.0, attributions: [] }),
                business(4, { name: 'Delta Cobbler', rating: 2.2, attributions: [] }),
            ];
            const s = await session({ fixtures: { live } });
            const { page, boundary } = s;
            await runLiveSearch(env, s);
            const url = page.url();
            const boxes = page.locator('section[aria-labelledby="search-results-heading"] input[type="checkbox"]');
            const count = page.locator('section[aria-labelledby="search-results-heading"] [role="status"]').filter({ hasText: /selected/i });
            const cards = page.locator('section[aria-labelledby="live-results-heading"] > ol > li');
            const shown = () => cards.evaluateAll((els) => els.map((e) => e.querySelector('h3')?.textContent.replace(/\s+/g, ' ').trim()));

            for (const i of [0, 1, 2]) {
                await tabTo(page, boxes.nth(i), { label: `result checkbox ${i + 1}` });
                await page.keyboard.press('Space');
            }
            await waitFor(page, 'three results counted', () => /3 results selected/.test(document.body.innerText));
            assert(boundary.received(WRITE.saveLead) === 0, 'selecting saved a result');

            // Filter to the one business that is not selected: three selected rows are now hidden.
            const nameFilter = page.locator('#live-filter-name');
            await tabTo(page, nameFilter, { label: 'the name filter' });
            await page.keyboard.type('Cobbler');
            await waitFor(page, 'the filtered list', () => document.querySelectorAll('section[aria-labelledby="live-results-heading"] > ol > li').length === 1);
            const countText = (await count.first().innerText()).replace(/\s+/g, ' ');
            assert(/3/.test(countText) && /hidden/i.test(countText), `the count while filtered does not say three are selected and hidden: "${countText}"`);
            assert(page.url() === url, 'filtering navigated');
            assert(await isFocused(page, nameFilter), `focus left the name filter for ${describe(await active(page))}`);

            // Select all visible, then clear visible: the hidden selection stays both times.
            const selectVisible = page.getByRole('checkbox', { name: 'Select all visible results' });
            await tabTo(page, selectVisible, { label: 'Select all visible results' });
            await page.keyboard.press('Space');
            await waitFor(page, 'four selected', () => /4 results selected/.test(document.body.innerText));
            assert(/3 .*hidden/i.test((await count.first().innerText()).replace(/\s+/g, ' ')), 'the hidden count changed when the visible row was selected');
            await tabTo(page, page.getByRole('button', { name: 'Clear visible selection' }), { label: 'Clear visible selection' });
            await page.keyboard.press('Enter');
            await waitFor(page, 'three selected again', () => /3 results selected/.test(document.body.innerText));
            assert(boundary.received(WRITE.saveLead) === 0, 'selection controls saved a result');

            // Reset shows every row again and the count no longer mentions hidden rows.
            await tabTo(page, page.getByRole('button', { name: 'Reset filters' }).first(), { label: 'Reset filters' });
            await page.keyboard.press('Enter');
            await waitFor(page, 'all rows shown', () => document.querySelectorAll('section[aria-labelledby="live-results-heading"] > ol > li').length === 4);
            assert(!/hidden/i.test((await count.first().innerText())), 'the count still mentions hidden rows after Reset');

            // Sorting: the rows are the same elements in a new order and keep their own rank.
            const before = await shown();
            await cards.evaluateAll((els) => els.forEach((e) => { e.__mark = e.querySelector('h3').textContent; }));
            const sort = page.locator('#live-sort');
            await tabTo(page, sort, { label: 'Sort' });
            await page.keyboard.press('ArrowDown');
            await waitFor(page, 'a changed order', (b) => JSON.stringify([...document.querySelectorAll('section[aria-labelledby="live-results-heading"] > ol > li h3')].map((h) => h.textContent.replace(/\s+/g, ' ').trim())) !== b, JSON.stringify(before));
            const sorted = await shown();
            assert(sorted.length === 4 && new Set(sorted).size === 4, `sorting changed the set of rows: ${sorted.join(' | ')}`);
            const identity = await cards.evaluateAll((els) => els.every((e) => e.__mark === e.querySelector('h3').textContent));
            assert(identity, 'a row was replaced by another element when the list was sorted');
            const names = await page.locator('button[aria-expanded][aria-controls]').evaluateAll((els) => els.map((e) => e.textContent.replace(/\s+/g, ' ').trim()));
            const ranks = sorted.map((h) => /^(\d+)\./.exec(h)?.[1]);
            assert(names.every((n, i) => n.includes(`result ${ranks[i]}`)), `a row's toggle does not name its own rank: ${names.join(' | ')} vs ${ranks.join(',')}`);

            // A focused, expanded row that the filters then hide leaves no focus on a hidden element.
            await page.keyboard.press('Tab');
            const focusedRow = page.locator('button[aria-expanded][aria-controls]').first();
            await tabTo(page, focusedRow, { label: 'View business' });
            await page.keyboard.press('Enter');
            await page.locator(`#${await focusedRow.getAttribute('aria-controls')}`).waitFor();
            const rowRank = /result (\d+)/.exec(await focusedRow.innerText())?.[1];
            const hiddenName = live.find((b) => String(b.rank) === rowRank).name.split(' ')[0];
            const other = hiddenName === 'Alpha' ? 'Beta' : 'Alpha';
            await tabTo(page, nameFilter, { label: 'the name filter', backwards: true });
            await page.keyboard.type(other);
            await waitFor(page, 'the row to be hidden', (n) => ![...document.querySelectorAll('h3')].some((h) => h.textContent.includes(n)), hiddenName);
            const a = await active(page);
            assert(a.tag !== 'body' && a.rect.width > 0 && a.rect.height > 0, `focus is on nothing visible after the row was hidden: ${describe(a)}`);
            assert(page.url() === url, 'hiding a focused row navigated');
            assert(s.clientErrors.length === 0, `unhandled client exception: ${s.clientErrors[0]}`);
        }),
    ]);

    // -----------------------------------------------------------------------------------------
    // R6: representative Search and Lead pages with long synthetic text and missing optional
    // fields at 360x740, 768x1024 and 1280x800, and at a 320 CSS-pixel width: no page-wide
    // horizontal overflow, controls and notices inside the viewport and not clipped, and any
    // deliberately scrolling region labelled.
    defineCase(CASE.layout, async (env) => {
        const results = [];
        for (const viewport of ['360x740', '768x1024', '1280x800', '320x640']) {
            results.push(await check(env, CASE.layout, viewport, async ({ session }) => {
                const problems = [];
                const audit = async (page, where) => {
                    for (const p of await auditLayout(page)) problems.push(`${where}: ${p}`);
                };
                const longRun = threeBusinesses();
                longRun[1].category = LONG.query;
                longRun[1].address = LONG.location + ' ' + LONG.placeId;
                const s = await session({
                    fixtures: { live: longRun, social: (rank, req, id) => ok(socialDto(id, rank, { instagram: 'found' })) },
                });
                const { page } = s;

                await open(env, s, '/searches', 'Searches');
                await page.locator('table').waitFor();
                await audit(page, 'Search list');

                await open(env, s, '/searches/new', 'New search');
                await page.getByRole('button', { name: 'Run search' }).click();
                await page.locator('#search-query-error').waitFor();
                await audit(page, 'New search with errors');

                await page.getByLabel('Query').fill(LONG.query);
                await page.getByLabel('Location').fill(LONG.location);
                await page.getByRole('button', { name: 'Run search' }).click();
                await page.locator('#live-results-heading').waitFor();
                await audit(page, 'Search detail with live results');

                const toggles = page.locator('button[aria-expanded][aria-controls]');
                await toggles.nth(1).click();
                const section = page.locator(`#${await toggles.nth(1).getAttribute('aria-controls')}`);
                await section.waitFor();
                await section.getByRole('button', { name: /Discover social links/ }).click();
                await section.getByText('Link found - not verified').first().waitFor();
                await audit(page, 'Search detail with open details and social links');

                const boxes = page.locator('section[aria-labelledby="search-results-heading"] input[type="checkbox"]');
                await boxes.nth(0).check();
                await page.getByRole('button', { name: 'Save selected' }).click();
                const dialog = page.getByRole('dialog');
                await dialog.waitFor();
                await audit(page, 'bulk-save dialog');
                for (const button of await dialog.locator('button').all()) {
                    await button.focus();
                    const r = await button.evaluate((e) => { const b = e.getBoundingClientRect(); return { l: b.left, r: b.right, t: b.top, b: b.bottom, w: innerWidth, h: innerHeight }; });
                    if (r.l < -1 || r.r > r.w + 1 || r.t < -1 || r.b > r.h + 1) problems.push(`bulk-save dialog: a button is outside the viewport after focus (${JSON.stringify(r)})`);
                }
                await page.keyboard.press('Escape');

                await open(env, s, `/searches/${ALPHA_SEARCH_LONG}`);
                await page.locator('#search-results-heading').waitFor();
                await audit(page, 'stored partial Search detail');

                await open(env, s, '/leads', 'Leads');
                await page.locator('table').waitFor();
                await audit(page, 'Lead list');
                await open(env, s, `/leads/${ALPHA_LEAD_LONG}`, 'Saved business');
                await page.getByRole('link', { name: 'Edit' }).waitFor();
                await audit(page, 'Lead detail with long reference and note');
                await open(env, s, `/leads/${ALPHA_LEAD_LONG}/edit`, 'Edit');
                await page.getByLabel('Note').fill('x'.repeat(4001));
                await page.locator('form button[type="submit"]').click();
                await page.locator('#lead-note-error').waitFor();
                await audit(page, 'Lead edit with error');
                await open(env, s, `/leads/${ALPHA_LEAD_LONG}`, 'Saved business');
                await page.getByRole('button', { name: 'Delete' }).click();
                await page.getByRole('dialog').waitFor();
                await audit(page, 'Lead delete dialog');

                assert(s.clientErrors.length === 0, `unhandled client exception: ${s.clientErrors[0]}`);
                assert(problems.length === 0, `${problems.length} layout problems: ${problems.slice(0, 12).join(' || ')}`);
            }));
        }
        return results;
    });

    // -----------------------------------------------------------------------------------------
    // R6: dialog buttons and form errors at 200 percent browser zoom. The zoom is the browser's
    // own (a profile whose default page zoom is 200 percent), proved before it is relied on:
    // devicePixelRatio doubled against an unzoomed baseline, the CSS viewport halved against an
    // unchanged window, no pinch scale and no CSS transform. If that cannot be proved the case is
    // Not run - never a narrow-viewport Pass - and a manual result must stand in for it.
    defineCase(CASE.zoom, async (env) => {
        const label = '1280x800@200%';
        let notProved = null;
        let proofNote = '';
        const result = await check(env, CASE.zoom, label, async ({ session }) => {
            const measure = (page) => page.evaluate(() => ({
                dpr: devicePixelRatio,
                innerWidth,
                innerHeight,
                outerWidth,
                scale: window.visualViewport?.scale ?? 1,
                transform: [document.documentElement, document.body].map((e) => getComputedStyle(e).transform),
                zoomCss: [document.documentElement, document.body].map((e) => getComputedStyle(e).zoom),
            }));
            const window1280 = { width: 1280, height: 800 };
            const base = await session({ viewport: window1280 });
            await open(env, base, '/sign-in');
            const unzoomed = await measure(base.page);
            const z = await session({ viewport: window1280, zoomPercent: 200, fixtures: { live: threeBusinesses() } });
            await open(env, z, '/leads');
            const zoomed = await measure(z.page);
            const ratio = zoomed.dpr / unzoomed.dpr;
            const proof = [];
            if (Math.abs(ratio - 2) > 0.05) proof.push(`devicePixelRatio went ${unzoomed.dpr} -> ${zoomed.dpr}, not twice`);
            if (Math.abs(zoomed.innerWidth * 2 - unzoomed.innerWidth) > 40) proof.push(`the CSS viewport width went ${unzoomed.innerWidth} -> ${zoomed.innerWidth}, not half`);
            if (zoomed.scale !== 1) proof.push(`a pinch scale of ${zoomed.scale} is in effect`);
            if (zoomed.transform.some((t) => t !== 'none') || zoomed.zoomCss.some((c) => c !== '1')) proof.push('a CSS transform or zoom is applied to the page');
            if (proof.length > 0) {
                notProved = `actual browser zoom was not proved: ${proof.join('; ')}`;
                return;
            }
            const cssViewport = `${zoomed.innerWidth}x${zoomed.innerHeight}`;
            proofNote = `actual browser zoom ${Math.round(ratio * 100)}% (devicePixelRatio ${unzoomed.dpr} -> ${zoomed.dpr}), CSS viewport ${unzoomed.innerWidth}x${unzoomed.innerHeight} -> ${cssViewport}, no pinch scale, no CSS transform`;
            const { page } = z;

            const inside = async (locator, what) => {
                await locator.focus();
                const r = await locator.evaluate((e) => { const b = e.getBoundingClientRect(); return { l: b.left, r: b.right, t: b.top, b: b.bottom, w: innerWidth, h: innerHeight }; });
                assert(r.l >= -1 && r.r <= r.w + 1 && r.t >= -1 && r.b <= r.h + 1, `${what} is outside the ${cssViewport} viewport at 200% zoom after focus: ${JSON.stringify(r)}`);
            };

            // The Lead delete dialog: its buttons are reachable and Cancel works by keyboard.
            await open(env, z, `/leads/${ALPHA_LEAD_LONG}`, 'Saved business');
            await tabTo(page, page.getByRole('button', { name: 'Delete' }), { label: 'Delete at 200%' });
            await page.keyboard.press('Enter');
            const dialog = page.getByRole('dialog');
            await dialog.waitFor();
            for (const button of await dialog.locator('button').all()) await inside(button, 'a button of the delete dialog');
            await tabTo(page, dialog.locator('button:not([aria-label="Close"])').nth(1), { label: 'Cancel at 200%' });
            await page.keyboard.press('Enter');
            await dialog.waitFor({ state: 'detached' });
            assert(z.boundary.received(WRITE.deleteLead) === 0, 'Cancel at 200% sent a delete');

            // The bulk-save dialog of a live Search.
            await runLiveSearch(env, z);
            await tabTo(page, page.locator('section[aria-labelledby="search-results-heading"] input[type="checkbox"]').first(), { label: 'a result checkbox at 200%' });
            await page.keyboard.press('Space');
            await tabTo(page, page.getByRole('button', { name: 'Save selected' }), { label: 'Save selected at 200%' });
            await page.keyboard.press('Enter');
            await dialog.waitFor();
            for (const button of await dialog.locator('button').all()) await inside(button, 'a button of the bulk-save dialog');
            await page.keyboard.press('Escape');
            await dialog.waitFor({ state: 'detached' });

            // Form errors: shown, reachable, and tied to their fields.
            await open(env, z, '/searches/new', 'New search');
            await tabTo(page, page.getByRole('button', { name: 'Run search' }), { label: 'Run search at 200%' });
            await page.keyboard.press('Enter');
            await page.locator('#search-query-error').waitFor();
            for (const id of ['search-query-error', 'search-location-error']) {
                const error = page.locator(`#${id}`);
                const r = await error.evaluate((e) => { const b = e.getBoundingClientRect(); return { l: b.left, r: b.right, w: innerWidth, clipped: e.scrollWidth > e.clientWidth + 1 }; });
                assert(r.l >= -1 && r.r <= r.w + 1 && !r.clipped, `the error ${id} is outside or clipped in the ${cssViewport} viewport at 200% zoom: ${JSON.stringify(r)}`);
            }
            await open(env, z, `/leads/${ALPHA_LEAD_LONG}/edit`, 'Edit');
            await page.getByLabel('Note').fill('x'.repeat(4001));
            await tabTo(page, page.locator('form button[type="submit"]'), { label: 'Save at 200%' });
            await page.keyboard.press('Enter');
            await page.locator('#lead-note-error').waitFor();
            const er = await page.locator('#lead-note-error').evaluate((e) => { const b = e.getBoundingClientRect(); return { l: b.left, r: b.right, w: innerWidth }; });
            assert(er.l >= -1 && er.r <= er.w + 1, `the note error is outside the ${cssViewport} viewport at 200% zoom`);
            await inside(page.locator('form button[type="submit"]'), 'Save');
            await inside(page.getByRole('button', { name: 'Cancel' }), 'Cancel');
            assert(z.clientErrors.length === 0, `unhandled client exception: ${z.clientErrors[0]}`);
        });
        if (result.outcome === 'Pass' && notProved) {
            return [{ caseId: CASE.zoom, viewport: label, outcome: 'NotRun', message: notProved, screenshotPath: null, source: 'automated' }];
        }
        if (result.outcome === 'Pass') result.message = proofNote;
        return [result];
    });

    // -----------------------------------------------------------------------------------------
    // R7: replies held across a context change are discarded; stale content never appears, notes
    // and selections of the old context are gone, and nothing is written twice. Also: enveloped
    // failures and network loss on reads and writes, and capability-disabled states.
    defineCase(CASE.context, async (env) => [
        await check(env, CASE.context, '1280x800', async ({ session }) => {
            const heldOnce = (key) => {
                const g = gate();
                let first = true;
                return {
                    g,
                    override: { [key]: async (req, params, base) => { if (first) { first = false; await g.promise; } return base(req, params); } },
                };
            };
            const holding = (key) => {
                const g = gate();
                return { g, override: { [key]: async (req, params, base) => { await g.promise; return base(req, params); } } };
            };
            const moveTo = async (s, to) => {
                const { page, boundary } = s;
                const switcher = page.locator('header button[aria-haspopup="dialog"]');
                await tabTo(page, switcher, { label: 'the organization switcher' });
                await page.keyboard.press('Enter');
                await page.getByRole('dialog').waitFor();
                await waitFor(page, 'focus on an organization', () => document.activeElement?.getAttribute('role') === 'treeitem');
                let seen = (await active(page)).text;
                for (const arrow of ['ArrowDown', 'ArrowUp']) {
                    if (seen.includes(to)) break;
                    await page.keyboard.press(arrow);
                    seen = (await active(page)).text;
                }
                assert(seen.includes(to), `the arrow keys never reached ${to}; on ${seen}`);
                const before = boundary.received(WRITE.switchOrganization);
                await page.keyboard.press('Enter');
                await until(() => boundary.received(WRITE.switchOrganization) > before, 5000);
                await page.waitForFunction((name) => document.querySelector('header button[aria-haspopup="dialog"]')?.innerText.includes(name), to, { timeout: 15000 });
            };
            const bodyText = (page) => page.locator('main').innerText();
            const sleepQuiet = () => sleep(700);

            // S1: an update is held while the organization is switched; the old reply lands on
            // nothing, the unsaved note is not in the new context and the update is not replayed.
            const u = holding(WRITE.updateLead);
            const s1 = await session({ fixtures: { override: u.override } });
            await open(env, s1, `/leads/${ALPHA_LEAD}/edit`, 'Edit');
            const note1 = s1.page.getByLabel('Note');
            await tabTo(s1.page, note1, { label: 'Note' });
            await s1.page.keyboard.type('Synthetic unsaved note.');
            await tabTo(s1.page, s1.page.locator('form button[type="submit"]'), { label: 'Save' });
            await s1.page.keyboard.press('Enter');
            await until(() => s1.boundary.received(WRITE.updateLead) === 1, 5000);
            await moveTo(s1, ORGANIZATIONS.beta.name);
            u.g.release();
            await sleepQuiet();
            await s1.page.locator('h1').first().waitFor();
            const after1 = await bodyText(s1.page);
            assert(!after1.includes('Synthetic unsaved note.') && !after1.includes('synthetic-place-a1'), 'the old organization\'s lead or unsaved note is shown after the switch');
            assert(s1.boundary.received(WRITE.updateLead) === 1, `${s1.boundary.received(WRITE.updateLead)} updates were sent across the switch, not 1`);
            assert(s1.boundary.received(WRITE.deleteLead) === 0 && s1.boundary.received(WRITE.saveLead) === 0, 'a write was replayed as another kind of request');

            // S2: a bulk save is held on its first result while the organization is switched; the
            // rest of the batch is never sent and the new context shows no outcome or selection.
            const b = holding(WRITE.saveLead);
            const s2 = await session({ fixtures: { live: threeBusinesses(), override: b.override } });
            await runLiveSearch(env, s2);
            const boxes2 = s2.page.locator('section[aria-labelledby="search-results-heading"] input[type="checkbox"]');
            await tabTo(s2.page, boxes2.nth(0), { label: 'result 1' });
            await s2.page.keyboard.press('Space');
            await tabTo(s2.page, boxes2.nth(1), { label: 'result 2' });
            await s2.page.keyboard.press('Space');
            await tabTo(s2.page, s2.page.getByRole('button', { name: 'Save selected' }), { label: 'Save selected' });
            await s2.page.keyboard.press('Enter');
            const confirm2 = s2.page.getByRole('dialog');
            await confirm2.waitFor();
            await tabTo(s2.page, confirm2.locator('button:not([aria-label="Close"])').first(), { label: 'the confirming button' });
            await s2.page.keyboard.press('Enter');
            await until(() => s2.boundary.received(WRITE.saveLead) === 1, 5000);
            await moveTo(s2, ORGANIZATIONS.beta.name);
            b.g.release();
            await sleepQuiet();
            await s2.page.locator('h1').first().waitFor();
            assert(s2.boundary.received(WRITE.saveLead) === 1, `${s2.boundary.received(WRITE.saveLead)} saves were sent across the switch, not 1`);
            const after2 = await bodyText(s2.page);
            assert(!/Saving results|Saved results/i.test(after2) && !after2.includes('synthetic bakeries'), 'the new context shows the old context\'s save outcome or search');
            assert((await s2.page.locator('input[type="checkbox"]:checked').count()) === 0, 'a selection survived the switch');

            // S3: a read is held while the organization is switched; the old rows never appear.
            const r = heldOnce(GET.leads);
            const s3 = await session({ fixtures: { override: r.override } });
            await s3.page.goto(`${env.origin}/leads`);
            await s3.page.getByRole('status').filter({ hasText: /Loading/i }).first().waitFor();
            await moveTo(s3, ORGANIZATIONS.beta.name);
            r.g.release();
            await s3.page.locator('table').waitFor();
            await sleepQuiet();
            const after3 = await bodyText(s3.page);
            assert(after3.includes('synthetic-place-b1') && !after3.includes('synthetic-place-a1'), 'the Lead list after the switch is not exactly the new organization\'s');

            // S4: Sign out while a save is held and a note is typed: nothing is replayed, and the
            // old note and selection are gone when the person signs in again.
            const h = holding(WRITE.saveLead);
            const s4 = await session({ fixtures: { live: threeBusinesses(), override: h.override } });
            await runLiveSearch(env, s4);
            const boxes4 = s4.page.locator('section[aria-labelledby="search-results-heading"] input[type="checkbox"]');
            await tabTo(s4.page, boxes4.nth(0), { label: 'result 1' });
            await s4.page.keyboard.press('Space');
            await tabTo(s4.page, boxes4.nth(1), { label: 'result 2' });
            await s4.page.keyboard.press('Space');
            await tabTo(s4.page, s4.page.getByRole('button', { name: 'Save selected' }), { label: 'Save selected' });
            await s4.page.keyboard.press('Enter');
            const confirm4 = s4.page.getByRole('dialog');
            await confirm4.waitFor();
            await tabTo(s4.page, confirm4.locator('button:not([aria-label="Close"])').first(), { label: 'the confirming button' });
            await s4.page.keyboard.press('Enter');
            await until(() => s4.boundary.received(WRITE.saveLead) === 1, 5000);
            await tabTo(s4.page, s4.page.getByRole('button', { name: 'Sign out' }), { label: 'Sign out' });
            await s4.page.keyboard.press('Enter');
            await s4.page.getByRole('heading', { name: 'Sign in' }).waitFor();
            h.g.release();
            await sleepQuiet();
            assert(s4.boundary.received(WRITE.saveLead) === 1, `${s4.boundary.received(WRITE.saveLead)} saves were sent across the sign-out, not 1`);
            assert((await s4.page.getByRole('heading', { name: 'Sign in' }).count()) === 1, 'the held reply moved the signed-out page');
            assert(!/Saving results|synthetic bakeries/i.test(await s4.page.locator('body').innerText()), 'the signed-out page shows the old save or search');
            await s4.page.getByLabel('Email').fill(SYNTHETIC.email);
            await s4.page.getByLabel('Password').fill(SYNTHETIC.password);
            await s4.page.getByRole('button', { name: 'Sign in' }).click();
            await s4.page.locator('header button[aria-haspopup="dialog"]').waitFor();
            await open(env, s4, '/leads/0b0c0000-0000-4000-8000-00000000a201/edit', 'Edit');
            assert((await s4.page.getByLabel('Note').inputValue()) === '', 'the edit form shows a note typed before the sign-out');
            assert(s4.boundary.received(WRITE.saveLead) === 1, 'signing in again replayed a save');

            // S5: enveloped failures and network loss on writes are texts, never replayed; each
            // retry is the person's own activation.
            let updates = 0;
            let deletes = 0;
            const s5 = await session({
                fixtures: {
                    override: {
                        [WRITE.updateLead]: async (req, params, base) => (++updates === 1 ? failure(500, 'Synthetic failure.') : updates === 2 ? { abort: true } : base(req, params)),
                        [WRITE.deleteLead]: async (req, params, base) => (++deletes === 1 ? { abort: true } : deletes === 2 ? failure(500, 'Synthetic failure.') : base(req, params)),
                    },
                },
            });
            await open(env, s5, `/leads/${ALPHA_LEAD}/edit`, 'Edit');
            await s5.page.getByLabel('Note').fill('Synthetic kept note.');
            const save5 = s5.page.locator('form button[type="submit"]');
            for (const expected of [1, 2]) {
                await tabTo(s5.page, save5, { label: 'Save' });
                await s5.page.keyboard.press('Enter');
                await until(() => s5.boundary.received(WRITE.updateLead) === expected, 5000);
                await s5.page.getByRole('alert').waitFor();
                assert((await s5.page.getByRole('alert').innerText()).trim().length > 0, 'a failed update shows an empty alert');
                assert((await s5.page.getByLabel('Note').inputValue()) === 'Synthetic kept note.', 'a failed update dropped the typed note');
                await sleepQuiet();
                assert(s5.boundary.received(WRITE.updateLead) === expected, `the failed update was replayed: ${s5.boundary.received(WRITE.updateLead)} requests, expected ${expected}`);
            }
            await tabTo(s5.page, save5, { label: 'Save' });
            await s5.page.keyboard.press('Enter');
            await s5.page.waitForURL(`${env.origin}/leads/${ALPHA_LEAD}`);
            assert(s5.boundary.received(WRITE.updateLead) === 3, `${s5.boundary.received(WRITE.updateLead)} updates were sent, not 3`);

            await open(env, s5, `/leads/${ALPHA_LEAD_LONG}`, 'Saved business');
            for (const expected of [1, 2]) {
                await tabTo(s5.page, s5.page.getByRole('button', { name: 'Delete' }), { label: 'Delete' });
                await s5.page.keyboard.press('Enter');
                const dialog5 = s5.page.getByRole('dialog');
                await dialog5.waitFor();
                await tabTo(s5.page, dialog5.locator('button:not([aria-label="Close"])').first(), { label: 'the confirming button' });
                await s5.page.keyboard.press('Enter');
                await until(() => s5.boundary.received(WRITE.deleteLead) === expected, 5000);
                await s5.page.getByRole('alert').waitFor();
                await sleepQuiet();
                assert(s5.boundary.received(WRITE.deleteLead) === expected, `the failed delete was replayed: ${s5.boundary.received(WRITE.deleteLead)} requests, expected ${expected}`);
            }

            // S6: capability disabled states: no run is sent, no transform or discovery is offered.
            const s6 = await session({ fixtures: { capabilities: { canRunSearch: false }, live: threeBusinesses() } });
            await open(env, s6, '/searches/new', 'New search');
            await s6.page.getByRole('status').filter({ hasText: /not available/i }).first().waitFor();
            assert(await s6.page.getByRole('button', { name: 'Run search' }).isDisabled(), 'Run search is enabled while running is unavailable');
            await tabTo(s6.page, s6.page.getByLabel('Location'), { label: 'Location' });
            await s6.page.keyboard.type('Synthetic City');
            await s6.page.keyboard.press('Enter');
            await sleepQuiet();
            assert(s6.boundary.received(WRITE.run) === 0, 'Enter sent a run while running is unavailable');
            const s7 = await session({ fixtures: { capabilities: { canTransformLiveResults: false, canDiscoverSocialProfiles: false }, live: threeBusinesses() } });
            await runLiveSearch(env, s7);
            assert((await s7.page.locator('#live-filter-name').count()) === 0 && (await s7.page.locator('#live-sort').count()) === 0, 'filters or sorting are offered while transforms are unavailable');
            await tabTo(s7.page, s7.page.locator('button[aria-expanded][aria-controls]').first(), { label: 'View business' });
            await s7.page.keyboard.press('Enter');
            assert((await s7.page.getByRole('button', { name: /Discover social links/ }).count()) === 0, 'Discover is offered while social discovery is unavailable');
            assert(s7.boundary.received(WRITE.discover) === 0, 'a discovery was sent while it is unavailable');
        }),
    ]);

    // -----------------------------------------------------------------------------------------
    // R2-R3: what a keyboard user can reach with Search read-only, Lead read-only and Lead-only
    // grants is exactly what the grants allow; a Write control is neither shown nor reachable.
    defineCase(CASE.permitted, async (env) => [
        await check(env, CASE.permitted, '1280x800', async ({ session }) => {
            const absent = async (page, what, locator) => assert((await locator.count()) === 0, `${what} is shown`);

            // Search read-only in Alpha, Lead write: the Search list and a stored search offer
            // no run, rerun or new search; the Lead list offers New lead.
            const r = await session({ fixtures: { persona: 'searchReadOnly' } });
            await open(env, r, '/searches', 'Searches');
            await r.page.locator('table').waitFor();
            await absent(r.page, 'New search on the Search list', r.page.getByRole('link', { name: 'New search' }));
            const searchStops = await tabAround(r.page, 30);
            assert(!searchStops.some((x) => /New search|Run search|Rerun/.test(x)), `a Write control is reachable by Tab on the Search list: ${searchStops.join(' | ')}`);
            await open(env, r, `/searches/${ALPHA_SEARCH}`);
            await r.page.locator('#search-results-heading').waitFor();
            await absent(r.page, 'Rerun', r.page.getByRole('link', { name: 'Rerun' }));
            await absent(r.page, 'New search', r.page.getByRole('link', { name: 'New search' }));
            await absent(r.page, 'Run search', r.page.getByRole('button', { name: 'Run search' }));
            await absent(r.page, 'Discover social links', r.page.getByRole('button', { name: /Discover social links/ }));
            // A new-search address opened without the grant goes to the list.
            await r.page.goto(`${env.origin}/searches/new`);
            await r.page.waitForURL(`${env.origin}/searches`);
            assert(r.boundary.received(WRITE.run) === 0, 'a run was sent without the Search Write grant');
            // Lead write remains: the Lead list offers New lead, reached by Tab.
            await open(env, r, '/leads', 'Leads');
            await tabTo(r.page, r.page.getByRole('link', { name: 'New lead' }), { label: 'New lead' });

            // Writer in Beta: Search and Lead read only. No New lead, Edit or Delete anywhere.
            const b = await session({ fixtures: { persona: 'writer', active: 'beta' } });
            await open(env, b, '/leads', 'Leads');
            await b.page.locator('table').waitFor();
            await absent(b.page, 'New lead on a read-only Lead list', b.page.getByRole('link', { name: 'New lead' }));
            await open(env, b, '/searches', 'Searches');
            await absent(b.page, 'New search on a read-only Search list', b.page.getByRole('link', { name: 'New search' }));
            await open(env, b, '/leads/0b0c0000-0000-4000-8000-00000000b201', 'Saved business');
            await b.page.getByRole('link', { name: 'Leads' }).last().waitFor();
            await absent(b.page, 'Edit', b.page.getByRole('link', { name: 'Edit' }));
            await absent(b.page, 'Delete', b.page.getByRole('button', { name: 'Delete' }));
            const readStops = await tabAround(b.page, 25);
            assert(!readStops.some((x) => /Edit|Delete/.test(x)), `a Write control is reachable by Tab on a read-only Lead: ${readStops.join(' | ')}`);
            await b.page.goto(`${env.origin}/leads/0b0c0000-0000-4000-8000-00000000b201/edit`);
            await b.page.waitForURL(`${env.origin}/leads/0b0c0000-0000-4000-8000-00000000b201`);
            await b.page.goto(`${env.origin}/leads/new`);
            await b.page.waitForURL(`${env.origin}/leads`);
            for (const key of [WRITE.updateLead, WRITE.deleteLead, WRITE.saveLead, WRITE.run]) {
                assert(b.boundary.received(key) === 0, `${key} was sent in a read-only context`);
            }

            // Lead-only in Alpha: only Leads is offered, no Search is ever read, and the Lead
            // pages work by keyboard.
            const l = await session({ fixtures: { persona: 'leadOnly' } });
            await open(env, l, '/leads', 'Leads');
            await l.page.locator('table').waitFor();
            await absent(l.page, 'the Searches link', l.page.getByRole('navigation', { name: 'Main' }).getByRole('link', { name: 'Searches' }));
            await l.page.goto(`${env.origin}/searches`);
            await l.page.waitForURL(`${env.origin}/leads`);
            await absent(l.page, 'New lead without Search access', l.page.getByRole('link', { name: 'New lead' }));
            await l.page.goto(`${env.origin}/leads/new`);
            await l.page.waitForURL(`${env.origin}/leads`);
            await open(env, l, `/leads/${ALPHA_LEAD}`, 'Saved business');
            const problems = [];
            const leadDetail = `${env.origin}/leads/${ALPHA_LEAD}`;
            await tabTo(l.page, l.page.getByRole('link', { name: 'Edit' }), { label: 'Edit' });
            await follow(l.page, problems, 'Edit (Lead-only)', 'Enter', `${leadDetail}/edit`, l.page.getByLabel('Note'));
            assert(l.boundary.received(WRITE.updateLead) === 0, 'opening the edit form submitted it');
            await tabTo(l.page, l.page.getByLabel('Note'), { label: 'Note' });
            await l.page.keyboard.type('Synthetic lead-only note.');
            await l.page.keyboard.press('Enter');
            assert(l.boundary.received(WRITE.updateLead) === 0, 'Enter in the note submitted the form');
            await tabTo(l.page, l.page.locator('form button[type="submit"]'), { label: 'Save' });
            await follow(l.page, problems, 'Save (Lead-only)', 'Enter', leadDetail, l.page.getByRole('link', { name: 'Edit' }));
            assert(l.boundary.received(WRITE.updateLead) === 1, `${l.boundary.received(WRITE.updateLead)} updates were sent, not 1`);
            const searchCalls = l.boundary.arrived.filter((e) => e.path.startsWith('/api/searches'));
            assert(searchCalls.length === 0, `a Lead-only context read Search data: ${searchCalls.map((e) => `${e.method} ${e.path}`).join(', ')}`);
            assert(problems.length === 0, problems.join(' || '));
        }),
    ]);

    // -----------------------------------------------------------------------------------------
    // R4: opening, tabbing, Escape and Cancel of the bulk-save and Lead-delete dialogs.
    defineCase(CASE.dialog, async (env) => [
        await check(env, CASE.dialog, '1280x800', async ({ session }) => {
            // Bulk save, on a Search detail page with live results.
            const s = await session({ fixtures: { live: threeBusinesses() } });
            const { page, boundary } = s;
            await runLiveSearch(env, s);

            const checkbox = page.locator('section[aria-labelledby="search-results-heading"] input[type="checkbox"]').first();
            await tabTo(page, checkbox, { label: 'the first result checkbox' });
            await page.keyboard.press('Space');
            assert(await checkbox.isChecked(), 'Space did not select the result');
            assert(boundary.received(WRITE.saveLead) === 0, 'selecting a result sent a save');

            const trigger = page.getByRole('button', { name: 'Save selected' });
            await tabTo(page, trigger, { label: 'Save selected' });
            await page.keyboard.press('Enter');
            const dialog = page.getByRole('dialog');
            await dialog.waitFor();
            assert((await dialog.getAttribute('aria-modal')) === 'true', 'the dialog is not modal');
            const labelId = await dialog.getAttribute('aria-labelledby');
            assert(labelId && (await page.locator(`#${labelId}`).innerText()).trim().length > 0, 'the dialog has no visible title naming it');
            await waitFor(page, 'focus inside the bulk-save dialog', () => !!document.activeElement?.closest('[role="dialog"]'));

            // Tab and Shift+Tab cycle inside it.
            const forward = await tabAround(page, 7, { inside: true });
            assert(forward.length >= 2, 'Tab found fewer than two stops inside the dialog');
            await tabAround(page, 7, { backwards: true, inside: true });

            // Escape closes without a write and gives focus back to the trigger, still mounted.
            await page.keyboard.press('Escape');
            await dialog.waitFor({ state: 'detached' });
            assert(await isFocused(page, trigger), `after Escape, focus is on ${describe(await active(page))}, not Save selected`);
            assert(boundary.received(WRITE.saveLead) === 0, 'Escape sent a save');

            // Cancel closes the same way.
            await page.keyboard.press('Enter');
            await dialog.waitFor();
            await tabTo(page, dialog.getByRole('button', { name: 'Cancel' }), { label: 'Cancel in the bulk-save dialog' });
            await page.keyboard.press('Enter');
            await dialog.waitFor({ state: 'detached' });
            assert(await isFocused(page, trigger), `after Cancel, focus is on ${describe(await active(page))}, not Save selected`);
            await quiet(boundary);
            assert(boundary.received(WRITE.saveLead) === 0, 'Cancel sent a save');
            assert(boundary.received(WRITE.run) === 1, 'more than the one explicit run was sent');

            // Lead deletion, on a Lead detail page.
            const l = await session();
            await open(env, l, `/leads/${ALPHA_LEAD}`, 'Saved business');
            const lp = l.page;
            const remove = lp.getByRole('button', { name: 'Delete' });
            await tabTo(lp, remove, { label: 'Delete' });
            await lp.keyboard.press('Enter');
            const confirm = lp.getByRole('dialog');
            await confirm.waitFor();
            await waitFor(lp, 'focus inside the delete dialog', () => !!document.activeElement?.closest('[role="dialog"]'));
            await tabAround(lp, 5, { inside: true });
            await tabAround(lp, 5, { backwards: true, inside: true });
            await lp.keyboard.press('Escape');
            await confirm.waitFor({ state: 'detached' });
            assert(await isFocused(lp, remove), `after Escape, focus is on ${describe(await active(lp))}, not Delete`);

            await lp.keyboard.press('Enter');
            await confirm.waitFor();
            await tabTo(lp, confirm.getByRole('button', { name: 'Cancel' }), { label: 'Cancel in the delete dialog' });
            await lp.keyboard.press('Enter');
            await confirm.waitFor({ state: 'detached' });
            assert(await isFocused(lp, remove), `after Cancel, focus is on ${describe(await active(lp))}, not Delete`);
            await quiet(l.boundary);
            assert(l.boundary.received(WRITE.deleteLead) === 0, 'Escape or Cancel sent a delete');

            // Confirm sends exactly the one explicit delete; the trigger is gone with the lead, so
            // focus goes to the destination page's heading.
            await lp.keyboard.press('Enter');
            await confirm.waitFor();
            await tabTo(lp, confirm.getByRole('button', { name: /^Delete/ }), { label: 'the confirming Delete' });
            await lp.keyboard.press('Enter');
            await lp.waitForURL(`${env.origin}/leads`);
            await lp.locator('h1', { hasText: 'Leads' }).waitFor();
            await waitFor(lp, 'focus on the destination heading', () => document.activeElement?.tagName === 'H1');
            assert(l.boundary.received(WRITE.deleteLead) === 1, `${l.boundary.received(WRITE.deleteLead)} deletes were sent, not 1`);
        }),
    ]);

    // -----------------------------------------------------------------------------------------
    // R4: Confirm, and repeated activation while the write is busy, send only the intended write.
    defineCase(CASE.busy, async (env) => [
        await check(env, CASE.busy, '1280x800', async ({ session }) => {
            // Bulk save of two selected results; the first save's answer is held.
            const held = gate();
            const s = await session({
                fixtures: {
                    live: threeBusinesses(),
                    override: { [WRITE.saveLead]: async (req, params, base) => { await held.promise; return base(req, params); } },
                },
            });
            const { page, boundary } = s;
            await runLiveSearch(env, s);
            const boxes = page.locator('section[aria-labelledby="search-results-heading"] input[type="checkbox"]');
            await tabTo(page, boxes.nth(0), { label: 'the first result checkbox' });
            await page.keyboard.press('Space');
            await tabTo(page, boxes.nth(2), { label: 'the third result checkbox' });
            await page.keyboard.press('Space');

            const trigger = page.getByRole('button', { name: 'Save selected' });
            await tabTo(page, trigger, { label: 'Save selected' });
            await page.keyboard.press('Enter');
            const dialog = page.getByRole('dialog');
            await dialog.waitFor();
            await tabTo(page, dialog.getByRole('button', { name: /^Save/ }).first(), { label: 'the confirming Save' });
            assert(boundary.received(WRITE.saveLead) === 0, 'opening the confirmation sent a save');

            // Three activations in a row: Enter, Enter, Space.
            await page.keyboard.press('Enter');
            await page.keyboard.press('Enter');
            await page.keyboard.press('Space');
            await until(() => boundary.received(WRITE.saveLead) >= 1, 5000);
            await sleep(600);
            assert(boundary.received(WRITE.saveLead) === 1, `${boundary.received(WRITE.saveLead)} saves were dispatched while the first was held, not 1`);
            const busy = page.getByRole('button', { name: /^Saving/ });
            const busyTrigger = page.getByRole("button", { name: /^(Save selected|Saving)/ });
            assert(await busy.count() >= 1, "the page shows no busy state while the save is held");
            assert(await busyTrigger.getAttribute('aria-busy') === 'true' || await busyTrigger.isDisabled(), 'Save selected is neither busy nor disabled while saving');
            // Activating the busy trigger or pressing Enter anywhere sends nothing more.
            await busyTrigger.click({ force: true, timeout: 2000 }).catch(() => {});
            await page.keyboard.press('Enter');
            await sleep(300);
            assert(boundary.received(WRITE.saveLead) === 1, 'activating the page while saving dispatched another save');

            held.release();
            await page.locator('#lead-batch-heading').waitFor();
            await until(() => boundary.received(WRITE.saveLead) >= 2, 5000);
            await sleep(600);
            const ranks = boundary.arrived.filter((e) => e.key === WRITE.saveLead).map((e) => e.body?.rank).sort();
            assert(JSON.stringify(ranks) === '[1,3]', `the saves were for ranks ${JSON.stringify(ranks)}, not exactly the selected [1,3]`);

            // Lead deletion: the confirming button is disabled while its request is held.
            const heldDelete = gate();
            const l = await session({
                fixtures: { override: { [WRITE.deleteLead]: async (req, params, base) => { await heldDelete.promise; return base(req, params); } } },
            });
            const lp = l.page;
            await open(env, l, `/leads/${ALPHA_LEAD}`, 'Saved business');
            await tabTo(lp, lp.getByRole('button', { name: 'Delete' }), { label: 'Delete' });
            await lp.keyboard.press('Enter');
            const confirm = lp.getByRole('dialog');
            await confirm.waitFor();
            const sure = confirm.locator('button:not([aria-label="Close"])').first();
            await tabTo(lp, sure, { label: 'the confirming Delete' });
            await lp.keyboard.press('Enter');
            await lp.keyboard.press('Enter');
            await lp.keyboard.press('Space');
            await until(() => l.boundary.received(WRITE.deleteLead) >= 1, 5000);
            await sleep(600);
            assert(l.boundary.received(WRITE.deleteLead) === 1, `${l.boundary.received(WRITE.deleteLead)} deletes were dispatched while the first was held, not 1`);
            assert(await sure.isDisabled(), 'the confirming button stays enabled while its delete is held');
            assert(await confirm.locator('button:not([aria-label="Close"])').nth(1).isDisabled(), 'Cancel stays enabled while the delete is held');
            heldDelete.release();
            await lp.waitForURL(`${env.origin}/leads`);
            await sleep(300);
            assert(l.boundary.received(WRITE.deleteLead) === 1, 'a delete was replayed after the held answer arrived');

            // Lead edit: Save changes while its update is held.
            const heldUpdate = gate();
            const e = await session({
                fixtures: { override: { [WRITE.updateLead]: async (req, params, base) => { await heldUpdate.promise; return base(req, params); } } },
            });
            const ep = e.page;
            await open(env, e, `/leads/${ALPHA_LEAD}/edit`, 'Edit');
            const save = ep.locator('form button[type="submit"]');
            await tabTo(ep, save, { label: 'Save changes' });
            await ep.keyboard.press('Enter');
            await ep.keyboard.press('Enter');
            await ep.keyboard.press('Space');
            await until(() => e.boundary.received(WRITE.updateLead) >= 1, 5000);
            await sleep(600);
            assert(e.boundary.received(WRITE.updateLead) === 1, `${e.boundary.received(WRITE.updateLead)} updates were dispatched while the first was held, not 1`);
            heldUpdate.release();
            await ep.waitForURL(`${env.origin}/leads/${ALPHA_LEAD}`);
            await sleep(300);
            assert(e.boundary.received(WRITE.updateLead) === 1, 'an update was replayed after the held answer arrived');
        }),
    ]);
}
