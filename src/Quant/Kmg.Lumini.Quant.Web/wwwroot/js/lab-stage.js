// The lab stage module (spec Q-006, JS module and its bridge): draws a lab's chart on a Canvas 2D
// stage from the geometry .NET packs, and owns the one requestAnimationFrame loop that drives
// every started stage. Quant's own script, served from its own origin ('self'); loaded once by
// JSHost.ImportAsync("lab-stage", "../js/lab-stage.js") from LabStageInterop.
//
// Exports ([JSImport] in Kmg.Lumini.Quant.Web.Labs.LabStageInterop):
//   start(stageId, canvasId, flags)   bind a canvas, add the stage to the loop
//   stop(stageId)                     remove it from the loop, the observers and the key routing;
//                                     the last stage's stop also drops a pending URL write
//   invalidate(stageId)               ask for a frame when the stage is idle
//   draw(stageId, geometry, layout, transition)
//                                     one frame; both MemoryViews are copied with .slice() before
//                                     returning, never kept (they are valid only during the call,
//                                     and .NET reuses the buffers behind them for the next frame)
//   replaceUrl(query)                 history.replaceState, keeping history.state; never pushState;
//                                     on a task after the frame (setTimeout 0), the newest query
//                                     only, and only if the address is still the one it was
//                                     scheduled on
//   cancelUrl()                       drop a pending URL write
//   copyText(text)                    the clipboard; a promise of false on refusal
//   revealStage(stageId)              scroll the stage box's top to 12 px below the viewport top
//                                     unless it is fully in view above the dock (spec Q-025, F02);
//                                     never touches focus
//   focusHeading()                    focus the lab page's h1 (.quant-lab-title), tabindex -1
//                                     added when it has none (spec Q-025, F10)
//
// Imports ([JSExport] on Kmg.Lumini.Quant.Web.Labs.LabStageBridge):
//   Frame(stageId, timestampMs, env)  per frame for each active stage; false idles that stage
//   Shortcut(stageId, key, focusKind) Space, ArrowRight, Home, End; true means handled
//   SliderKey(stageId, parameterId, key)
//                                     arrows, PageUp/Down, Home, End on [data-lab-param] (a
//                                     slider or a segmented control's radio), prefixed Repeat+
//                                     for a held key (KeyboardEvent.repeat); a key it leaves
//                                     unhandled goes on to Shortcut
//   SliderKeyEnd(stageId, parameterId)
//                                     a held slider key ended: its keyup, focus leaving the
//                                     [data-lab-param] element, or the window losing focus
//   StageDrag(stageId, handle, a, b, final)
//                                     a canvas handle dragged to (a, b), at most once per
//                                     animation frame; final = true when it is let go (spec Q-066)
//
// One loop, one MutationObserver on <html> (data-theme, data-motion), one document keydown,
// keyup and focusout listener and one window blur listener (for stages started with Keyboard).
// On a lab page, one ResizeObserver on the pinned dock writes its height to --quant-dock-height on
// <html> (spec Q-025, F01), and a document keydown, focusout and pointerleave listener of their own
// dismiss a readout explanation ([data-tip]) on Escape (F03). Colours, fonts, strokes, glow, the grid and the
// morph and cross-fade durations (--quant-duration-morph/-crossfade, ms or s) are CSS
// custom properties (--quant-*, spec Q-008) read with getComputedStyle once and again when
// data-theme or data-motion changes or a font face finishes loading (document.fonts loadingdone:
// canvas text does not re-render when a swapped face arrives); each redraws the last geometry
// without asking .NET to recompute (DS-02). Every token read here is a literal - hex, rgba, a
// number or px, never var() or color-mix() - trimmed and parseFloat'ed; an absent or empty token
// falls back to the value the stage drew before it was tokenised. Glow is ctx.shadowBlur scaled by
// devicePixelRatio, set once per path (the theory line, the current marker, the bars' top edges),
// never per bar and never ctx.filter. The prerendered SVG stays
// on show until a stage's first draw, which sets data-stage-live on the stage box
// ([data-lab-stage]); CSS then hides the SVG and shows the canvas.
//
// The layout is version 18 (spec Q-011, Q-014, Q-017, Q-020, Q-022, Q-024, Q-029, Q-031, Q-035, Q-036, Q-038, Q-040, Q-064, Q-066, Q-069, Q-070): a header
// shared by every kind ([0] version, [1] kind, [6] progress, [10] tag kind, [11] prefix;
// Labs/StageLayout.cs), the rest per kind; drawFrame dispatches on the kind (0 continuous, 1
// discrete - LAB01; 2 paths - LAB02; 3 means - LAB03; 4 intervals - LAB04; 5 tests - LAB05; 6 walks
// - LAB06; 7 Monte Carlo - LAB07; 8 Brownian - LAB08; 9 CAPM - LAB09; 10 option value, 11 Monte Carlo
// pricing and 12 hedge - LAB10; 13 local volatility - LAB11; 14 Fourier - LAB12; 15 joint - LAB13;
// 16 regression - LAB14; 17 smile and 18 Heston paths - LAB15).
//
// Pointer (spec Q-038): a kind module may export pointer(stage, x, y), returning an overlay or null;
// a stage started without Compact then gets a pointermove and a pointerleave listener on its canvas
// (added by start, removed by stop), a hover repaints from the shown frame without calling .NET,
// and the readout explanations' Escape (after a focused [data-tip], with no popover open) removes
// the overlay too.
//
// Drag (spec Q-066): a kind module may export drag: { hit(stage, x, y), move(stage, handle, x0, y0,
// x, y) }; a stage started without Compact gets its canvas drag listeners on the first frame of such
// a kind (removed by stop). A pointerdown on a handle captures the pointer, the moves go to
// StageDrag once per animation frame and the release sends final; a touch on a handle does not
// scroll the page, a touch anywhere else does (the full rule: lab-stage/core.js, Drag).
//
// The stage tag (spec Q-009, DEC-44, DEC-46): from layout [10] TagKind and [11] Prefix, drawn
// with the frame it describes - "Preview: first N of k observations" (below 768 px, by
// matchMedia, "Preview: N of k") or "Updating…" - at the top-right of the plot on a surface
// pill with warning text at the fixed chart caption size (TagRem). The words are the canvas's
// data-tag-* templates (Text/Lab01Text), N and k filled by plainProse() (spec Q-025,
// Q-026). Under full motion a tag fades in over --quant-duration-ui when TagKind turns
// on; it goes at once, at whatever opacity, in the frame that draws without one; no tween frame
// (cross-fade, morph, grow) paints it; under reduced motion it appears at once. Compact stages never draw it; it is canvas only, never in the SVG.
//
// No inline script, no eval, no third-party code: the CSP admits script from 'self' only.
//
// The module graph (spec Q-041): this entry imports lab-stage/core.js, which holds everything the
// kinds share and every export below, and one lab-stage/kinds/*.js module per chart kind, and
// registers each kind with registerKind. A new kind is one more kinds file, imported and
// registered here. Every import is relative, so the page's import map gives each module one
// fingerprinted URL and one instance.

