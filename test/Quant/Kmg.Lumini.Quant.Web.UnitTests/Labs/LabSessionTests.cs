using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// The base session's opening hook (spec Q-035, *The per-lab contract*): LabSession.AdjustLink runs
// first in every opening - Open, FromLink and Reopen - so the size, the playback and the first
// retarget all read the adjusted link. On ModeSession, whose adjustment moves a link's n = 20 to
// 7 and keeps any other link.
public class LabSessionTests
{
    private const string Linked = "mode=size&n=20&t=5";

    [Fact]
    public void OpenFrom_AdjustLink_RunsBeforeSizeAndRetarget()
    {
        foreach (var opening in new[] { "Open", "FromLink", "Reopen" })
        {
            var computation = new ModeComputation();
            var events = new List<string>();
            LinkParseResult Adjust(LinkParseResult link)
            {
                events.Add($"adjust n={link.Values[ModeLab.SizeId]} retargets={computation.Retargets}");
                return link.Values[ModeLab.SizeId] == 20 ? link with { Values = link.Values.With(ModeLab.SizeId, 7) } : link;
            }

            int Size(ModeParameters parameters)
            {
                events.Add($"size n={parameters.Size}");
                return parameters.Work;
            }

            ModeSession session;
            switch (opening)
            {
                case "Open":
                    session = ModeSession.Open(Linked, computation, Size, adjustLink: Adjust);
                    break;
                case "FromLink":
                    session = ModeSession.FromLink(LabLink.Parse(ModeLab.Definition, Linked), computation, Size, Adjust);
                    break;
                default:
                    session = ModeSession.Open("mode=size&n=9&t=1", computation, Size, adjustLink: Adjust);
                    events.Clear();
                    session.Reopen(Linked).ShouldBeTrue();
                    session.Refresh();
                    break;
            }

            // The adjustment is the first thing an opening does: before any size and any retarget
            // of the opening (a re-open retargets on its next refresh).
            var retargetsBefore = opening == "Reopen" ? 1 : 0;
            events[0].ShouldBe($"adjust n=20 retargets={retargetsBefore}", opening);
            events.Skip(1).ShouldAllBe(e => e == "size n=7", opening);
            events.Count(e => e.StartsWith("adjust", StringComparison.Ordinal)).ShouldBe(1, opening);

            session.Values[ModeLab.SizeId].ShouldBe(7, opening);
            session.Parameters.Size.ShouldBe(7, opening);
            session.Playback.Max.ShouldBe(7, opening);
            session.Playback.Progress.ShouldBe(5, opening);
            computation.Retargets.ShouldBe(retargetsBefore + 1, opening);
            computation.Max.ShouldBe(7, opening);
            session.Complete!.Parameters.Size.ShouldBe(7, opening);
        }
    }

    // The base session's values hook (spec Q-038, *The per-lab contract*): LabSession.Normalise
    // runs at the top of every values change and leaves the values as asked by default.

    [Fact]
    public void Normalise_Default_LeavesValuesUnchanged()
    {
        var session = ModeSession.Open("mode=size&n=9&x=1.5");

        session.ApplyParameter(ModeLab.XId, 1.37).Applied.ShouldBeTrue();
        session.Values[ModeLab.XId].ShouldBe(1.37);
        session.ApplyTypedValue(ModeLab.XId, "2.113").Applied.ShouldBeTrue();
        session.Values[ModeLab.XId].ShouldBe(2.113);
        session.ApplyParameter(ModeLab.SizeId, 13).Applied.ShouldBeTrue();
        session.Values[ModeLab.SizeId].ShouldBe(13);

        session.ApplyPreset("preset-bound");
        session.Values.ShouldBe(ModeLab.Definition.Presets[0].ApplyTo(session.Values));
        session.Values[ModeLab.XId].ShouldBe(2);

        session.Reset();
        session.Values.ShouldBe(ModeLab.Definition.Defaults());
    }

