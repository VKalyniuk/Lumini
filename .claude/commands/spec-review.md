---
description: Adversarially review a spec before any code is written
argument-hint: <path to the spec>
---

Review the spec at: $ARGUMENTS

The review is done by someone who did not write the spec. You wrote it, or you carry the
conversation that did, so the reading is delegated and the verdict is yours: a reviewer's
finding is a claim you verify, not an order.

1. **Launch the reviewers in one message, in parallel.** Always the `spec-reviewer` subagent;
   for a Tier 2 spec, or wherever the technical design is the risky part, also the `tech-lead`
   subagent for an independent technical review. Give each the spec path and nothing else - not
   your reading, not the open questions you expect, not the answers you would give.
2. **Verify every finding** at the place it cites, in the spec and in the code. Accept what
   holds; reject what does not, with a one-line reason; where the two reviewers disagree, keep
   the stricter reading and say so.
3. **Route the questions.** A finding that is a question rather than a defect belongs under the
   spec's `Open questions`. Route it the way `/spec` does: business, UX and design to
   `product-owner`, technical to `tech-lead`, independent questions in parallel in one message,
   the user only on `ESCALATE`.
4. **Report** the accepted findings most-severe first, each with its location in the spec, what
   it should say instead, and who raised it (`spec-reviewer` or `tech-lead`), then the rejected
   ones in one line each.

No production code is written before this review is done. Do not edit the spec unless asked.
End with a verdict: ready for `/plan`, or the specific things to fix first.