import { registerKind } from "./lab-stage/core.js";
import distributions from "./lab-stage/kinds/distributions.js";
import paths from "./lab-stage/kinds/paths.js";
import means from "./lab-stage/kinds/means.js";
import intervals from "./lab-stage/kinds/intervals.js";
import tests from "./lab-stage/kinds/tests.js";
import walks from "./lab-stage/kinds/walks.js";
import monteCarlo from "./lab-stage/kinds/monte-carlo.js";
import brownian from "./lab-stage/kinds/brownian.js";
import capm from "./lab-stage/kinds/capm.js";
import optionValue from "./lab-stage/kinds/option-value.js";
import monteCarloPricing from "./lab-stage/kinds/monte-carlo-pricing.js";
import hedge from "./lab-stage/kinds/hedge.js";
import localVolatility from "./lab-stage/kinds/local-volatility.js";
import fourier from "./lab-stage/kinds/fourier.js";
import joint from "./lab-stage/kinds/joint.js";
import regression from "./lab-stage/kinds/regression.js";
import smile from "./lab-stage/kinds/smile.js";
import hestonPaths from "./lab-stage/kinds/heston-paths.js";

registerKind(distributions);
registerKind(paths);
registerKind(means);
registerKind(intervals);
registerKind(tests);
registerKind(walks);
registerKind(monteCarlo);
registerKind(brownian);
registerKind(capm);
registerKind(optionValue);
registerKind(monteCarloPricing);
registerKind(hedge);
registerKind(localVolatility);
registerKind(fourier);
registerKind(joint);
registerKind(regression);
registerKind(smile);
registerKind(hestonPaths);

export {
    start, stop, invalidate, draw, replaceUrl, cancelUrl, copyText, revealStage, focusHeading,
} from "./lab-stage/core.js";
