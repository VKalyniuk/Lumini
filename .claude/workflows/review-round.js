export const meta = {
  name: 'review-round',
  description: 'Run one review round of a spec branch: the selected reviewers in parallel, then an independent skeptic tries to refute each finding',
  whenToUse: 'Called by /implement for review round 1 and the narrow round 2; args: { spec, branch, round, range, reviewers, baseUrl, round1 }',
  phases: [
    { title: 'Review', detail: 'one read-only reviewer per selected dimension' },
    { title: 'Verify', detail: 'a Sonnet skeptic per finding, read-only' },
  ],
}

// args.spec      - the spec path
// args.branch    - the spec branch (the main checkout is on it)
// args.round     - 1 | 2
// args.range     - "<base>..<head>"
// args.reviewers - any of "code", "security", "ui", "ux" (the orchestrator picks by what the range touches)
// args.baseUrl   - the running BFF's base URL for ui and ux, or null
// args.round1    - round 2 only: the round-1 findings with the orchestrator's disposition of each

const FINDING = {
  type: 'object',
  properties: {
    id: { type: 'string', description: 'CR-n | UI-n | UX-n | SEC-n' },
    severity: { type: 'string', enum: ['blocker', 'major', 'minor'] },
    confidence: { type: 'string', enum: ['high', 'medium'] },
    where: { type: 'string', description: 'path:line[, path:line]' },
    basis: { type: 'string' },
    problem: { type: 'string' },
    scenario: { type: 'string' },
    fix: { type: 'string' },
    trivial: { type: 'boolean' },
    ask: { type: 'string', description: 'none | product-owner - <question> | tech-lead - <question>' },
  },
  required: ['id', 'severity', 'confidence', 'where', 'basis', 'problem', 'scenario', 'fix', 'trivial', 'ask'],
}

const REPORT = {
  type: 'object',
  properties: {
    reviewer: { type: 'string', enum: ['code', 'ui', 'ux', 'security'] },
    round: { type: 'integer' },
    range: { type: 'string' },
    verdict: { type: 'string', enum: ['PASS', 'CHANGES-REQUESTED'] },
    findings: { type: 'array', items: FINDING },
    round1Check: {
      type: 'array', description: 'round 2 only',
      items: { type: 'object', properties: { id: { type: 'string' }, status: { type: 'string', enum: ['CLOSED', 'OPEN', 'REGRESSED'] }, why: { type: 'string' } }, required: ['id', 'status', 'why'] },
    },
    preExisting: {
      type: 'array', description: 'ui and ux, round 1 only',
      items: { type: 'object', properties: { where: { type: 'string' }, problem: { type: 'string' }, basis: { type: 'string' } }, required: ['where', 'problem', 'basis'] },
    },
    notReviewed: { type: 'string', description: 'none | what, and why' },
  },
  required: ['reviewer', 'round', 'range', 'verdict', 'findings', 'notReviewed'],
}

const VERDICT = {
  type: 'object',
  properties: {
    holds: { type: 'boolean', description: 'true only when you confirmed the problem at the cited place by following the scenario' },
    evidence: { type: 'string', description: 'what you read (path:line) and what you saw; for a refutation, why the scenario does not happen' },
  },
  required: ['holds', 'evidence'],
}

function reviewPrompt(r) {
  const lines = [
    `Spec: ${args.spec}`,
    `Branch: ${args.branch} (the main checkout is on it; read-only - never change the working tree, the index, the branch or any ref)`,
    `Round: ${args.round}`,
    `Range: ${args.range}`,
  ]
  if (r === 'ui' || r === 'ux') lines.push(`Running app base URL: ${args.baseUrl || 'none - review from the code and say so under notReviewed'}`)
  if (args.round === 2) {
    lines.push('Round 2 is narrow: check only whether each round-1 blocker or major marked fixed is closed, and whether the fix diff introduced a new problem. Re-capture only the pages, widths and states the fix touches.')
    lines.push(`Round-1 findings and the orchestrator's disposition of each:\n${args.round1 || '(none given)'}`)
  }
  lines.push('Follow .claude/review-protocol.md and your own definition. Every finding names a place you read in this session; a skeptic will try to refute each one from `where` and `scenario` alone, so make both concrete. Return the report through the structured output.')
  return lines.join('\n\n')
}

function skepticPrompt(f, r) {
  return [
    `You are an independent, read-only skeptic for a ${r} review finding on the spec branch ${args.branch} (the main checkout; never edit, commit, checkout or reset anything).`,
    `Range reviewed: ${args.range}. Spec: ${args.spec}.`,
    `Finding ${f.id} (${f.severity}):\nWhere: ${f.where}\nBasis: ${f.basis}\nProblem: ${f.problem}\nScenario: ${f.scenario}`,
    'Try to refute it. Open the cited place with the file tools or `git show`, follow the scenario step by step, and read the code it depends on. `holds` is true only if you confirmed the problem yourself; if the scenario cannot happen, the code already handles it, or the cited place does not contain what the finding says, `holds` is false. If uncertain, `holds` is false and say what you could not check. Do not judge taste or severity, only whether the stated problem is real.',
  ].join('\n\n')
}

const selected = Array.isArray(args && args.reviewers) ? args.reviewers : []
if (selected.length === 0) return { error: 'args.reviewers is empty', reports: [] }
log(`round ${args.round} on ${args.range}: ${selected.join(', ')}`)

const reports = await pipeline(
  selected,
  r => agent(reviewPrompt(r), { label: `review:${r}`, phase: 'Review', agentType: `${r}-reviewer`, schema: REPORT }),
  async (rep, r) => {
    if (!rep) { log(`${r}: no report (skipped or died)`); return null }
    const findings = Array.isArray(rep.findings) ? rep.findings : []
    log(`${r}: ${rep.verdict}, ${findings.length} finding(s)`)
    if (findings.length === 0) return rep
    const verified = await parallel(findings.map(f => () =>
      agent(skepticPrompt(f, r), { label: `verify:${f.id}`, phase: 'Verify', model: 'sonnet', schema: VERDICT })
        .then(v => ({ ...f, verified: v || { holds: true, evidence: 'skeptic returned no verdict; treat as unverified' } }))))
    const refuted = verified.filter(f => f.verified && f.verified.holds === false).length
    log(`${r}: ${findings.length - refuted} confirmed, ${refuted} refuted`)
    return { ...rep, findings: verified }
  },
)

return { round: args.round, range: args.range, reports: reports.filter(Boolean) }
