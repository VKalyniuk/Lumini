// LeadGen ui-check (spec LG-019): keyboard, focus, dynamic-state and layout regression checks of
// the LeadGen Web client in a real browser.
//
// Headless system Chrome (channel "chrome", nothing downloaded) opens the real built client that a
// running LeadGen BFF serves on a loopback address. Each check gets a fresh browser context with
// service workers blocked and one request boundary installed before its first navigation:
//   - GET/HEAD requests for the configured origin's static assets and SPA documents reach the BFF,
//     without redirects (a redirect is refused, never followed);
//   - every /auth and /api request is answered by an exact method-and-path fixture from
//     fixtures.mjs, or aborted and recorded as a missing fixture;
//   - everything else - another origin, a write to a static path, a WebSocket - is aborted and
//     recorded.
// A recorded violation fails the check unless the check itself expected it. Nothing is ever sent
// through to the services, and no production credential exists here: the one session token is
// synthetic and stays in the check's own browser profile.
//
// The runner's own cases are below; the browser journeys (keyboard, dialog, dynamic-state, layout,
// zoom and context-change cases) are in journeys.mjs and register over this runner. The client's
// one piece of deployment configuration, /appsettings.json (the public notice addresses), is
// answered from the fixtures too, so the client offers a run and live content.
//
// Evidence (R8): out/report.json (case id, viewport, outcome, message, screenshot path; with the
// report's commit, environment and scope) and out/screenshots/<case>-<viewport>.png of each
// failure. Messages are sanitized: no token, password, authorization header or query string. No
// trace, HAR, video, storage dump or response body is written. out/ is ignored by git.
//
// Usage (from this directory, with the BFF already running - see README.md):
//   npm ci
//   npm run check -- --base-url http://127.0.0.1:5321
//   npm run check -- --base-url http://127.0.0.1:5321 --case <exact case id> [--case <id> ...]
// Options:
//   --base-url <url>        required; must resolve only to loopback addresses
//   --case <id>             repeatable; an explicit development subset. The report is "partial",
//                           and a partial success never satisfies the slice's acceptance
//   --manual-report <path>  manual evidence (README.md, Manual report) for cases that cannot be
//                           automated; validated for provenance, never turned into an automated Pass
//   --out <dir>             where the evidence goes (default: ./out); emptied first, but only if it
//                           is empty or was written by this tool
//   --headed                a visible browser instead of headless
// Exit code: 0 every selected case passed; 1 a case failed, was not run or is missing; 2 setup
// failure (arguments, browser, target, fixtures, manual report or output directory).

import { spawn, execSync } from 'node:child_process';
import { lookup } from 'node:dns/promises';
import { existsSync, mkdirSync, mkdtempSync, readdirSync, readFileSync, rmSync, statSync, writeFileSync } from 'node:fs';
import { isIP } from 'node:net';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { registerJourneys } from './journeys.mjs';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const OUTPUT_MARKER = '.ui-check-output';

// ---------------------------------------------------------------------------------------------
// The required case manifest (spec LG-019, Acceptance). A full run requires every case to be
// implemented and to pass; a case listed here with no implementation is reported Missing.
// manualFallback: the case may answer Not run when the browser cannot automate it, and then only a
// validated manual result (--manual-report) can stand in - as ManualPass, never as Pass.

export const MANIFEST = [
    { id: 'Keyboard_SearchToLeadJourney_RequiresExplicitActivation', requirement: 'R3' },
    { id: 'Keyboard_ReadOnlyAndLeadOnlyContexts_ShowOnlyPermittedActions', requirement: 'R2-R3' },
    { id: 'Dialog_OpenTabEscapeAndCancel_PreservesFocusWithoutWriting', requirement: 'R4' },
    { id: 'Dialog_ConfirmWhileBusy_DispatchesOnlyOneIntendedWrite', requirement: 'R4' },
    { id: 'DynamicStates_ErrorsAndOutcomes_HaveLabelsRelationshipsAndText', requirement: 'R5' },
    { id: 'DynamicStates_FilteredSelection_KeepsCountAndMeaningfulFocus', requirement: 'R5' },
    { id: 'Layout_LongContentAcrossViewports_KeepsControlsAndNoticesReachable', requirement: 'R6' },
    { id: 'Layout_ZoomedDialogAndErrors_RemainsOperable', requirement: 'R6', manualFallback: true },
    { id: 'ContextChange_DelayedReplies_DiscardsOldContentWithoutWriteReplay', requirement: 'R7' },
    { id: 'Runner_UnexpectedNetworkOrMissingFixture_FailsWithoutExternalWork', requirement: 'R1-R2' },
    { id: 'Runner_FailedCase_ProducesSanitizedEvidenceAndNonzeroExit', requirement: 'R8' },
];

// Implementations by case id. Each takes the run's environment and returns its results.
const CASES = new Map();

function defineCase(id, run) {
    if (!MANIFEST.some((c) => c.id === id)) throw new Error(`case ${id} is not in the manifest`);
    CASES.set(id, run);
}

// The runner's own self-test probes, reachable only through --probe: never part of a manifest run.
const PROBES = new Map();

// ---------------------------------------------------------------------------------------------
// Arguments.

class SetupFailure extends Error {}

class CheckFailure extends Error {}

function assert(condition, message) {
    if (!condition) throw new CheckFailure(message);
}