    [Fact]
    public void ApplyValues_Normalise_RunsBeforeTransitionBetween()
    {
        var events = new List<string>();
        var session = ModeSession.Open("mode=size&n=9&x=1");
        session.NormaliseOverride = values =>
        {
            events.Add($"normalise x={values[ModeLab.XId]}");
            return values.With(ModeLab.XId, Math.Round(values[ModeLab.XId], 1));
        };
        session.OnTransitionBetween = (_, to) => events.Add($"transition x={to[ModeLab.XId]}");

        // Every values change: a parameter, a typed value, a preset, a Try this and reset.
        var changes = new (string Name, Action Apply, double Asked)[]
        {
            ("parameter", () => session.ApplyParameter(ModeLab.XId, 1.37), 1.37),
            ("typed", () => session.ApplyTypedValue(ModeLab.XId, "2.44"), 2.44),
            ("drag", () => session.ApplyParameter(ModeLab.XId, 0.66, drag: true), 0.66),
            ("preset", () => session.ApplyPreset("preset-bound"), 2),
            ("try this", () => session.ApplyTryThis("try-flat"), 0),
            ("reset", () => session.Reset(), 1),
        };

        foreach (var (name, apply, asked) in changes)
        {
            events.Clear();

            apply();

            var normalised = Math.Round(asked, 1);
            events.ShouldBe([$"normalise x={asked}", $"transition x={normalised}"], name);
            session.Values[ModeLab.XId].ShouldBe(normalised, name);
            session.Parameters.X.ShouldBe(normalised, name);
        }

        // A refused value never reaches the hook: the range check comes first.
        events.Clear();
        session.ApplyParameter(ModeLab.XId, 3.04).Applied.ShouldBeFalse();
        events.ShouldBeEmpty();
    }

    // A same-page navigation (spec Q-053, B1-B3): LabSession.Reopen is a no-op exactly when the
    // query, parsed and adjusted as an opening would apply it, formats to the current canonical
    // query (B2a). On ModeSession, whose default mode has no progress.

    private static FillPolicy WidePolicy() => new(1_000, 1_000, 1_000);

    // A live session: one frame with a complete result.
    private static ModeSession Live(string query, ModeComputation computation)
    {
        var session = ModeSession.Open(query, computation);
        session.Refresh(WidePolicy(), 0).View.ShouldBe(FillView.Final);
        return session;
    }

    [Fact]
    public void Reopen_EmptyQueryAfterChangeFromBarePathOpen_ReopensAtDefaultsKeepingSpeed()
    {
        var session = ModeSession.Open("");
        var opens = session.OpenCount;
        session.Playback.Speed = 4;
        session.ApplyParameter(ModeLab.ModeId, ModeLab.Size);
        session.ApplyParameter(ModeLab.XId, 2);
        session.ApplySeed(Seed.New(bytes => bytes.Fill(0x5a)));
        session.Playback.Seek(3);

        session.Reopen("").ShouldBeTrue();

        var bare = ModeSession.Open("");
        session.OpenCount.ShouldBe(opens + 1);
        session.Values.ShouldBe(ModeLab.Definition.Defaults());
        session.Seed.ShouldBe(bare.Seed);
        session.HasProgress.ShouldBeFalse();
        session.CanonicalQuery.ShouldBe(bare.CanonicalQuery);
        session.Playback.Speed.ShouldBe(4);
    }

    [Fact]
    public void Reopen_EmptyQueryAtDefaultsOpenedFromLink_ReturnsFalse()
    {
        var session = ModeSession.Open("mode=size&n=9&x=2&t=4");
        session.Reset();
        var opens = session.OpenCount;
        var playback = session.Playback;

        session.Reopen("").ShouldBeFalse();

        session.OpenCount.ShouldBe(opens);
        session.Playback.ShouldBeSameAs(playback);
        session.LastAppliedQuery.ShouldBe("mode=size&n=9&x=2&t=4");
    }

    [Fact]
    public void Reopen_QueryCanonicallyEqualToCurrentState_ReturnsFalse()
    {
        // The adjustment, the progress clamp and a dropped t all apply before the comparison.
        var cases = new (string Opened, Action<ModeSession> Change, string Incoming)[]
        {
            ("mode=size&n=9&t=4", s => s.ApplyParameter(ModeLab.XId, 2), "t=4&x=2&n=9&mode=size"),
            ("mode=size&n=9&t=9", _ => { }, "mode=size&n=9&t=500"),
            ("mode=none&x=2", _ => { }, "mode=none&x=2&t=7"),
            ("mode=size&n=7&t=5", _ => { }, Linked),
        };

        foreach (var (opened, change, incoming) in cases)
        {
            var session = ModeSession.Open(opened, adjustLink: Adjust);
            change(session);
            var opens = session.OpenCount;
            var playback = session.Playback;
            var values = session.Values;
            var query = session.CanonicalQuery;

            session.Reopen(incoming).ShouldBeFalse(incoming);
            session.Reopen("?" + query).ShouldBeFalse(incoming);

            session.OpenCount.ShouldBe(opens, incoming);
            session.Playback.ShouldBeSameAs(playback, incoming);
            session.Values.ShouldBe(values, incoming);
            session.CanonicalQuery.ShouldBe(query, incoming);
        }

        static LinkParseResult Adjust(LinkParseResult link) =>
            link.Values[ModeLab.SizeId] == 20 ? link with { Values = link.Values.With(ModeLab.SizeId, 7) } : link;
    }

