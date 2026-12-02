// Synthetic fixtures for the LeadGen ui-check (spec LG-019, R2).
//
// Every /auth and /api request the browser makes is answered from this file, by exact method and
// path; nothing here is ever sent to the BFF or to a service. The envelopes follow the merged SDK
// contracts: Result<T> ({ isSuccess, data, statusCode, exceptionMessage }), PaginatedList<T>
// ({ skip, take, totalCount, items }), web JSON (camelCase) with enums as camelCase strings, and
// the BFF's own /auth routes (LG-006). All data is invented: two synthetic organizations, one
// synthetic person, no business content. A capability or allowance answered here is test data,
// never evidence that a deployment may enable anything.

// The one synthetic session. The token lives only in the fresh browser profile of one case; the
// sanitizer in check.mjs redacts it (and the password) from anything the runner writes.
export const SYNTHETIC = Object.freeze({
    token: 'uicheck-synthetic-session-7f3a9c2e5b1d4086',
    email: 'person@example.test',
    password: 'synthetic-password-not-real',
    userId: '0b0c0000-0000-4000-8000-000000000001',
    applicationId: '0b0c0000-0000-4000-8000-0000000000a1',
});

// The browser storage key the Web client reads the session token from
// (LocalStorageSessionTokenStore.Key).
export const SESSION_STORAGE_KEY = 'lumini.leadgen.session';

export const ORGANIZATIONS = Object.freeze({
    alpha: { id: '0b0c0000-0000-4000-8000-00000000a001', name: 'Synthetic Organization Alpha' },
    beta: { id: '0b0c0000-0000-4000-8000-00000000b001', name: 'Synthetic Organization Beta' },
});

// Long synthetic text for layout cases (R6): references, queries and notes with no spaces to
// break on and with them.
export const LONG = Object.freeze({
    query: 'synthetic-category-with-an-unusually-long-name-for-wrapping-checks-' + 'x'.repeat(60),
    location: 'Synthetic Town on the Very Long Riverbank Road, District Number Seventeen',
    placeId: 'synthetic-place-' + '0123456789abcdef'.repeat(6),
    note: 'Synthetic note. '.repeat(40).trim(),
});

const SEARCH = 7;
const LEAD = 8;

// Grants per persona and organization, as Access answers them on /api/users/me (RoleAccessDto).
// writer: Search and Lead Write in Alpha, Read only in Beta. leadOnly: Leads only.
// searchReadOnly: Search Read and Lead Write in Alpha (R3: Read-only hides Write actions).
const GRANTS = {
    writer: {
        alpha: [grant(SEARCH, 'write'), grant(LEAD, 'write')],
        beta: [grant(SEARCH, 'read'), grant(LEAD, 'read')],
    },
    leadOnly: {
        alpha: [grant(LEAD, 'write')],
        beta: [grant(LEAD, 'read')],
    },
    searchReadOnly: {
        alpha: [grant(SEARCH, 'read'), grant(LEAD, 'write')],
        beta: [grant(SEARCH, 'read')],
    },
};

function grant(entityType, access) {
    return { entityTypeAccessId: entityType, entityTypeAccessName: entityType === SEARCH ? 'Search' : 'Lead', access };
}

const AT = '2026-10-01T09:00:00+00:00';
const LATER = '2026-10-01T09:05:00+00:00';

