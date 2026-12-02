# Q-043 - LAB12 timings and performance: copy

The page copy of spec [Q-043](Q-043-lab12-timings-and-performance.md), kept beside it so only the task
and the reviewers that use it read it. It is normative like the spec: every string is verbatim.

## LAB12 timing copy

Decided by product-owner (Q-040 question 10); verbatim in `Text/Lab12Text`, typography as Q-029.

- **Caveat**, first in Q-040's caveat list: "Times are measured in this browser on this device; they
  vary from run to run and promise no speed advantage."
- **Readouts**, after Q-040's (no badge): "Formula, per strike", "FFT, whole strip ({N} strikes)", "FFT, per
  strike", "Monte Carlo, per strike" - "Time to draw the paths and average the payoffs at seven strikes, divided
  by seven; measured on this device."
- **Value** of a timing readout (product-owner, DEC-378): 3 significant digits (`NumberFormat.Real(v, 3)`)
  in the largest of s, ms, µs (U+00B5), ns in which the rounded value is at least 1 (ns below 1 µs; the unit
  is chosen after rounding, so 999.7 µs is "1.00 ms"), a no-break space (U+00A0) before the unit: "123 ns",
  "1.23 µs", "457 µs", "12.4 ms", "1.50 s". Spoken: the number, a space, and "nanoseconds",
  "microseconds", "milliseconds" or "seconds". A measured value replaces the dash at once, never rolled
  (UX-12 does not apply: a measurement is a new reading, not a change; as DEC-65's completion).
- **Label**, once, as a note line directly under the four timing readouts (doc 05): "Measured on this
  device; no speed advantage is guaranteed."
- **Undefined**, the readout "—" with its reason: in the browser, unsettled or before the first
  measurement, "Measured when the view settles."; in the prerender and without script, "Measured in your
  browser." (ENG-54).

Every string above is accepted verbatim by product-owner.
