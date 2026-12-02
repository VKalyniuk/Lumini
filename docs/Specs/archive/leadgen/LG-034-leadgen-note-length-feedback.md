# LG-034 - LeadGen normalized note length feedback

- **Status:** Implemented
- **Code readiness:** Independently reviewed and planned 2026-11-04; implement declared predecessors first.
- **Tier:** 1
- **Services:** LeadGen.Web
- **Depends on:** Implemented LG-008; LG-009
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/08-Testing-Strategy.md

Tier 1: Web-only validation feedback mirrors an existing domain rule without changing it.

## Problem

Actual `LeadGenSearch.Domain/Leads/Lead.cs` trims notes, maps blank to null and
checks trimmed string.Length <=4000 in UpdateTriage. LG-009 R8 requires that bound
but does not specify whether a browser maxlength counts raw input, emoji graphemes
or normalized text. A raw maxlength can prevent a valid whitespace-heavy draft or
cut a pasted note before the researcher sees the error. The proposed LeadForm is
not implemented yet. FR-LEADS-05 and document 02 section 11 ground clear feedback.

## Outcome

1. **R1 - Count parity.** Show normalized note length against 4000 below the textarea.
   Count .NET UTF-16 code units after string.Trim; blank/null count zero and submit
   null, matching Lead.UpdateTriage. Interior whitespace/newlines remain plain text.
   Do not add newline rewriting, Unicode normalization or grapheme counting.
2. **R2 - Non-destructive input.** Do not use maxlength or silently truncate input.
   Keep the raw draft, including pasted excess, so the user can correct it.
   A normalized count above 4000 shows an associated error and prevents PUT;
   exactly 4000 is valid. Defined-status validation from LG-009 still applies.
3. **R3 - Accessible feedback.** Associate textarea, counter and error with stable
   ids/aria-describedby; set aria-invalid only for invalid input. Visible count
   updates on input. Announce transitions valid->invalid and invalid->valid once
   using a polite status region, not every keystroke. Failed Save focuses the
   invalid note field without discarding text. Render notes as escaped text.
4. **R4 - Submission and lifetime.** Submit normalized note once through existing
   LG-009 save behavior, with no request when invalid or already busy. On a failed
   service write preserve the raw draft while context remains valid. Cancel returns
   immediately without confirmation and discards the draft. Context/Lead identity
   change destroys draft and feedback; late completion cannot populate another Lead.

## Out of scope

Changing the 4000 bound, auto-save, rich text/Markdown, multiple notes, newline-policy
changes, audit history, optimistic concurrency, dirty-form prompts and note search.

## Contracts

No SDK changes: existing `UpdateLeadCommand(Id,Status,Note)` and
`ILeadApi.UpdateAsync`. No new endpoint/proxy. Proposed
`LeadGen.Web/Leads/LeadNoteFeedback.cs` computes normalized value, count,
validity and validity-transition announcement; LG-009's proposed LeadForm delegates
note normalization/validation to it rather than implementing a second path.
Integrate proposed `Pages/LeadDetail.razor` in edit mode. Actual domain
`Lead.NoteMaxLength` is the authoritative bound; Web keeps a named matching
constant because Web does not reference Domain. Pin parity in tests, not a new
cross-layer Domain dependency. Existing Application UpdateLead behavior stays unchanged.

## Domain

No domain behavior, events, migration or SDK contract change. Preserve current
last-write-wins and normalized no-op timestamp behavior; server validation remains
authoritative for direct clients.

## Acceptance

`Kmg.Lumini.LeadGen.Web.UnitTests`:

- `LeadNoteFeedback_NullBlankOrTrimmedText_MatchesDomainNormalization` (R1)
- `LeadNoteFeedback_EmojiAndInteriorNewlines_CountsUtf16WithoutRewriting` (R1)
- `LeadNoteFeedback_BoundaryOrOversizedDraft_PreservesRawInputAndBlocksInvalidSave` (R2)
- `LeadNoteFeedback_ValidityTransitions_AnnouncesOnlyStateChanges` (R3)
- `LeadNoteFeedback_InvalidOrBusySubmit_DoesNotDispatchPut` (R2-R4)
- `LeadNoteFeedback_FailureCancelOrContextChange_PreservesOrDiscardsCorrectDraft` (R4)

Final review browser checks 3999/4000/4001 normalized code units, a whitespace-heavy
valid paste, surrogate-pair text, plain-text markup, described-by/error/focus bindings
and a manual screen-reader validity-transition pass. Existing Domain note-bound
tests remain green. No test claims browser markup from pure helper execution.

## Architecture docs at merge

- `05-BFF-Topology.md`: Lead note count, no truncation and normalized submission.
- `08-Testing-Strategy.md`: feedback helper coverage and browser check boundary.

## Plan

One coherent Web commit extends LG-009 note editing; helper, form integration and
tests land together. Build Web/tests, run six assigned tests and existing Domain
triage tests plus RepoLint; final review runs browser checks above.
No migration or deployment ordering.

## Tasks

Wave 1: 1.

- [x] 1. Add LeadNoteFeedback.cs, integrate LG-009 LeadForm and Pages/LeadDetail.razor, add LeadNoteFeedbackTests.cs with `LeadNoteFeedback_NullBlankOrTrimmedText_MatchesDomainNormalization`, `LeadNoteFeedback_EmojiAndInteriorNewlines_CountsUtf16WithoutRewriting`, `LeadNoteFeedback_BoundaryOrOversizedDraft_PreservesRawInputAndBlocksInvalidSave`, `LeadNoteFeedback_ValidityTransitions_AnnouncesOnlyStateChanges`, `LeadNoteFeedback_InvalidOrBusySubmit_DoesNotDispatchPut`, `LeadNoteFeedback_FailureCancelOrContextChange_PreservesOrDiscardsCorrectDraft`, and register/update indexed docs. Depends on: none

## Review

Pre-code independent spec review and plan audit: root. Independent technical review
and plan audit: specs_021_025. Both completed 2026-11-04 against the actual code and
declared predecessor designs; the narrow re-review confirmed all accepted fixes.
No unresolved spec or technical findings.
Task waves and acceptance assignments audited; ready for implementation after prerequisites.
Not reviewed: review=none (owner's default). security-reviewer not run: UI draft feedback only, no auth, route, script or secret change. Browser checks were not performed.

Implementer choices: `LeadForm` and `Pages/LeadDetail.razor` already existed from LG-009, so the existing files were changed. `LeadForm.NoteError` is now live per change, not only on Save. A late-answer guard was added in `LeadDetailState.SaveEditAsync` (R4): an answer that arrives after another Lead was loaded is ignored.

## Open questions

- Count semantics? Decided by independent product-owner (specs_026_030): Trim().Length UTF-16 <=4000 and blank null follow actual Lead.NormalizeNote; accessible live counter is a reversible default proposed by that advisor.
- Domain dependency? Existing Web references and CLAUDE.md layering settle this: mirror the bound in a named Web constant and test parity; no Domain reference from Web.