// Searches and Leads per organization; ids encode the organization so a stale reply is visible.
function seed() {
    const searches = {
        alpha: [
            searchOf('0b0c0000-0000-4000-8000-00000000a101', 'alpha', 'synthetic bakeries', 'Synthetic City', 'completed', 3),
            searchOf('0b0c0000-0000-4000-8000-00000000a102', 'alpha', LONG.query, LONG.location, 'partial', 1),
            searchOf('0b0c0000-0000-4000-8000-00000000a103', 'alpha', 'synthetic florists', 'Synthetic Village', 'failed', 0),
        ],
        beta: [
            searchOf('0b0c0000-0000-4000-8000-00000000b101', 'beta', 'synthetic cobblers', 'Synthetic Harbor', 'completed', 1),
        ],
    };
    const leads = {
        alpha: [
            leadOf('0b0c0000-0000-4000-8000-00000000a201', 'alpha', 'synthetic-place-a1', 'new', null, searches.alpha[0].id),
            leadOf('0b0c0000-0000-4000-8000-00000000a202', 'alpha', LONG.placeId, 'reviewing', LONG.note, searches.alpha[1].id),
        ],
        beta: [
            leadOf('0b0c0000-0000-4000-8000-00000000b201', 'beta', 'synthetic-place-b1', 'qualified', 'Synthetic beta note.', searches.beta[0].id),
        ],
    };
    return { searches, leads };
}

function searchOf(id, org, query, location, status, resultCount) {
    return {
        id,
        organizationId: ORGANIZATIONS[org].id,
        query,
        location,
        status,
        resultCount,
        createdAt: AT,
        incompleteReason: status === 'partial' ? 'timeout' : status === 'failed' ? 'sourceUnavailable' : 'none',
        providerRequestCount: resultCount > 0 ? 1 : 0,
        finishedAt: LATER,
        results: Array.from({ length: resultCount }, (_, i) => ({
            rank: i + 1,
            sourcePlaceId: `synthetic-place-${org}-${i + 1}`,
            mapsUrl: `https://maps.example.test/?q=synthetic-place-${org}-${i + 1}`,
        })),
    };
}

function leadOf(id, org, placeId, status, note, sourceSearchId) {
    return {
        id,
        organizationId: ORGANIZATIONS[org].id,
        businessId: id.replace(/.{4}$/, 'beef'),
        source: 'synthetic',
        sourcePlaceId: placeId,
        mapsUrl: `https://maps.example.test/?q=${placeId}`,
        status,
        createdAt: AT,
        updatedAt: LATER,
        sourceSearchId,
        note,
    };
}

// One live business of a run (FoundBusinessDto), with the credit the client needs to show its
// provider content. Fields override the defaults; `null` is a field the provider did not return.
export function business(rank, overrides = {}) {
    return {
        rank,
        sourcePlaceId: `synthetic-place-live-${rank}`,
        name: `Synthetic Business ${rank}`,
        category: 'Synthetic category',
        address: `${rank} Synthetic Street, Synthetic City`,
        phone: `+000 555 01${String(rank).padStart(2, '0')}`,
        websiteUrl: `https://business-${rank}.example.test/`,
        mapsUrl: `https://maps.example.test/?q=synthetic-place-live-${rank}`,
        rating: 4.2,
        reviewCount: 10 + rank,
        businessStatus: null,
        attributions: [],
        ...overrides,
    };
}

// A social discovery answer (SocialDiscoveryDto) for one result: every platform not found unless
// `platforms` names its status.
export function socialDto(searchId, rank, platforms = {}, outcome = 'completed', reason = 'none') {
    const names = ['instagram', 'facebook', 'linkedIn', 'youTube'];
    return {
        searchId,
        rank,
        source: 'synthetic',
        sourcePlaceId: `synthetic-place-live-${rank}`,
        inspectedHomepage: `https://business-${rank}.example.test/`,
        checkedAt: LATER,
        websiteAssociationVerified: false,
        outcome,
        reason,
        platforms: names.map((platform) => {
            const status = platforms[platform] ?? 'notFound';
            return {
                platform,
                status,
                candidates: status === 'found' ? [{ url: `https://www.instagram.com/synthetic_${rank}/`, confidence: 'unverified' }] : [],
                truncated: false,
            };
        }),
    };
}