const USAGE = 'usage: npm run check -- --base-url <loopback url> [--case <id> ...] [--manual-report <path>] [--out <dir>] [--headed]';

export function parseArguments(argv) {
    const options = { cases: [], headed: false };
    const value = (i, name) => {
        if (i + 1 >= argv.length || argv[i + 1].startsWith('--')) throw new SetupFailure(`${name} needs a value. ${USAGE}`);
        return argv[i + 1];
    };
    for (let i = 0; i < argv.length; i++) {
        const name = argv[i];
        switch (name) {
            case '--base-url': options.baseUrl = value(i, name); i++; break;
            case '--case': options.cases.push(value(i, name)); i++; break;
            case '--manual-report': options.manualReport = value(i, name); i++; break;
            case '--out': options.out = value(i, name); i++; break;
            case '--probe': options.probe = value(i, name); i++; break;
            case '--headed': options.headed = true; break;
            default: throw new SetupFailure(`unknown argument ${name}. ${USAGE}`);
        }
    }
    if (!options.baseUrl) throw new SetupFailure(`--base-url is required. ${USAGE}`);
    options.cases = [...new Set(options.cases)];
    for (const id of options.cases) {
        if (!MANIFEST.some((c) => c.id === id)) throw new SetupFailure(`--case ${id} is not a case of the manifest`);
    }
    if (options.probe && options.cases.length > 0) throw new SetupFailure('--probe and --case cannot be combined');
    return options;
}

function isLoopbackAddress(address) {
    if (isIP(address) === 4) return address.startsWith('127.');
    if (isIP(address) === 6) return address === '::1' || /^::ffff:127\./i.test(address);
    return false;
}

// The target is refused before any browser starts unless every address it resolves to is a
// loopback one: this mock mode never drives a shared or deployed environment.
export async function loopbackOrigin(baseUrl) {
    let url;
    try {
        url = new URL(baseUrl);
    } catch {
        throw new SetupFailure(`--base-url ${baseUrl} is not a URL`);
    }
    if (url.protocol !== 'http:' && url.protocol !== 'https:') throw new SetupFailure(`--base-url must be http or https, not ${url.protocol}`);
    if (url.username || url.password) throw new SetupFailure('--base-url must not carry credentials');
    if ((url.pathname !== '/' && url.pathname !== '') || url.search || url.hash) throw new SetupFailure('--base-url must be an origin, with no path, query or fragment');
    const host = url.hostname.replace(/^\[|\]$/g, '');
    let addresses;
    if (isIP(host)) {
        addresses = [host];
    } else {
        try {
            addresses = (await lookup(host, { all: true })).map((a) => a.address);
        } catch {
            throw new SetupFailure(`--base-url host ${host} does not resolve`);
        }
    }
    if (addresses.length === 0 || !addresses.every(isLoopbackAddress)) {
        throw new SetupFailure(`--base-url host ${host} resolves to ${addresses.join(', ') || 'nothing'}; only loopback targets are allowed`);
    }
    return url.origin;
}

// ---------------------------------------------------------------------------------------------
// Sanitizing (R8). Everything the runner writes or prints about a case passes through here.

let knownSecrets = [];

