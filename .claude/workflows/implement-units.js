export const meta = {
  name: 'implement-units',
  description: 'Run one wave of spec tasks, or one round of review-fix groups, each unit by an implementer in its own worktree',
  whenToUse: 'Called by /implement for every wave and every fix round; args: { spec, base, units: [{ kind, id, branch, brief, mechanical }] }',
  phases: [{ title: 'Implement', detail: 'one implementer per unit, in parallel' }],
}

// args.spec     - the spec path (authoritative for the change)
// args.base     - the spec-branch commit every unit branches from
// args.units[]  - kind: "task" | "fix"; id: "3" or "r1-a"; branch: "task/<spec>-3" or
//                 "review/<spec>-r1-a"; brief: the task line, or the findings with the fix
//                 decided; mechanical: true runs the unit on Sonnet

const REPORT = {
  type: 'object',
  properties: {
    unit: { type: 'string', description: 'task <n> | review round <r> group <g> (<finding IDs>)' },
    branch: { type: 'string' },
    commit: { type: 'string', description: '<sha> <subject>, or empty when nothing was committed' },
    build: { type: 'string', description: 'passed | failed (<summary>)' },
    tests: { type: 'string', description: 'passed (<count>) | failed (<names>)' },
    files: { type: 'array', items: { type: 'string' } },
    testsAdded: { type: 'array', items: { type: 'string' }, description: '<test project>: <test names>' },
    deviations: { type: 'string', description: 'none | what differs from the brief and why' },
    stopped: { type: 'string', description: 'no | the contradiction or missing decision, with options' },
  },
  required: ['unit', 'branch', 'commit', 'build', 'tests', 'files', 'deviations', 'stopped'],
}

function prompt(u) {
  const what = u.kind === 'fix'
    ? `Unit of work: review-fix group ${u.id}. The accepted findings and the fix decided for each:\n${u.brief}`
    : `Unit of work: task ${u.id} of the spec's Tasks:\n${u.brief}`
  return [
    `Spec: ${args.spec}`,
    what,
    `Base commit: ${args.base}`,
    `Branch to create: ${u.branch}`,
    'Follow your implementer definition: one commit on that branch, build the solution, run the touched zones\' tests, no push, nothing under docs/Specs/. If the code, the spec and the brief disagree, stop and report it in `stopped`.',
    'Return the report through the structured output; `commit` is "<sha> <subject>".',
  ].join('\n\n')
}

phase('Implement')
const units = Array.isArray(args && args.units) ? args.units : []
if (units.length === 0) return { error: 'args.units is empty', reports: [] }
log(`${units.length} unit(s) from base ${args.base}: ${units.map(u => u.id).join(', ')}`)

const reports = await parallel(units.map(u => () => {
  const opts = {
    label: `${u.kind}:${u.id}`,
    phase: 'Implement',
    agentType: 'implementer',
    isolation: 'worktree',
    schema: REPORT,
  }
  if (u.mechanical) opts.model = 'sonnet'
  return agent(prompt(u), opts)
}))

const out = reports.map((r, i) => r || {
  unit: `${units[i].kind} ${units[i].id}`, branch: units[i].branch, commit: '',
  build: 'unknown', tests: 'unknown', files: [], deviations: 'none',
  stopped: 'the implementer returned no report (skipped or died); rerun this unit',
})
const stopped = out.filter(r => r.stopped && r.stopped !== 'no')
log(`${out.length - stopped.length} unit(s) reported green, ${stopped.length} stopped`)
return { base: args.base, reports: out }