// Envelopes.
export const ok = (data) => ({ status: 200, json: { isSuccess: true, data, statusCode: 200 } });
export const failure = (status, message) => ({ status, json: { isSuccess: false, statusCode: status, exceptionMessage: message } });
export const noContent = () => ({ status: 204 });
const page = (items, query) => {
    const skip = Math.max(0, Number(query.get('skip') ?? 0) || 0);
    const take = Math.max(1, Number(query.get('take') ?? 50) || 50);
    return ok({ skip, take, totalCount: items.length, items: items.slice(skip, skip + take) });
};
const summaryOf = ({ incompleteReason, providerRequestCount, finishedAt, results, ...summary }) => summary;
const leadSummaryOf = ({ sourceSearchId, note, ...summary }) => summary;

const GUID = '([0-9a-fA-F-]{36})';

/**
 * The fixture set of one case. `persona` picks the grants (writer, leadOnly, searchReadOnly);
 * `signedIn` whether the synthetic token is accepted; `active` the organization the session
 * starts in; `omit` route keys ("GET /api/searches/capabilities") deliberately left without a
 * fixture; `capabilities` and `allowance` override those answers; `override` maps a route key
 * to a handler that replaces the default one (a handler may be async: a delayed or gated reply).
 * `live` is an array of live businesses (see `business`): a run then returns them and stores the
 * search with their references. `social(rank, req, searchId)` answers a social discovery (default
 * 404). `searches` and `leads` replace one organization's seed.
 */