export function sanitize(text, secrets = knownSecrets) {
    let s = String(text ?? '');
    for (const secret of secrets) {
        if (secret) s = s.split(secret).join('[redacted]');
    }
    s = s.replace(/\b(bearer)\s+[^\s"',;]+/gi, '$1 [redacted]');
    s = s.replace(/("?authorization"?\s*[:=]\s*)("[^"]*"|[^\s,;]+)/gi, '$1[redacted]');
    s = s.replace(/("?(?:token|password)"?\s*[:=]\s*)("[^"]*"|[^\s,;]+)/gi, '$1[redacted]');
    s = s.replace(/((?:https?|wss?):\/\/[^\s?#"'<>]+)\?[^\s#"'<>]*/gi, '$1?[query removed]');
    s = s.replace(/\s+/g, ' ').trim();
    return s.length > 600 ? `${s.slice(0, 597)}...` : s;
}

// ---------------------------------------------------------------------------------------------
// Manual evidence (Contracts: --manual-report). Schema: commit, environment, browserVersion,
// capturedAt, operator, cases[{ caseId, outcome, evidence, zoomPercent, cssViewport }].

const MANUAL_OUTCOMES = ['Pass', 'Fail', 'NotRun'];
const ZOOM_CASE = 'Layout_ZoomedDialogAndErrors_RemainsOperable';

export function readManualReport(file) {
    let raw;
    try {
        raw = JSON.parse(readFileSync(file, 'utf8'));
    } catch (e) {
        throw new SetupFailure(`--manual-report ${path.basename(file)} cannot be read as JSON: ${e.message}`);
    }
    const problems = [];
    const text = (v) => typeof v === 'string' && v.trim().length > 0;
    for (const field of ['commit', 'environment', 'browserVersion', 'capturedAt', 'operator']) {
        if (!text(raw?.[field])) problems.push(`${field} is missing`);
    }
    if (text(raw?.capturedAt) && Number.isNaN(Date.parse(raw.capturedAt))) problems.push('capturedAt is not a date');
    if (!Array.isArray(raw?.cases) || raw.cases.length === 0) problems.push('cases is missing or empty');
    for (const [i, c] of (Array.isArray(raw?.cases) ? raw.cases : []).entries()) {
        if (!text(c?.caseId)) problems.push(`cases[${i}].caseId is missing`);
        if (!MANUAL_OUTCOMES.includes(c?.outcome)) problems.push(`cases[${i}].outcome must be one of ${MANUAL_OUTCOMES.join(', ')}`);
        if (c?.outcome !== 'NotRun' && !text(c?.evidence)) problems.push(`cases[${i}].evidence is missing`);
        if (c?.zoomPercent !== undefined && c?.zoomPercent !== null && typeof c.zoomPercent !== 'number') problems.push(`cases[${i}].zoomPercent is not a number`);
        if (c?.cssViewport !== undefined && c?.cssViewport !== null && !validViewport(c.cssViewport)) problems.push(`cases[${i}].cssViewport must be { width, height } in CSS pixels`);
    }
    if (problems.length > 0) throw new SetupFailure(`--manual-report is not valid: ${problems.join('; ')}`);
    return raw;
}

function validViewport(v) {
    return v && Number.isInteger(v.width) && Number.isInteger(v.height) && v.width > 0 && v.height > 0;
}

// Whether the manual report was captured on this revision and environment. A mismatch keeps every
// manual result out: evidence from another build says nothing about this one.
export function manualProvenance(manual, run) {
    const problems = [];
    const sha = String(manual.commit).trim().toLowerCase();
    if (!run.commitSha || sha.length < 7 || !run.commitSha.startsWith(sha)) problems.push(`commit ${manual.commit} does not match ${run.commitSha ?? 'unknown'}`);
    if (run.dirty) problems.push('the working tree has changes, so no commit identifies what was checked');
    if (manual.environment !== run.environment) problems.push(`environment "${manual.environment}" does not match "${run.environment}"`);
    if (manual.browserVersion !== run.browserVersion) problems.push(`browserVersion ${manual.browserVersion} does not match ${run.browserVersion}`);
    return problems;
}

// The manual stand-in for a case that answered Not run. Never Pass: ManualPass at best.
export function manualResultFor(caseId, manual, provenanceProblems) {
    const notRun = (message) => ({ caseId, viewport: 'manual', outcome: 'NotRun', message, screenshotPath: null, source: 'manual' });
    if (!manual) return notRun('not automated; attach the required manual result with --manual-report');
    if (provenanceProblems.length > 0) return notRun(`manual report rejected: ${provenanceProblems.join('; ')}`);
    const entry = manual.cases.find((c) => c.caseId === caseId);
    if (!entry) return notRun('the manual report has no result for this case');
    const viewport = validViewport(entry.cssViewport) ? `${entry.cssViewport.width}x${entry.cssViewport.height}` : 'manual';
    if (entry.outcome === 'NotRun') return notRun('the manual result is Not run');
    if (entry.outcome === 'Fail') return { caseId, viewport, outcome: 'Fail', message: `manual: ${sanitize(entry.evidence)}`, screenshotPath: null, source: 'manual' };
    if (caseId === ZOOM_CASE) {
        if (entry.zoomPercent !== 200) return notRun(`the manual result records ${entry.zoomPercent ?? 'no'} percent zoom, not 200`);
        if (!validViewport(entry.cssViewport)) return notRun('the manual result records no resulting CSS viewport');
    }
    return { caseId, viewport, outcome: 'ManualPass', message: `manual (${sanitize(manual.operator)}, ${manual.capturedAt}): ${sanitize(entry.evidence)}`, screenshotPath: null, source: 'manual' };
}

// ---------------------------------------------------------------------------------------------
// The outcome of a run.

export function exitCodeFor(results, selected) {
    const ok = (r) => r.outcome === 'Pass' || r.outcome === 'ManualPass';
    const covered = selected.every((id) => results.some((r) => r.caseId === id));
    return covered && results.length > 0 && results.every(ok) ? 0 : 1;
}

function revision() {
    try {
        const sha = execSync('git rev-parse HEAD', { cwd: HERE, encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] }).trim();
        const dirty = execSync('git status --porcelain', { cwd: HERE, encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] }).trim().length > 0;
        return { commitSha: sha, dirty };
    } catch {
        return { commitSha: null, dirty: false };
    }
}

export function environmentLabel() {
    return `${os.platform()} ${os.release()} ${os.arch()}`;
}

// The output directory is emptied, but only when it is empty or carries this tool's marker:
// --out never deletes somebody else's files.
function prepareOutput(dir) {
    if (existsSync(dir)) {
        if (!statSync(dir).isDirectory()) throw new SetupFailure(`--out ${dir} is not a directory`);
        const entries = readdirSync(dir);
        if (entries.length > 0 && !entries.includes(OUTPUT_MARKER)) throw new SetupFailure(`--out ${dir} is not empty and was not written by this tool`);
        rmSync(dir, { recursive: true, force: true });
    }
    mkdirSync(path.join(dir, 'screenshots'), { recursive: true });
    writeFileSync(path.join(dir, OUTPUT_MARKER), 'LeadGen ui-check output (spec LG-019); emptied on every run.\n');
}

// ---------------------------------------------------------------------------------------------
// The request boundary (Contracts). Installed on the context before its first page exists.

const isFixturePath = (pathname) => {
    let p = pathname;
    try {
        p = decodeURIComponent(pathname);
    } catch {
        // An undecodable path is judged as written.
    }
    p = p.toLowerCase();
    return p === '/auth' || p.startsWith('/auth/') || p === '/api' || p.startsWith('/api/');
};

async function installBoundary(context, origin, fixtures) {
    const log = [];
    const violations = [];
    // Every fixture request at the moment it arrives, before its (possibly gated) answer: the
    // place to count a write that was dispatched, answered or not.
    const arrived = [];
    const block = async (route, entry) => {
        log.push({ ...entry, kind: 'blocked' });
        violations.push(entry);
        await route.abort('blockedbyclient').catch(() => {});
    };

    await context.route('**/*', async (route) => {
        const request = route.request();
        const method = request.method();
        let url;
        try {
            url = new URL(request.url());
        } catch {
            return block(route, { reason: 'unparsable-url', method, path: '?' });
        }
        if (url.origin !== origin) {
            return block(route, { reason: 'external-origin', method, path: `${url.protocol}//${url.host}${url.pathname}` });
        }

        if (isFixturePath(url.pathname)) {
            const hit = fixtures.resolve(method, url.pathname);
            if (!hit) return block(route, { reason: 'missing-fixture', method, path: url.pathname });
            const authorized = fixtures.authorizes(await request.headerValue('authorization'));
            let body = null;
            const data = request.postData();
            if (data) {
                try {
                    body = JSON.parse(data);
                } catch {
                    body = null;
                }
            }
            arrived.push({ key: hit.route.key, method, path: url.pathname, search: url.search, body });
            let answer;
            if (url.pathname.toLowerCase().startsWith('/api/') && !authorized) {
                // What the BFF answers a request with no session behind it.
                answer = { status: 401 };
            } else {
                answer = await hit.route.handle({ method, path: url.pathname, query: url.searchParams, authorized, body }, hit.params);
            }
            log.push({ kind: 'fixture', key: hit.route.key, method, path: url.pathname, search: url.search, status: answer.status ?? 'aborted' });
            if (answer.abort) {
                // Network loss: the request never gets an answer.
                await route.abort('connectionfailed').catch(() => {});
                return;
            }
            await route.fulfill({
                status: answer.status,
                contentType: answer.json === undefined ? undefined : 'application/json; charset=utf-8',
                body: answer.json === undefined ? '' : JSON.stringify(answer.json),
            }).catch(() => {});
            return;
        }

        if (method !== 'GET' && method !== 'HEAD') {
            return block(route, { reason: 'write-to-static', method, path: url.pathname });
        }

        // The client's one piece of deployment configuration, the public notice addresses, is
        // test data too: the built file carries none, and without them the client offers no run
        // and no live content. Answered here, never passed through (spec LG-011, R7).
        if (url.pathname === '/appsettings.json' && fixtures.appSettings) {
            log.push({ kind: 'fixture', key: 'GET /appsettings.json', method, path: url.pathname, search: '', status: 200 });
            await route.fulfill({ status: 200, contentType: 'application/json; charset=utf-8', body: JSON.stringify(fixtures.appSettings) }).catch(() => {});
            return;
        }

        // A static asset or SPA document: fetched from the BFF without the page's credentials and
        // without following a redirect, which could lead anywhere.
        const headers = { ...request.headers() };
        delete headers.authorization;
        delete headers.cookie;
        let response;
        try {
            response = await route.fetch({ headers, maxRedirects: 0 });
        } catch {
            // The page or its context closed while the asset was in flight.
            return;
        }
        if (response.status() >= 300 && response.status() < 400) {
            await response.dispose().catch(() => {});
            return block(route, { reason: 'redirect', method, path: url.pathname });
        }
        log.push({ kind: 'static', method, path: url.pathname, status: response.status() });
        await route.fulfill({ response }).catch(() => {});
    });

    await context.routeWebSocket(/.*/, (ws) => {
        let where = '?';
        try {
            const u = new URL(ws.url());
            where = `${u.protocol}//${u.host}${u.pathname}`;
        } catch {
            // Recorded as unknown.
        }
        const entry = { reason: 'websocket', method: 'WS', path: where };
        log.push({ ...entry, kind: 'blocked' });
        violations.push(entry);
        ws.close({ code: 1008, reason: 'blocked by ui-check' });
    });

    return {
        log,
        violations,
        arrived,
        expected: [],
        /** Requests that reached the fixture boundary for a route key, answered or not. */
        received(key) {
            return arrived.filter((e) => e.key === key).length;
        },
        /** Fixture answers for one route key ("GET /api/users/me"). */
        count(key) {
            return log.filter((e) => e.kind === 'fixture' && e.key === key).length;
        },
        /** Marks violations a check provoked on purpose; whatever remains fails the check. */
        expect(predicate) {
            for (const v of violations) if (predicate(v) && !this.expected.includes(v)) this.expected.push(v);
        },
        unexpected() {
            return violations.filter((v) => !this.expected.includes(v));
        },
    };
}

// ---------------------------------------------------------------------------------------------
// Running one check: fresh contexts, cleanup always, a screenshot and a sanitized message on
// failure, and any unexpected boundary violation as a failure of its own.

async function check(env, caseId, viewport, body) {
    const sessions = [];
    const session = async (options = {}) => {
        const size = options.viewport ?? parseViewport(viewport);
        const { createFixtures, SYNTHETIC, SESSION_STORAGE_KEY } = env.fixtureModule;
        const fixtures = createFixtures(options.fixtures);
        const signedIn = options.fixtures?.signedIn ?? true;
        let context;
        let userDataDir = null;
        if (options.zoomPercent) {
            // Actual browser zoom: a fresh profile whose default page zoom is set, so the browser
            // itself zooms every page (innerWidth halves at 200 percent, devicePixelRatio
            // doubles). No device-scale emulation and no CSS transform stands in for it.
            userDataDir = mkdtempSync(path.join(os.tmpdir(), 'leadgen-ui-check-zoom-'));
            mkdirSync(path.join(userDataDir, 'Default'), { recursive: true });
            const level = Math.log(options.zoomPercent / 100) / Math.log(1.2);
            writeFileSync(path.join(userDataDir, 'Default', 'Preferences'), JSON.stringify({ partition: { default_zoom_level: { x: level } } }));
            context = await env.playwright.chromium.launchPersistentContext(userDataDir, {
                channel: 'chrome',
                headless: !env.headed,
                viewport: null,
                serviceWorkers: 'block',
                acceptDownloads: false,
                args: [`--window-size=${size.width},${size.height}`],
            });
            if (signedIn) {
                await context.addInitScript(([origin, key, token]) => {
                    if (location.origin === origin) localStorage.setItem(key, token);
                }, [env.origin, SESSION_STORAGE_KEY, SYNTHETIC.token]);
            }
        } else {
            context = await env.browser.newContext({
                viewport: size,
                serviceWorkers: 'block',
                acceptDownloads: false,
                storageState: {
                    cookies: [],
                    origins: signedIn ? [{ origin: env.origin, localStorage: [{ name: SESSION_STORAGE_KEY, value: SYNTHETIC.token }] }] : [],
                },
            });
        }
        const s = { context, fixtures, page: null, boundary: null, userDataDir };
        sessions.push(s);
        s.boundary = await installBoundary(context, env.origin, fixtures);
        s.page = options.zoomPercent ? (context.pages()[0] ?? await context.newPage()) : await context.newPage();
        s.page.setDefaultTimeout(env.timeoutMs);
        // Unhandled exceptions of the client (a null element passed to a script, a throwing
        // component) as the page reports them; a journey asserts there were none.
        s.clientErrors = [];
        s.page.on('console', (m) => {
            if (m.type() === 'error' && /Unhandled exception/.test(m.text())) s.clientErrors.push(m.text().split('\n').slice(0, 2).join(' ').slice(0, 300));
        });
        s.page.on('pageerror', (e) => s.clientErrors.push(`pageerror: ${String(e.message).slice(0, 300)}`));
        return s;
    };

    let result;
    try {
        await body({ session, assert });
        const unexpected = sessions.flatMap((s) => s.boundary.unexpected());
        assert(unexpected.length === 0, `request boundary: ${unexpected.map((v) => `${v.reason} ${v.method} ${v.path}`).join('; ')}`);
        result = { caseId, viewport, outcome: 'Pass', message: '', screenshotPath: null, source: 'automated' };
    } catch (e) {
        const message = sanitize(e instanceof CheckFailure ? e.message : `${e?.name ?? 'Error'}: ${e?.message ?? e}`);
        let screenshotPath = null;
        const page = sessions.map((s) => s.page).filter((p) => p && !p.isClosed()).at(-1);
        if (page) {
            const relative = `screenshots/${caseId}-${viewport}.png`.replace(/[^A-Za-z0-9_./-]/g, '_');
            try {
                await page.screenshot({ path: path.join(env.out, relative), fullPage: true, timeout: 10000 });
                screenshotPath = relative;
            } catch {
                // A page that cannot be captured still fails; only the picture is missing.
            }
        }
        result = { caseId, viewport, outcome: 'Fail', message, screenshotPath, source: 'automated' };
    } finally {
        for (const s of sessions) {
            await s.context.close().catch(() => {});
            if (s.userDataDir) {
                try {
                    rmSync(s.userDataDir, { recursive: true, force: true, maxRetries: 5, retryDelay: 200 });
                } catch {
                    // A profile directory still held by the closing browser is left to the temp cleaner.
                }
            }
        }
    }
    return result;
}

function parseViewport(label) {
    const m = /^(\d+)x(\d+)$/.exec(label);
    return m ? { width: Number(m[1]), height: Number(m[2]) } : { width: 1280, height: 800 };
}

// Waits until predicate() is true, polling; false on timeout.
async function until(predicate, timeoutMs, stepMs = 100) {
    const end = Date.now() + timeoutMs;
    while (Date.now() < end) {
        if (predicate()) return true;
        await new Promise((r) => setTimeout(r, stepMs));
    }
    return predicate();
}

// ---------------------------------------------------------------------------------------------
// Runner cases (task 1).

// R1-R2: the real client's own call without a fixture, a call to another origin, a write to a
// static path, an /auth route that does not exist and a WebSocket are each aborted at the boundary
// and recorded; nothing but GET/HEAD static requests reaches the BFF; and the same violations,
// unexpected, fail a check.
defineCase('Runner_UnexpectedNetworkOrMissingFixture_FailsWithoutExternalWork', async (env) => [
    await check(env, 'Runner_UnexpectedNetworkOrMissingFixture_FailsWithoutExternalWork', '1280x800', async ({ session }) => {
        const omitted = 'GET /api/searches/capabilities';
        const s = await session({ fixtures: { omit: [omitted] } });
        const { page, boundary } = s;

        // The new-Search form asks for the capabilities before it offers a run (LG-011).
        await page.goto(`${env.origin}/searches/new`);
        const missing = (v) => v.reason === 'missing-fixture' && v.method === 'GET' && v.path === '/api/searches/capabilities';
        assert(await until(() => boundary.violations.some(missing), env.timeoutMs), 'the client never asked for /api/searches/capabilities, so the missing fixture was not exercised');
        assert(boundary.count('GET /auth/session') >= 1, 'the session bootstrap was not answered by its fixture');
        assert(boundary.count('GET /api/users/me') >= 1, 'the current user was not answered by its fixture');
        assert(boundary.log.some((e) => e.kind === 'static' && /\/_framework\/blazor\.webassembly(\.[^/]*)?\.js$/.test(e.path)), 'the built client was not loaded from the BFF');

        const wsOrigin = env.origin.replace(/^http/, 'ws');
        const outcomes = await page.evaluate(async (ws) => {
            const settle = (promise) => promise.then((r) => `answered ${r.status}`, () => 'blocked');
            const socket = await new Promise((resolve) => {
                const w = new WebSocket(`${ws}/ui-check-socket`);
                const timer = setTimeout(() => resolve('timeout'), 5000);
                w.onopen = () => { clearTimeout(timer); w.onclose = () => resolve('closed after open'); };
                w.onerror = () => { clearTimeout(timer); resolve('blocked'); };
                w.onclose = () => { clearTimeout(timer); resolve('closed'); };
            });
            return {
                unknownApi: await settle(fetch('/api/ui-check-no-such-route')),
                unknownAuth: await settle(fetch('/auth/ui-check-no-such-route', { method: 'POST', body: '{}' })),
                staticWrite: await settle(fetch('/index.html', { method: 'POST', body: 'x' })),
                socket,
            };
        }, wsOrigin);
        assert(outcomes.unknownApi === 'blocked', `GET /api/ui-check-no-such-route was ${outcomes.unknownApi}, not blocked`);
        assert(outcomes.unknownAuth === 'blocked', `POST /auth/ui-check-no-such-route was ${outcomes.unknownAuth}, not blocked`);
        assert(outcomes.staticWrite === 'blocked', `POST /index.html was ${outcomes.staticWrite}, not blocked`);
        assert(outcomes.socket !== 'timeout', 'the WebSocket was neither refused nor closed');

        let external = 'answered';
        try {
            await page.goto('https://ui-check.example.invalid/', { timeout: 5000 });
        } catch {
            external = 'blocked';
        }
        assert(external === 'blocked', 'a navigation to another origin was not blocked');

        const expectedViolations = [
            missing,
            (v) => v.reason === 'missing-fixture' && v.path === '/api/ui-check-no-such-route',
            (v) => v.reason === 'missing-fixture' && v.method === 'POST' && v.path === '/auth/ui-check-no-such-route',
            (v) => v.reason === 'write-to-static' && v.method === 'POST' && v.path === '/index.html',
            (v) => v.reason === 'websocket' && v.path.endsWith('/ui-check-socket'),
            (v) => v.reason === 'external-origin' && v.path.includes('ui-check.example.invalid'),
        ];
        for (const [i, predicate] of expectedViolations.entries()) {
            assert(boundary.violations.some(predicate), `expected boundary violation ${i + 1} was not recorded`);
        }

        // Nothing but GET/HEAD static requests of this origin went through to the BFF.
        const through = boundary.log.filter((e) => e.kind === 'static');
        assert(through.every((e) => (e.method === 'GET' || e.method === 'HEAD') && !isFixturePath(e.path)), 'a non-static request reached the BFF');
        assert(boundary.log.filter((e) => e.kind === 'blocked').length === boundary.violations.length, 'a blocked request was not recorded as a violation');

        // Unexpected, the same violations fail a check: before they are acknowledged, the
        // boundary reports every one of them.
        assert(boundary.unexpected().length === boundary.violations.length, 'violations were acknowledged before the check expected them');
        boundary.expect((v) => expectedViolations.some((p) => p(v)));
        const left = boundary.unexpected();
        assert(left.length === 0, `unexpected boundary violations: ${left.map((v) => `${v.reason} ${v.method} ${v.path}`).join('; ')}`);
    }),
]);

// R8: a deliberately failing probe, run as a separate process of this runner, exits nonzero and
// leaves only a sanitized report and its screenshot.
defineCase('Runner_FailedCase_ProducesSanitizedEvidenceAndNonzeroExit', async (env) => [
    await check(env, 'Runner_FailedCase_ProducesSanitizedEvidenceAndNonzeroExit', '1280x800', async () => {
        const probeOut = path.join(env.out, 'probe-run');
        const args = [path.join(HERE, 'check.mjs'), '--base-url', env.origin, '--probe', 'deliberate-failure', '--out', probeOut];
        if (env.headed) args.push('--headed');
        const exitCode = await new Promise((resolve, reject) => {
            const child = spawn(process.execPath, args, { cwd: HERE, stdio: ['ignore', 'ignore', 'ignore'] });
            const timer = setTimeout(() => { child.kill(); reject(new CheckFailure('the probe run did not finish within 120 s')); }, 120000);
            child.on('error', (e) => { clearTimeout(timer); reject(e); });
            child.on('exit', (code) => { clearTimeout(timer); resolve(code); });
        });
        assert(exitCode === 1, `the failing probe run exited ${exitCode}, not 1`);

        const reportFile = path.join(probeOut, 'report.json');
        assert(existsSync(reportFile), 'the failing probe run wrote no report.json');
        const text = readFileSync(reportFile, 'utf8');
        const report = JSON.parse(text);
        assert(report.scope === 'partial', `the probe report's scope is ${report.scope}, not partial`);
        assert(report.commit && report.environment && report.environment.browser, 'the probe report has no commit or environment');
        assert(report.results.length === 1, `the probe report has ${report.results.length} results, not 1`);
        const [r] = report.results;
        for (const field of ['caseId', 'viewport', 'outcome', 'message', 'screenshotPath']) {
            assert(field in r, `the probe result has no ${field}`);
        }
        assert(r.caseId === 'Probe_DeliberateFailure' && r.outcome === 'Fail', `the probe result is ${r.caseId} ${r.outcome}, not a failure`);
        assert(r.message.includes('deliberate failure'), 'the failing assertion is missing from the message');
        assert(r.message.includes('[redacted]') && r.message.includes('[query removed]'), 'the probe message was not sanitized');

        const { SYNTHETIC, SESSION_STORAGE_KEY } = env.fixtureModule;
        for (const secret of [SYNTHETIC.token, SYNTHETIC.password, SESSION_STORAGE_KEY]) {
            assert(!text.includes(secret), 'the probe report holds a synthetic secret or a storage key');
        }
        assert(!/bearer\s+(?!\[redacted\])/i.test(text) && !/"authorization"\s*:/i.test(text), 'the probe report holds an authorization header');

        assert(typeof r.screenshotPath === 'string' && /^screenshots\/[^/]+\.png$/.test(r.screenshotPath), `the screenshot path ${r.screenshotPath} is not a local relative path`);
        const shot = path.join(probeOut, r.screenshotPath);
        assert(existsSync(shot), 'the failure screenshot does not exist');
        const magic = readFileSync(shot).subarray(0, 8).toString('hex');
        assert(magic === '89504e470d0a1a0a', 'the failure screenshot is not a PNG');

        // Only the report, the marker and screenshots: no trace, HAR, video, storage or bodies.
        const files = [];
        const walk = (dir, prefix) => {
            for (const name of readdirSync(dir)) {
                const full = path.join(dir, name);
                if (statSync(full).isDirectory()) walk(full, `${prefix}${name}/`);
                else files.push(`${prefix}${name}`);
            }
        };
        walk(probeOut, '');
        const stray = files.filter((f) => f !== 'report.json' && f !== OUTPUT_MARKER && !/^screenshots\/[^/]+\.png$/.test(f));
        assert(stray.length === 0, `the probe output holds other files: ${stray.join(', ')}`);

        // The exit decision itself: a missing or not-run case is never a success.
        assert(exitCodeFor([{ caseId: 'A', outcome: 'Missing' }], ['A']) === 1, 'a missing case would exit 0');
        assert(exitCodeFor([{ caseId: 'A', outcome: 'NotRun' }], ['A']) === 1, 'a not-run case would exit 0');
        assert(exitCodeFor([{ caseId: 'A', outcome: 'Pass' }], ['A', 'B']) === 1, 'an unreported selected case would exit 0');
        assert(exitCodeFor([{ caseId: 'A', outcome: 'Pass' }], ['A']) === 0, 'a passing case would exit nonzero');
    }),
]);

// The probe: signs in with the synthetic session, opens the Lead list and fails on purpose with a
// message that carries the token, an authorization header and a query string - each of which the
// sanitizer must remove before the report is written.
PROBES.set('deliberate-failure', {
    caseId: 'Probe_DeliberateFailure',
    run: async (env) => [
        await check(env, 'Probe_DeliberateFailure', '1280x800', async ({ session }) => {
            const { page } = await session();
            await page.goto(`${env.origin}/leads`);
            await page.locator('h1').first().waitFor();
            const { SYNTHETIC } = env.fixtureModule;
            assert(false, `deliberate failure: Authorization: Bearer ${SYNTHETIC.token} at ${env.origin}/leads?token=${SYNTHETIC.token}&password=${SYNTHETIC.password}`);
        }),
    ],
});

// ---------------------------------------------------------------------------------------------
// Journeys (task 2), registered in journeys.mjs over this runner.
registerJourneys({ defineCase, check, assert, until });

// ---------------------------------------------------------------------------------------------
// Main.

async function main() {
    let options;
    let out;
    const startedAt = new Date().toISOString();
    try {
        options = parseArguments(process.argv.slice(2));
        out = path.resolve(options.out ?? path.join(HERE, 'out'));
        prepareOutput(out);
    } catch (e) {
        console.error(`SETUP FAILURE: ${e.message}`);
        process.exitCode = 2;
        return;
    }

    const probe = options.probe ? PROBES.get(options.probe) : null;
    const selected = probe ? [probe.caseId] : options.cases.length > 0 ? options.cases : MANIFEST.map((c) => c.id);
    const scope = !probe && options.cases.length === 0 ? 'full' : 'partial';
    const { commitSha, dirty } = revision();
    const report = {
        tool: 'LeadGen ui-check',
        spec: 'LG-019',
        commit: commitSha ? `${commitSha}${dirty ? ' (the working tree has changes)' : ''}` : 'unknown',
        environment: { label: environmentLabel(), node: process.version, browser: null, headless: !options.headed, baseUrl: null, serviceWorkers: 'block' },
        scope,
        startedAt,
        finishedAt: null,
        selectedCases: selected,
        manualReport: null,
        setupFailure: null,
        results: [],
    };
    const writeReport = () => {
        report.finishedAt = new Date().toISOString();
        writeFileSync(path.join(out, 'report.json'), `${JSON.stringify(report, null, 2)}\n`);
    };
    const setupFailure = (message) => {
        report.setupFailure = sanitize(message);
        report.results = selected.map((caseId) => ({ caseId, viewport: null, outcome: 'NotRun', message: 'setup failure', screenshotPath: null, source: 'automated' }));
        writeReport();
        console.error(`SETUP FAILURE: ${report.setupFailure}`);
        process.exitCode = 2;
    };

    let browser;
    try {
        if (options.probe && !probe) throw new SetupFailure(`--probe ${options.probe} does not exist`);
        const origin = await loopbackOrigin(options.baseUrl);
        report.environment.baseUrl = origin;

        let fixtureModule;
        try {
            fixtureModule = await import('./fixtures.mjs');
            fixtureModule.createFixtures();
        } catch (e) {
            throw new SetupFailure(`the fixtures cannot be loaded: ${e.message}`);
        }
        knownSecrets = fixtureModule.createFixtures().secrets;

        let manual = null;
        if (options.manualReport) manual = readManualReport(path.resolve(options.manualReport));

        // The target must already be serving the built client; the runner starts nothing.
        try {
            const response = await fetch(`${origin}/`, { redirect: 'manual', signal: AbortSignal.timeout(10000) });
            const html = await response.text();
            if (response.status !== 200 || !html.includes('_framework/blazor.webassembly')) {
                throw new SetupFailure(`${origin}/ answered ${response.status} without the LeadGen client's entry point`);
            }
        } catch (e) {
            throw e instanceof SetupFailure ? e : new SetupFailure(`${origin} is not reachable (${e.cause?.code ?? e.message}); start the LeadGen BFF first (README.md)`);
        }

        let playwright;
        try {
            playwright = await import('playwright-core');
        } catch {
            throw new SetupFailure('playwright-core is not installed; run npm ci in this directory');
        }
        try {
            browser = await playwright.chromium.launch({ channel: 'chrome', headless: !options.headed });
        } catch (e) {
            throw new SetupFailure(`system Chrome cannot be started: ${e.message.split('\n')[0]}`);
        }
        report.environment.browser = `Chrome ${browser.version()}`;

        const run = { ...revision(), environment: report.environment.label, browserVersion: browser.version() };
        const provenance = manual ? manualProvenance(manual, run) : [];
        if (manual) {
            report.manualReport = {
                file: path.basename(options.manualReport),
                operator: sanitize(manual.operator),
                capturedAt: manual.capturedAt,
                accepted: provenance.length === 0,
                problems: provenance.map((p) => sanitize(p)),
                // Every manual item, as recorded: unchecked items stay unchecked.
                cases: manual.cases.map((c) => ({ caseId: sanitize(c.caseId), outcome: c.outcome, zoomPercent: c.zoomPercent ?? null, cssViewport: c.cssViewport ?? null })),
            };
        }

        console.log(`# LeadGen ui-check (spec LG-019) - ${origin} - commit ${report.commit} - ${report.environment.label} - ${report.environment.browser} - scope ${scope}`);
        const env = { browser, playwright, origin, out, headed: options.headed, fixtureModule, timeoutMs: 20000 };

        for (const caseId of selected) {
            const implementation = probe ? probe.run : CASES.get(caseId);
            let results;
            if (!implementation) {
                results = [{ caseId, viewport: null, outcome: 'Missing', message: 'the case is in the manifest but has no implementation', screenshotPath: null, source: 'automated' }];
            } else {
                results = await implementation(env);
                const entry = MANIFEST.find((c) => c.id === caseId);
                if (entry?.manualFallback && results.some((r) => r.outcome === 'NotRun')) {
                    results = [...results.filter((r) => r.outcome !== 'NotRun'), manualResultFor(caseId, manual, provenance)];
                }
            }
            for (const r of results) {
                report.results.push(r);
                console.log(`${r.outcome.toUpperCase().padEnd(10)} ${r.caseId} @${r.viewport ?? '-'}${r.message ? ` - ${r.message}` : ''}`);
            }
        }

        // A manual item recorded as failed is a failure of the run, wherever it stands.
        if (manual && provenance.length === 0) {
            for (const c of manual.cases.filter((c) => c.outcome === 'Fail' && !report.results.some((r) => r.caseId === c.caseId))) {
                report.results.push({ caseId: sanitize(c.caseId), viewport: 'manual', outcome: 'Fail', message: `manual: ${sanitize(c.evidence)}`, screenshotPath: null, source: 'manual' });
            }
        }
    } catch (e) {
        if (browser) await browser.close().catch(() => {});
        setupFailure(e instanceof SetupFailure ? e.message : `${e?.name}: ${e?.message}`);
        return;
    }
    await browser.close().catch(() => {});

    writeReport();
    const code = exitCodeFor(report.results, selected);
    const failed = report.results.filter((r) => r.outcome !== 'Pass' && r.outcome !== 'ManualPass');
    console.log(`# ${report.results.length} results, ${failed.length} not passed - report ${path.relative(process.cwd(), path.join(out, 'report.json'))}`);
    if (scope === 'partial') console.log('# PARTIAL run (--case or --probe): explicit subset only, never slice acceptance');
    process.exitCode = code;
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
    await main();
}