    [Fact]
    public void Reopen_EarlierQueryAfterReset_ReopensEarlierState()
    {
        var session = ModeSession.Open(Linked);
        session.Reset();

        session.Reopen(Linked).ShouldBeTrue();

        session.Values[ModeLab.ModeId].ShouldBe(ModeLab.Size);
        session.Values[ModeLab.SizeId].ShouldBe(20);
        session.Playback.Progress.ShouldBe(5);
        session.CanonicalQuery.ShouldBe(ModeSession.Open(Linked).CanonicalQuery);
    }

    [Fact]
    public void Reopen_WhenLive_DoesNotFillSynchronously()
    {
        var computation = new ModeComputation();
        var session = Live(Linked, computation);
        var retargets = computation.Retargets;
        var fills = computation.FillRequests.Count;
        var shown = session.Shown;

        session.Reopen("mode=size&n=30&t=2").ShouldBeTrue();

        computation.Retargets.ShouldBe(retargets);
        computation.FillRequests.Count.ShouldBe(fills);
        session.Shown.ShouldBeSameAs(shown);
        session.IsLive.ShouldBeTrue();
    }

    [Fact]
    public void Reopen_WhenLive_AsksForCrossFade()
    {
        var session = Live(Linked, new ModeComputation());
        session.TakePendingTransition();

        session.Reopen("mode=size&n=30&t=2").ShouldBeTrue();

        session.TakePendingTransition().ShouldBe(Transition.CrossFade);
        session.TakePendingTransition().ShouldBe(Transition.None);
    }

    // Two values as one change (spec Q-066, *Two values as one change*): LabSession.ApplyParameters,
    // on ModeSession with x and n both continuous.

    private static ModeSession TwoContinuous()
    {
        var session = ModeSession.Open("mode=size&n=9&x=1");
        session.ContinuousOverride = p => p.Id is ModeLab.XId or ModeLab.SizeId;
        return session;
    }

    [Fact]
    public void ApplyParameters_Drag_AppliesBothAsOneContinuousChange()
    {
        var session = TwoContinuous();
        var transitions = new List<(ParameterValues From, ParameterValues To)>();
        session.OnTransitionBetween = (from, to) => transitions.Add((from, to));

        var change = session.ApplyParameters(ModeLab.XId, 2, ModeLab.SizeId, 12, drag: true);

        change.Applied.ShouldBeTrue();
        change.Transition.ShouldBe(Transition.None);
        session.Values[ModeLab.XId].ShouldBe(2);
        session.Values[ModeLab.SizeId].ShouldBe(12);
        session.IsContinuousMove.ShouldBeTrue();
        session.MoveStarts.ShouldBe([ModeLab.XId]);
        transitions.Count.ShouldBe(1);
        transitions[0].From[ModeLab.XId].ShouldBe(1);
        transitions[0].From[ModeLab.SizeId].ShouldBe(9);
        transitions[0].To[ModeLab.XId].ShouldBe(2);
        transitions[0].To[ModeLab.SizeId].ShouldBe(12);

        // A further move of the same drag starts no new move; the release ends it.
        session.ApplyParameters(ModeLab.XId, 2.5, ModeLab.SizeId, 14, drag: true).Applied.ShouldBeTrue();
        session.MoveStarts.ShouldBe([ModeLab.XId]);
        session.DragEnd().ShouldBeTrue();
        session.IsContinuousMove.ShouldBeFalse();

        // Continuous only when both are: x with the (default held) n is a held change.
        var held = ModeSession.Open("mode=size&n=9&x=1");
        held.ApplyParameters(ModeLab.XId, 2, ModeLab.SizeId, 12, drag: true).Applied.ShouldBeTrue();
        held.IsContinuousMove.ShouldBeFalse();
        held.Change.ShouldBe(FillChange.Held);
        held.MoveStarts.ShouldBeEmpty();
    }

    [Fact]
    public void ApplyParameters_OneInvalid_RefusesBoth()
    {
        var cases = new (string Name, double X, double N)[]
        {
            ("first invalid", 3.5, 12),
            ("second invalid", 2, 0),
        };

        foreach (var (name, x, n) in cases)
        {
            var session = TwoContinuous();
            var values = session.Values;
            var transitions = 0;
            session.OnTransitionBetween = (_, _) => transitions++;

            var change = session.ApplyParameters(ModeLab.XId, x, ModeLab.SizeId, n, drag: true);

            change.Applied.ShouldBeFalse(name);
            change.Message.ShouldNotBeNullOrEmpty(name);
            session.Values.ShouldBe(values, name);
            session.IsContinuousMove.ShouldBeFalse(name);
            session.MoveStarts.ShouldBeEmpty(name);
            transitions.ShouldBe(0, name);
        }
    }
}