export function createFixtures(options = {}) {
    const persona = options.persona ?? 'writer';
    if (!GRANTS[persona]) throw new Error(`unknown persona ${persona}`);
    const state = {
        persona,
        signedIn: options.signedIn ?? true,
        active: options.active ?? 'alpha',
        ...seed(),
    };
    for (const org of Object.keys(ORGANIZATIONS)) {
        if (options.searches?.[org]) state.searches[org] = options.searches[org];
        if (options.leads?.[org]) state.leads[org] = options.leads[org];
    }
    const capabilities = { canRunSearch: true, canTransformLiveResults: true, canDiscoverSocialProfiles: true, ...options.capabilities };
    const allowance = (org) => ({
        organizationId: ORGANIZATIONS[org].id,
        capturedAt: AT,
        dailyLimit: 20,
        dailyReserved: 2,
        dailyRemaining: 18,
        dailyResetsAt: '2026-10-02T00:00:00+00:00',
        sourceState: 'available',
        sourceResetsAt: '2026-11-01T00:00:00+00:00',
        maxResults: 20,
        maxSourceRequests: 3,
        timeout: '00:00:30',
        ...options.allowance,
    });
    const orgKeyOf = (id) => Object.keys(ORGANIZATIONS).find((k) => ORGANIZATIONS[k].id.toLowerCase() === String(id).toLowerCase());
    const grants = () => GRANTS[state.persona][state.active];
    const can = (entity, access) => grants().some((g) => g.entityTypeAccessId === entity && (g.access === access || g.access === 'write'));
    const forbidden = () => failure(403, 'Forbidden.');

    const table = [
        // BFF routes (LG-006).
        ['GET', '/auth/session', (req) => ({ status: 200, json: { signedIn: req.authorized, mustChangePassword: false } })],
        ['POST', '/auth/sign-in', (req) => req.body?.email === SYNTHETIC.email && req.body?.password === SYNTHETIC.password
            ? (state.signedIn = true, { status: 200, json: { token: SYNTHETIC.token, mustChangePassword: false } })
            : { status: 401 }],
        ['POST', '/auth/sign-out', () => (state.signedIn = false, noContent())],
        ['POST', '/auth/active-organization', (req) => {
            const key = orgKeyOf(req.body?.organizationId);
            if (!key) return { status: 404 };
            state.active = key;
            return noContent();
        }],

        // Access (LG-006, LG-027).
        ['GET', '/api/users/me', () => ok({
            id: SYNTHETIC.userId,
            firstName: 'Synthetic',
            lastName: 'Person',
            email: SYNTHETIC.email,
            roles: [],
            effectiveAccesses: grants(),
            activeOrganizationId: ORGANIZATIONS[state.active].id,
            activeOrganizationName: ORGANIZATIONS[state.active].name,
            memberships: [{ applicationId: SYNTHETIC.applicationId, applicationName: 'LeadGen', organizationId: ORGANIZATIONS[state.active].id, organizationName: ORGANIZATIONS[state.active].name }],
        })],
        ['GET', '/api/users/me/organizations', (req) => page(Object.values(ORGANIZATIONS).map((o) => ({ id: o.id, name: o.name, level: 0, parentId: null })), req.query)],
        ['GET', '/api/users/me/organizations/children', (req) => page(req.query.get('parentId')
            ? []
            : Object.values(ORGANIZATIONS).map((o) => ({ id: o.id, name: o.name, level: 0, parentId: null, hasChildren: false })), req.query)],
        ['GET', `/api/users/me/organizations/${GUID}/path`, (req, [id]) => {
            const key = orgKeyOf(id);
            return key ? ok([{ id: ORGANIZATIONS[key].id, name: ORGANIZATIONS[key].name, level: 0, parentId: null, hasChildren: false }]) : failure(404, 'Not found.');
        }],
        ['GET', '/api/users/me/organizations/search', (req) => {
            const text = (req.query.get('search') ?? '').toLowerCase();
            return page(Object.values(ORGANIZATIONS).filter((o) => o.name.toLowerCase().includes(text)).map((o) => ({ id: o.id, name: o.name, level: 0, path: [o.name] })), req.query);
        }],

        // LeadGenSearch: Search (LG-007, LG-010..LG-018).
        ['GET', '/api/searches/capabilities', () => ok(capabilities)],
        ['GET', '/api/searches/allowance', () => (can(SEARCH, 'read') ? ok(allowance(state.active)) : forbidden())],
        ['GET', '/api/searches', (req) => {
            if (!can(SEARCH, 'read')) return forbidden();
            const status = req.query.get('status');
            const text = (req.query.get('text') ?? '').toLowerCase();
            const items = state.searches[state.active]
                .filter((s) => !status || s.status === status)
                .filter((s) => !text || s.query.toLowerCase().includes(text) || s.location.toLowerCase().includes(text))
                .map(summaryOf);
            return page(items, req.query);
        }],
        ['GET', `/api/searches/${GUID}`, (req, [id]) => {
            if (!can(SEARCH, 'read')) return forbidden();
            const found = state.searches[state.active].find((s) => s.id === id.toLowerCase());
            return found ? ok(found) : failure(404, 'Not found.');
        }],
        // A run returns no live results unless the case supplies `live`; with them, the search
        // is stored with their references (rank, place, Maps address) and nothing else.
        ['POST', '/api/searches', (req) => {
            if (!can(SEARCH, 'write')) return forbidden();
            const runId = '0b0c0000-0000-4000-8000-00000000c101';
            const results = options.live ?? [];
            if (results.length > 0) {
                const stored = searchOf(runId, state.active, req.body?.query ?? 'synthetic query', req.body?.location ?? 'Synthetic City', 'completed', 0);
                stored.resultCount = results.length;
                stored.results = results.map((b) => ({ rank: b.rank, sourcePlaceId: b.sourcePlaceId, mapsUrl: b.mapsUrl }));
                state.searches[state.active] = [stored, ...state.searches[state.active].filter((s) => s.id !== runId)];
            }
            return ok({ id: runId, status: 'completed', incompleteReason: 'none', results });
        }],
        ['POST', `/api/searches/${GUID}/results/([0-9]+)/social-discovery`, (req, [id, rank]) => {
            if (!can(SEARCH, 'write')) return forbidden();
            return options.social ? options.social(Number(rank), req, id) : failure(404, 'Not found.');
        }],

        // LeadGenSearch: Lead (LG-008, LG-009).
        ['GET', '/api/leads', (req) => {
            if (!can(LEAD, 'read')) return forbidden();
            const status = req.query.get('status');
            return page(state.leads[state.active].filter((l) => !status || l.status === status).map(leadSummaryOf), req.query);
        }],
        ['POST', '/api/leads', (req) => {
            if (!can(LEAD, 'write')) return forbidden();
            const source = state.searches[state.active].find((x) => x.id === String(req.body?.sourceSearchId).toLowerCase());
            const reference = source?.results.find((r) => r.rank === req.body?.rank);
            if (!reference) return failure(404, 'Not found.');
            const existing = state.leads[state.active].find((l) => l.sourcePlaceId === reference.sourcePlaceId);
            if (existing) return ok({ id: existing.id, outcome: 'alreadySaved' });
            state.nextLead = (state.nextLead ?? 0) + 1;
            const id = `0b0c0000-0000-4000-8000-00000000c3${String(state.nextLead).padStart(2, '0')}`;
            state.leads[state.active].push(leadOf(id, state.active, reference.sourcePlaceId, 'new', null, source.id));
            return ok({ id, outcome: 'added' });
        }],
        ['GET', `/api/leads/${GUID}`, (req, [id]) => {
            if (!can(LEAD, 'read')) return forbidden();
            const found = state.leads[state.active].find((l) => l.id === id.toLowerCase());
            return found ? ok(found) : failure(404, 'Not found.');
        }],
        ['PUT', `/api/leads/${GUID}`, (req, [id]) => {
            if (!can(LEAD, 'write')) return forbidden();
            const found = state.leads[state.active].find((l) => l.id === id.toLowerCase());
            if (!found) return failure(404, 'Not found.');
            Object.assign(found, { status: req.body?.status ?? found.status, note: req.body?.note ?? null, updatedAt: LATER });
            return ok(null);
        }],
        ['DELETE', `/api/leads/${GUID}`, (req, [id]) => {
            if (!can(LEAD, 'write')) return forbidden();
            const list = state.leads[state.active];
            const i = list.findIndex((l) => l.id === id.toLowerCase());
            if (i < 0) return failure(404, 'Not found.');
            list.splice(i, 1);
            return ok(null);
        }],
    ];

    const omitted = new Set(options.omit ?? []);
    const overrides = options.override ?? {};
    const routes = table
        .map(([method, path, handle]) => ({ key: `${method} ${path}`, method, pattern: new RegExp(`^${path}$`), handle }))
        .filter((r) => !omitted.has(r.key))
        // An override gets the default handler as its third argument, to answer after a delay.
        .map((r) => (overrides[r.key] ? { ...r, handle: (req, params) => overrides[r.key](req, params, r.handle) } : r));

    for (const key of [...omitted, ...Object.keys(overrides)]) {
        if (!table.some(([m, p]) => `${m} ${p}` === key)) throw new Error(`fixture route ${key} does not exist`);
    }

    return {
        state,
        routes,
        // The client's deployment configuration: public notice addresses on a reserved test
        // domain, so provider presentation is offered. `notices: false` leaves them out.
        appSettings: options.notices === false ? null : {
            ProviderNotices: {
                TermsOfUseUrl: 'https://terms.example.test/terms',
                PrivacyPolicyUrl: 'https://terms.example.test/privacy',
            },
        },
        // The secrets the runner's sanitizer must never let into a report.
        secrets: [SYNTHETIC.token, SYNTHETIC.password],
        /** The route answering this exact method and path, with its captured parameters. */
        resolve(method, path) {
            for (const route of routes) {
                if (route.method !== method) continue;
                const m = route.pattern.exec(path);
                if (m) return { route, params: m.slice(1) };
            }
            return null;
        },
        /** Whether a request carries the synthetic session (BFF rule: /api needs a session). */
        authorizes(authorization) {
            return state.signedIn && authorization === `Bearer ${SYNTHETIC.token}`;
        },
    };
}
