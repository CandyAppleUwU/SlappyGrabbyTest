using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using Dalamud.Game.ClientState.Objects.SubKinds;

namespace GrabbySlappy.Tests;

// One person's climax is theirs: nobody else's is started by it, not here and not by what a pair sends. The built GrabbySlappy.dll,
// started outside the game (tests/Contracts/Headless.cs); you, a pair in a DPS with you, and one more. And what another plugin's told of it.
//   dotnet run            today's Debug build
//   dotnet run -- <dll>   another one
internal static class Program {
    private static readonly IPlayerCharacter Me = Headless.Someone("Testa Probe", 0, new(100, 5, 80)), Pal = Headless.Someone("Proba Secunda", 2, new(101, 5, 80)),
        Third = Headless.Someone("Tertia Probe", 4, new(99, 5, 81));
    private const int Pussy = 0;
    private static int failed;

    private static void Case(string what, Action<Headless, List<string>> look) {
        var wrong = new List<string>();
        Headless.Around(Me, Pal, Third);
        var h = Headless.Start();
        h.Errors.Clear();   // (starting says some: there's no game to hook)
        try { look(h, wrong); } catch(Exception ex) { wrong.Add((ex.InnerException ?? ex).ToString()); }
        wrong.AddRange(h.Errors.Take(1));
        Console.WriteLine($"{(wrong.Count == 0 ? "ok  " : "FAIL")} {what}{(wrong.Count == 0 ? "" : ": " + string.Join("; ", wrong))}");
        if(wrong.Count > 0) failed++;
    }

    private static void Is(List<string> wrong, string what, object? now, object? wanted) { if(!Equals(now, wanted)) wrong.Add($"{what} is {now}, not {wanted}"); }

    // ---- what's going on

    /// <summary>Who's in whom.</summary>
    private static void Dps(Headless h, params (IPlayerCharacter From, IPlayerCharacter On)[] pairs) {
        var spot = Headless.New("DpsHole");
        h.Going("Dps", "dpsNow", pairs.Select(p => (object)new object[] { p.From.Address, p.On.Address, Pussy, spot }).ToArray());
    }

    private static object Pair(Headless h, IPlayerCharacter who, string uid = "TESTAPAL22") {
        var remote = Headless.New("RemotePlayer", ("Uid", uid), ("Owner", who.Address), ("BoundActor", who.Address), ("ClimaxCount", 5), ("ClimaxStarts", 2), ("ReceiverStarts", 1));
        ((IDictionary)h.Get("remotes")!)[uid] = remote;
        return remote;
    }

    /// <summary>A pair's state heard, and what's asked for in it taken.</summary>
    private static void Heard(Headless h, object remote, string state) {
        using var said = JsonDocument.Parse(state);
        h.Call("ReceiveClimaxSync", remote, said.RootElement);
        h.Call("TakeHeartsPressed");
    }

    private static double Now(Headless h) => ((System.Diagnostics.Stopwatch)h.Get("clock")!).Elapsed.TotalSeconds;
    private static void Later(Headless h, double seconds) {
        var ticks = typeof(System.Diagnostics.Stopwatch).GetField("_elapsed", Headless.Any)!;
        ticks.SetValue(h.Get("clock"), (long)ticks.GetValue(h.Get("clock"))! + (long)(seconds * System.Diagnostics.Stopwatch.Frequency));
    }
    private static void Heart(Headless h) => h.Call("HeartClimax", true, Now(h));
    private static bool On(Headless h) => (bool)h.Call("sequence.get_SequenceOn")!;
    private static int Count(Headless h, string field) => ((ICollection)h.Get(field)!).Count;
    private static bool Runs(Headless h, IPlayerCharacter who) => ((IDictionary)h.Get("soloRuns")!).Contains(who.Address);

    private static void Paced(Headless h, List<string> wrong, params IPlayerCharacter[] who) {
        var asked = h.Call("SequencedActors");
        h.Call("dpsSpeeds.Update", h.Settings, asked, h.Call("sequence.get_Controlled"), false);
        var paced = (nint[])h.Get("dpsSpeeds.pacing")!;
        Is(wrong, "how many paced", paced.Length, who.Length);
        foreach(var actor in who) if(!paced.Contains(actor.Address)) wrong.Add($"missing from the sequence: slot {actor.ObjectIndex}");
    }

    private static object? Shot(Headless h) => Headless.Field(h.Settings.GetType(), "StatCame")!.GetValue(h.Settings);
    /// <summary>How often you came: your body, a shaft of yours (you have one here: no skin is read), for the stats.</summary>
    private static string Mine(Headless h) => $"{h.Get("receiverStartCount")} body, {Shot(h)} shot, {Headless.Field(h.Settings.GetType(), "StatClimaxes")!.GetValue(h.Settings)} counted";
    private static void OthersDont(Headless h, List<string> wrong) { Is(wrong, "others shooting", Count(h, "otherClimaxAsked"), 0); Is(wrong, "others' bodies coming", Count(h, "soloRuns"), 0); }

    private static int Main(string[] args) {
        Headless.Load(args.Length > 0 ? args[0] : Path.Combine(Headless.Meta("Here"), "..", "..", "source", "bin", "Debug", "GrabbySlappy.dll"));
        return Run();
    }

    // Load the game's assemblies before the JIT sees the fixture's character types.
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static int Run() {
        Case("the build, the hold and the return to the speed it started at", (h, wrong) => {
            (int Part, double Into, float Speed) At(double t) => ((int, double, float))h.Call("SequencePosition", t, 4f)!;
            if(!(MathF.Abs(At(2).Speed - 4.052941f) < 0.00001f)) wrong.Add("wrong climb from four times the speed");
            Is(wrong, "first held frame", At(13.5), (4, 0d, 0f));
            Is(wrong, "rest", At(19.5), (5, 0d, 0.75f));
            Is(wrong, "halfway back", At(28), (6, 1.5, 2.375f));
            Is(wrong, "over", At(29.5).Part, -1);
        });
        Case("the next deep frame is across the end of the recording", (h, wrong) => {
            var rec = Headless.New("TimelineRecording", ("Frames", 12), ("Depth", new float[] { 0, 1, 2, 1, 0, 0, 0, 1, 2, 1, 0, 0 }),
                ("Seen", Enumerable.Repeat(true, 12).ToArray()));
            Is(wrong, "frames per thrust", h.Call("SequenceThrust", rec, 12), 6);
            var target = (float)h.Call("SequenceTarget", rec, 10f, 12, true)!;
            Is(wrong, "forward to frame two", target, 14f);
            const double halfway = 4 * 1.6 / (2 * 55.5);   // (four frames at 55.5 a second, eased)
            var (frame, seconds) = ((float, float))h.Call("SequenceHold", 4, halfway, 10f, target, 12, -1d)!;
            if(!(MathF.Abs(frame - 13) < 0.0001f && MathF.Abs(seconds - 1f / 30) < 0.00001f)) wrong.Add("halfway through the slide should be frame one");
        });

        Case("the panel sees only held actors' real pulses, once per gush and together in one frame", (h, wrong) => {
            var sent = new List<(float, float)>();
            const string send = "ICallGateProvider`3.SendMessage";
            Headless.Answer(send, args => { sent.Add(((float)args[0]!, (float)args[1]!)); return null; });
            try {
                (h["Enabled"], h["CumOn"], h["ShowNsfwOptions"]) = (true, true, true);
                h.Call("animationSync.IpcAnimHold", new[] { 0, 2 }, true);
                var run = ((System.Runtime.CompilerServices.ITuple)h.Call("jets.FluidRunsOf", (nint)0)!);
                void Gush(nint who, double t, int kind = 0) {
                    var fluid = run[kind]!;
                    Headless.Field(fluid.GetType(), "Start")!.SetValue(fluid, 10d);
                    Headless.Field(fluid.GetType(), "Until")!.SetValue(fluid, 13.4);
                    h.Call("jets.JetStrength", fluid, who, 10 + t);
                }
                void Send() => h.Call("hearts.UpdateClimax");
                h.Call("shots.Emit", Third.Address, 0, Now(h), new Random(1));
                Gush(Me.Address, .1, 1);
                Send();
                Is(wrong, "non-participant and milk", sent.Count, 0);
                h.Call("shots.Emit", Me.Address, 0, Now(h), new Random(1));
                Gush(Pal.Address, .1);
                Send();
                Gush(Pal.Address, .2);
                Send();
                Is(wrong, "one message", sent.Count, 1);
                Is(wrong, "both together", sent.FirstOrDefault(), (1f, 1f));
                Gush(Pal.Address, .8);
                Send();
                Is(wrong, "second gush", sent.LastOrDefault(), (0f, .9f));
                h["ShowNsfwOptions"] = false;
                h.Call("shots.Emit", Me.Address, 1, Now(h), new Random(1));
                Send();
                h["ShowNsfwOptions"] = true;
                h["CumOn"] = false;
                h.Call("shots.Emit", Me.Address, 2, Now(h), new Random(1));
                Send();
                h["CumOn"] = true;
                Gush(Pal.Address, 1.5);
                h.Call("hearts.Clear");
                Send();
                Is(wrong, "nothing hidden, disabled or cleared replays", sent.Count, 2);
            } finally { StandIn.Answers.TryRemove(send, out _); }
        });

        Case("the panel follows internal and body-only peaks without creating world fluids", (h, wrong) => {
            var sent = new List<(float, float)>();
            const string send = "ICallGateProvider`3.SendMessage";
            Headless.Answer(send, args => { sent.Add(((float)args[0]!, (float)args[1]!)); return null; });
            try {
                (h["Enabled"], h["CumOn"], h["ShowNsfwOptions"]) = (true, true, true);
                h["ClimaxUi"] = false;   // The panel receives pulses even with the local heart hidden. No ImGui context here.
                h.Call("animationSync.IpcAnimHold", new[] { 0, 2 }, true);
                void Frame(double seconds) {
                    Later(h, seconds);
                    h.Call("climaxes.ApplyClimax");
                    h.Call("hearts.UpdateClimax");
                }
                // Set the clocks without priming the shot simulation. The panel must work even on an empty shot frame.
                h["climaxes.climaxInside"] = true;
                h["climaxes.climaxAt"] = Now(h);
                h.Call("climaxes.StartSolo", Pal.Address, Now(h), true);
                Frame(.1);
                Is(wrong, "no early pulse", sent.Count, 0);
                Frame(.3);
                Frame(.1);
                Is(wrong, "internal once", sent.Count, 1);
                Is(wrong, "internal white", sent.FirstOrDefault(), (1f, 0f));
                Frame(.7);
                Is(wrong, "partner peak with second pulse", sent.LastOrDefault(), (.85f, .75f));
                Is(wrong, "no world shot", Count(h, "shots.shotsDue"), 0);
                Frame(9);
                sent.Clear();
                h["CumOn"] = false;
                h["climaxes.receiverClimaxAt"] = Now(h);
                h.Call("climaxes.StartSolo", Third.Address, Now(h) - .7, true);
                Frame(.4);
                Is(wrong, "unheld peak ignored", sent.Count, 0);
                Frame(.7);
                Is(wrong, "your body even with world fluids off", sent.LastOrDefault(), (0f, .75f));
                h["ShowNsfwOptions"] = false;
                Frame(.9);
                h["ShowNsfwOptions"] = true;
                Frame(.1);
                Is(wrong, "hidden waves discarded", sent.Count, 1);
                Frame(9);
                sent.Clear();
                h["CumOn"] = true;
                h["climaxes.climaxInside"] = false;
                h["climaxes.climaxAt"] = Now(h);
                h["climaxes.receiverClimaxAt"] = Now(h);
                h.Call("climaxes.StartSolo", Pal.Address, Now(h), true);
                h.Call("jets.RunStart", Pal.Address, false);
                Frame(1.1);
                Is(wrong, "the real shot and squirt own their effects", sent.Count, 0);
            } finally { StandIn.Answers.TryRemove(send, out _); }
        });

        // ---- whose animations go together
        Case("your target: sync with the first partner, pace the whole chain", (h, wrong) => {
            Dps(h, (Third, Pal), (Pal, Me));
            h["timelineTarget"] = true;
            Headless.Answer("ITargetManager.Target", _ => Pal);
            try {
                h.Call("TimelineSync");
                Is(wrong, "started together", ((IEnumerable<(nint, nint)>)h.Get("lineUps.syncs")!).Single(), (Pal.Address, Third.Address));
                Dps(h, (Third, Pal), (Me, Third));
                h.Call("SequenceStart", (nint)0, false);
                Paced(h, wrong, Pal, Third, Me);
            }
            finally { Headless.Answer("ITargetManager.Target", _ => null); }
        });
        Case("your copy comes first for sync and joins the sequence only with partners on", (h, wrong) => {
            Dps(h, (Me, Pal));
            h.TestCopy = Third.Address;
            h.Call("TimelineSync");
            Is(wrong, "started together", ((IEnumerable<(nint, nint)>)h.Get("lineUps.syncs")!).Single(), (Me.Address, Third.Address));
            h.Call("SequenceStart", (nint)0, false);
            Paced(h, wrong, Me, Pal, Third);
            h["timelineWithPartner"] = false;
            Paced(h, wrong, Me);
        });
        Case("watching a pair: their whole chain even with partners off, your copy left alone", (h, wrong) => {
            var copy = Headless.Someone("Copy", 6, Me.Position);
            Headless.Around(Me, Pal, Third, copy);
            h.TestCopy = copy.Address;
            Dps(h, (Pal, Third));
            h["timelineWithPartner"] = false;
            h.Call("SequenceStart", Pal.Address, true);
            Paced(h, wrong, Pal, Third);
            h["timelineWithPartner"] = true;
            Paced(h, wrong, Pal, Third);
        });

        // ---- a pair's
        Case("a pair in you presses their heart (any version): the sequence plays, you don't come", (h, wrong) => {
            Dps(h, (Pal, Me));
            Heard(h, Pair(h, Pal), "{\"cx\":6}");
            Is(wrong, "the sequence", On(h), true);
            h.Call("SequenceCome");
            Is(wrong, "you", Mine(h), "0 body, 0 shot, 0 counted");
            Is(wrong, "passed on", h.Get("climaxSyncCount"), 1);
            OthersDont(h, wrong);
        });
        Case("a pair coming, as they send it: theirs shown, yours not started", (h, wrong) => {
            Dps(h, (Pal, Me));
            Heard(h, Pair(h, Pal), "{\"cl\":[3,1],\"rc\":2}");
            Is(wrong, "you", Mine(h), "0 body, 0 shot, 0 counted");
            Is(wrong, "theirs to show", Count(h, "remoteClimaxes"), 1);
            Is(wrong, "their body coming", Runs(h, Pal), true);
            Is(wrong, "the sequence", On(h), false);
        });
        Case("your heart pressed while a pair's builds up: you come with it, by your own", (h, wrong) => {
            Dps(h, (Pal, Me));
            Heard(h, Pair(h, Pal), "{\"cx\":6}");
            var started = h.Call("sequence.get_StartedAt");
            Heart(h);
            Is(wrong, "started over", h.Call("sequence.get_StartedAt"), started);
            h.Call("SequenceCome");
            Is(wrong, "you", Mine(h), "1 body, 1 shot, 1 counted");
            Is(wrong, "sent", h.Get("climaxSyncCount"), 1);
            OthersDont(h, wrong);
        });
        Case("your heart pressed past a pair's peak: nothing, till theirs is over", (h, wrong) => {
            Dps(h, (Pal, Me));
            Heard(h, Pair(h, Pal), "{\"cx\":6}");
            Later(h, (double)h.Call("SequenceBuild")! + 1);
            Heart(h);
            Is(wrong, "you", Mine(h), "0 body, 0 shot, 0 counted");
        });
        Case("a DPS near you that you're not in: played, nobody here comes", (h, wrong) => {
            Dps(h, (Pal, Third));
            Heard(h, Pair(h, Pal), "{\"cx\":6}");
            Is(wrong, "the sequence", On(h), true);
            h.Call("SequenceCome");
            Is(wrong, "you", Mine(h), "0 body, 0 shot, 0 counted");
            Is(wrong, "passed on", h.Get("climaxSyncCount"), 0);
        });

        // ---- yours
        Case("your heart in a DPS: you come, nobody else is started here", (h, wrong) => {
            Dps(h, (Pal, Me));
            Pair(h, Pal);
            Heart(h);
            Is(wrong, "the sequence", On(h), true);
            Is(wrong, "sent, as ever", h.Get("climaxSyncCount"), 1);
            h.Call("SequenceCome");
            Is(wrong, "you", Mine(h), "1 body, 1 shot, 1 counted");
            OthersDont(h, wrong);
        });
        Case("your heart, your hand on them (nothing of yours in it): you come all the same, they don't", (h, wrong) => {
            h.Going("Dps", "dpsNow", [new object[] { Pal.Address, Me.Address, 4, Headless.New("DpsHole") }]);
            Pair(h, Pal);
            Heart(h);
            h.Call("SequenceCome");
            Is(wrong, "you", Mine(h), "0 body, 1 shot, 1 counted");
            OthersDont(h, wrong);
        });
        Case("a pair's heart, your hand on them: you don't come", (h, wrong) => {
            h.Going("Dps", "dpsNow", [new object[] { Pal.Address, Me.Address, 4, Headless.New("DpsHole") }]);
            Heard(h, Pair(h, Pal), "{\"cx\":6}");
            h.Call("SequenceCome");
            Is(wrong, "you", Mine(h), "0 body, 0 shot, 0 counted");
        });
        Case("your heart in a DPS with your copy: the copy doesn't come with you", (h, wrong) => {
            h.TestCopy = Pal.Address;
            Dps(h, (Pal, Me));
            Heart(h);
            h.Call("SequenceCome");
            Is(wrong, "you", Mine(h), "1 body, 1 shot, 1 counted");
            OthersDont(h, wrong);
        });
        Case("your heart in a DPS with another plugin's own character: they come with you", (h, wrong) => {
            h["scene.guestActors"] = new[] { Pal.Address };
            Dps(h, (Pal, Me), (Me, Third));
            Heart(h);
            h.Call("SequenceCome");
            h.Call("GuestsCome", new List<nint> { Me.Address, Pal.Address, Third.Address });
            Is(wrong, "the other one's body", Runs(h, Third), false);
            Is(wrong, "they", Count(h, "otherClimaxAsked"), 1);
        });
        Case("a pair's heart: another plugin's own character doesn't come by it", (h, wrong) => {
            h["scene.guestActors"] = new[] { Third.Address };
            Dps(h, (Pal, Me), (Third, Me));
            Heard(h, Pair(h, Pal), "{\"cx\":6}");
            h.Call("GuestsCome", new List<nint> { Me.Address, Pal.Address, Third.Address });
            OthersDont(h, wrong);
        });
        Case("your Cum: yours only", (h, wrong) => {
            Dps(h, (Pal, Me));
            h.Call("hearts.HeartButton", 0, Me.Address, true, Now(h));
            Is(wrong, "your body", h.Get("receiverStartCount"), 1);
            Is(wrong, "the sequence", On(h), false);
            Is(wrong, "sent as the heart", h.Get("climaxSyncCount"), 0);
            OthersDont(h, wrong);
        });
        foreach(var (held, inside, label) in new[] {
            (Array.Empty<int>(), true, "with Slappy timing the DPS"),
            (new[] { (int)Pal.ObjectIndex }, true, "with only the partner held"),
            (new[] { (int)Me.ObjectIndex, (int)Pal.ObjectIndex }, false, "with both actors held"),
        }) {
            Case($"the manual Cum button {label}", (h, wrong) => {
                h.Going("Dps", "dpsNow", [new object[] { Me.Address, Pal.Address, 2, Headless.New("DpsHole") }]);
                h.Call("animationSync.IpcAnimHold", held, true);
                h.Call("hearts.HeartButton", 0, Me.Address, true, Now(h));
                Is(wrong, "one shot started", Shot(h), 1);
                Is(wrong, "inside as sent to the pair", h.Get("climaxStartInside"), inside);
            });
        }
        Case("the manual Squirt button starts a jet with both actors held", (h, wrong) => {
            var receiver = Headless.Someone("Proba Receiver", 0, Me.Position);
            unsafe { ((FFXIVClientStructs.FFXIV.Client.Game.Character.Character*)receiver.Address)->DrawData.CustomizeData.Sex = 1; }
            Headless.Around(receiver, Pal, Third);
            (h["Enabled"], h["CumOn"], h["IHavePussy"], h["SquirtSpotSet"], h["SquirtOnClimax"]) = (true, true, true, true, true);
            Dps(h, (Pal, receiver));
            h.Call("animationSync.IpcAnimHold", new[] { 0, 2 }, true);
            h.Call("hearts.HeartButton", 0, receiver.Address, true, Now(h));
            Later(h, 1);
            h.Call("jets.PrepareJets");
            Is(wrong, "jet flowing", h.Call("jets.JetFlowing", (nint)0, false, Now(h)), true);
        });
        Case("the shared climax still uses the DPS spot with both actors held", (h, wrong) => {
            Dps(h, (Me, Pal));
            h.Call("animationSync.IpcAnimHold", new[] { 0, 2 }, true);
            Heart(h);
            h.Call("SequenceCome");
            Is(wrong, "one shot started", Shot(h), 1);
            Is(wrong, "inside as sent to the pair", h.Get("climaxStartInside"), true);
        });
        Case("an actor's Cum, you in it: the actor comes, you don't", (h, wrong) => {
            Dps(h, (Me, Pal));
            h.Call("GposeActorClimax", Pal.Address);
            Is(wrong, "you", Mine(h), "0 body, 0 shot, 0 counted");
            Is(wrong, "the actor's body", Runs(h, Pal), true);
        });
        Case("an actor's Cum, in another: that one comes, the other doesn't", (h, wrong) => {
            Dps(h, (Pal, Third));
            h.Call("GposeActorClimax", Pal.Address);
            Is(wrong, "shooting", Count(h, "otherClimaxAsked"), 1);
            Is(wrong, "the other's body", Runs(h, Third), false);
        });

        // ---- another plugin told who came in whom (Dps.Live.Came): slots 0 you, 2 the pair, 4 one more
        Case("its name and what it carries: other plugins are built against it", (h, wrong) =>
            Is(wrong, "the event", h.Ipc.TryGetValue("GrabbySlappy.Dps.Live.Came", out var it) ? string.Join(", ", it.Types.Select(x => x.Name)) + (it.Answers == null ? "" : ", answers") : "not there", "Int32, Int32, Int32, Object"));
        foreach(var spot in new[] { 0, 1, 2 }) Told($"a pair comes in you, spot {spot}: told each time, also while you're still full", (h, wrong, told) => {
            Into(h, (Pal, Me, spot));
            var pal = Pair(h, Pal);
            Comes(h, pal, 3, spot);
            Is(wrong, "the first", Said(told), $"(2, 0, {spot})");
            Comes(h, pal, 3, spot);
            Is(wrong, "the same state again", told.Count, 1);
            Comes(h, pal, 4, spot);
            Is(wrong, "the next", Said(told), $"(2, 0, {spot}) (2, 0, {spot})");
        });
        Told("they go elsewhere as they come, or right after: told where it was", (h, wrong, told) => {
            var pal = Pair(h, Pal);
            Into(h, (Pal, Me, 1));
            Shows(h);
            Hears(h, pal, 3, 1);
            Into(h, (Pal, Me, 0));
            Shows(h);
            Is(wrong, "elsewhere since", Said(told), "(2, 0, 1)");
            Hears(h, pal, 4, 0);
            Into(h);
            Shows(h);
            Is(wrong, "out since", Said(told), "(2, 0, 1) (2, 0, 0)");
            Later(h, 5);
            Into(h, (Pal, Me, 0));
            Hears(h, pal, 5, 1);
            Into(h, (Pal, Me, 1));
            Shows(h);
            Is(wrong, "there only with the same state", Said(told), "(2, 0, 1) (2, 0, 0) (2, 0, 1)");
        });
        Told("you move them, or end it, before you hear that they've come: told where it was, but not long after", (h, wrong, told) => {
            var pal = Pair(h, Pal);
            foreach(var (after, count, said) in new[] { (.5, 3, "(2, 0, 0)"), (1.5, 4, "(2, 0, 0)") }) {
                Later(h, 5);
                Into(h, (Pal, Me, 0));
                Shows(h);
                Into(h, (Pal, Me, 1));
                Shows(h);
                Later(h, after);
                Shows(h);
                Comes(h, pal, count, 0);
                Is(wrong, $"moved {after} s before", Said(told), said);
            }
            Later(h, 5);
            Into(h, (Pal, Me, 0));
            Shows(h);
            Into(h);
            Shows(h);
            Comes(h, pal, 5, 0);
            Is(wrong, "ended", Said(told), "(2, 0, 0) (2, 0, 0)");
        });
        Told("no frame of yours for a minute, and they came five times and ended it: all told, but none after", (h, wrong, told) => {
            var pal = Pair(h, Pal);
            Into(h, (Pal, Me, 0));
            Shows(h);
            Later(h, 60);
            for(var n = 3; n < 8; n++) Hears(h, pal, n, 0);
            Into(h);
            Shows(h);
            Is(wrong, "all at once", told.Count, 5);
            Later(h, 60);
            Shows(h);
            Comes(h, pal, 8, 0);
            Is(wrong, "long out of you", told.Count, 5);
        });
        Told("a pair that says it comes all the time: no more often than one lasts, a few at once", (h, wrong, told) => {
            Into(h, (Pal, Me, 0));
            var pal = Pair(h, Pal);
            for(var n = 3; n < 30; n++) Comes(h, pal, n, 0);
            Is(wrong, "at once", told.Count, 8);
            for(var n = 30; n < 50; n++) { Later(h, .5); Comes(h, pal, n, 0); }
            Is(wrong, "in 10 s more", told.Count, 10);
            told.Clear();
            Later(h, 40);
            for(var n = 50; n < 60; n++) { Comes(h, pal, n, 0); Later(h, n % 2 == 0 ? 3.3 : 5.2); }
            Is(wrong, "real ones, some later on the way than others", told.Count, 10);
        });
        Told("their word alone isn't enough: not in you there, in somebody else, another climax's, or nonsense", (h, wrong, told) => {
            var pal = Pair(h, Pal);
            Into(h, (Pal, Me, 1), (Pal, Third, 0));
            Comes(h, pal, 3, 0);
            Comes(h, pal, 4, 1, Third);
            var me = Ident(Me);
            var count = 4;
            foreach(var said in new[] { $"[{count},\"{me}\",1]", $"[\"@\",\"{me}\",1]", $"[@,\"{me}\",3]", $"[@,\"{me}\",-1]", $"[@,\"{me}\",1.5]", $"[@,\"{me}\"]", $"[@,\"{me}\",1,1]", "[@,\"\",1]", "[@,null,1]", "[@,5,1]", "[]", "1", "null", "{}" }) {
                count++;
                Heard(h, pal, $"{{\"cl\":[{count},1],\"cli\":{said.Replace("@", count.ToString())}}}");
                Shows(h);
                if(told.Count > 0) { wrong.Add($"told by {said}"); break; }
            }
            Is(wrong, "they came all the same", Count(h, "otherClimaxAsked"), count - 2);
            Heard(h, pal, $"{{\"cl\":[{++count},0],\"cli\":[{count},\"{me}\",1]}}");
            Shows(h);
            Is(wrong, "not inside, and where", Said(told), "");
            Comes(h, pal, count + 1, 1);
            Is(wrong, "the next", Said(told), "(2, 0, 1)");
        });
        Told("a pair on an older version, that doesn't say where: they come, nothing's told", (h, wrong, told) => {
            Into(h, (Pal, Me, 0));
            Heard(h, Pair(h, Pal), "{\"cl\":[3,1]}");
            Shows(h);
            Is(wrong, "they came", Count(h, "otherClimaxAsked"), 1);
            Is(wrong, "told", Said(told), "");
        });
        Told("you come in a pair: told once, and they hear where it was - while you come", (h, wrong, told) => {
            Into(h, (Me, Pal, 1));
            Pair(h, Pal);
            Heart(h);
            Is(wrong, "building up", $"{told.Count} {Says(h)}", "0 null");
            h.Call("SequenceCome");
            h.Call("climaxes.Start", true);
            Is(wrong, "yours", Said(told), "(0, 2, 1)");
            var sent = $"{Ident(Pal)} 1";
            Is(wrong, "sent", Says(h), sent);
            Into(h, (Me, Pal, 0));
            Is(wrong, "elsewhere since", Says(h), sent);
            Later(h, 5);
            Is(wrong, "after", Says(h), "null");
            h.Call("climaxes.Start", false);
            Is(wrong, "the next, not inside", Says(h), "null");
        });
        Told("your Cum button: told, but not while another plugin holds you, it goes outside then", (h, wrong, told) => {
            Into(h, (Me, Pal, 0));
            Pair(h, Pal);
            var both = new[] { (int)Me.ObjectIndex, (int)Pal.ObjectIndex };
            h.Call("animationSync.IpcAnimHold", both, true);
            h.Call("hearts.HeartButton", 0, Me.Address, true, Now(h));
            Is(wrong, "held", $"{Shot(h)} {Said(told)} {Says(h)}", "1  null");
            Later(h, 5);
            h.Call("animationSync.IpcAnimHold", Array.Empty<int>(), true);
            h.Call("hearts.HeartButton", 0, Me.Address, true, Now(h));
            Is(wrong, "let go of", $"{Shot(h)} {Said(told)} {Says(h)}", $"2 (0, 2, 0) {Ident(Pal)} 0");
        });
        Told("posed in GPose, your DPS with a pair still going: neither told nor said to them, then or after", (h, wrong, told) => {
            IPlayerCharacter you = Headless.Someone("Testa Probe", 201, new(100, 5, 80)), them = Headless.Someone("Proba Secunda", 202, new(101, 5, 80));
            Pair(h, Pal);
            Into(h, (Me, Pal, 0));
            h.Call("climaxes.Start", true);
            Is(wrong, "before", $"{Said(told)} {Says(h)}", $"(0, 2, 0) {Ident(Pal)} 0");
            Later(h, 5);
            told.Clear();
            Headless.Around(Me, Pal, Third, you, them);
            Headless.Answer("IClientState.IsGPosing", _ => true);
            try {
                Is(wrong, "you, posed", ((Dalamud.Game.ClientState.Objects.Types.IGameObject?)h.Call("SelfActor"))?.ObjectIndex, (ushort)201);
                Into(h, (you, them, 1));
                var came = (int)Shot(h)!;
                h.Call("climaxes.Start", true);
                Is(wrong, "you came", (int)Shot(h)! - came, 1);
                Is(wrong, "said in GPose", Says(h), "null");
                Into(h, (them, you, 0));
                h.Call("GposeActorClimax", them.Address);
                Is(wrong, "they came", Count(h, "otherClimaxAsked"), 1);
            } finally { Headless.Answer("IClientState.IsGPosing", _ => false); }
            Into(h, (Me, Pal, 0));
            Is(wrong, "said after", Says(h), "null");
            Is(wrong, "told", Said(told), "");
        });
        Told("both games, one after the other: told in theirs what you said, nothing of your GPose", (h, wrong, told) => {
            Into(h, (Me, Pal, 1));
            Pair(h, Pal);
            var before = Sent(h);
            h.Call("climaxes.Start", true);
            var inside = Sent(h);
            Later(h, 5);
            IPlayerCharacter youPosed = Headless.Someone("Testa Probe", 201, new(100, 5, 80)), other = Headless.Someone("Tertia Probe", 202, new(101, 5, 80));
            Headless.Around(Me, Pal, Third, youPosed, other);
            Headless.Answer("IClientState.IsGPosing", _ => true);
            try { Into(h, (youPosed, other, 1)); h.Call("climaxes.Start", true); } finally { Headless.Answer("IClientState.IsGPosing", _ => false); }
            var posed = Sent(h);
            told.Clear();
            // (the pair's game: they're slot 0 there, and you're the pair)
            IPlayerCharacter they = Headless.Someone("Proba Secunda", 0, new(101, 5, 80)), you = Headless.Someone("Testa Probe", 6, new(100, 5, 80));
            Headless.Around(they, you, Third);
            var theirs = Headless.Start();
            var remote = Headless.New("RemotePlayer", ("Uid", "TESTAPAL22"), ("Owner", you.Address), ("BoundActor", you.Address));
            ((IDictionary)theirs.Get("remotes")!)["TESTAPAL22"] = remote;
            Into(theirs, (you, they, 1));
            void Hear(string state) { Heard(theirs, remote, state); theirs.Call("climaxes.UpdateOthers", they.Address); }
            Hear(before);
            Is(wrong, "before", Said(told), "");
            Hear(inside);
            Is(wrong, "inside", Said(told), "(6, 0, 1)");
            Hear(posed);
            Is(wrong, "they see you come in GPose, as ever", Count(theirs, "otherClimaxAsked"), 2);
            Is(wrong, "GPose", told.Count, 1);
        });
        Told("one of several: only who came, and only the holes", (h, wrong, told) => {
            Into(h, (Third, Me, 0), (Pal, Me, 1), (Pal, Me, 3), (Me, Pal, 2), (Pal, Third, 0));
            Pair(h, Third, "TESTATHIRD");
            Comes(h, Pair(h, Pal), 3, 1);
            Is(wrong, "the pair's", Said(told), "(2, 0, 1)");
        });
        Told("you come in one who's gone since the last frame, or a Lalafell: neither told nor said", (h, wrong, told) => {
            Pair(h, Pal);
            Into(h, (Me, Pal, 0));
            Lalafell(Pal, true);
            try { h.Call("climaxes.Start", true); } finally { Lalafell(Pal, false); }
            Is(wrong, "a Lalafell", $"{Shot(h)} {Said(told)} {Says(h)}", "1  null");
            Later(h, 5);
            Headless.Around(Me, Third);
            h.Call("climaxes.Start", true);
            Is(wrong, "gone", $"{Shot(h)} {Said(told)} {Says(h)}", "2  null");
            Later(h, 5);
            Headless.Around(Me, Pal, Third);
            h.Call("climaxes.Start", true);
            Is(wrong, "there", $"{Said(told)} {Says(h)}", $"(0, 2, 0) {Ident(Pal)} 0");
        });
        Told("what isn't shown here isn't told: them a Lalafell since, or you", (h, wrong, told) => {
            var pal = Pair(h, Pal);
            var count = 2;
            foreach(var (who, one, after) in new[] { ("they", Pal, 0), ("they", Pal, .35), ("you", Me, 0) }) {
                Later(h, 5);
                Into(h, (Pal, Me, 0));
                Shows(h);
                Lalafell(one, true);
                try {
                    Into(h);
                    Later(h, after);
                    Comes(h, pal, ++count, 0);
                } finally { Lalafell(one, false); }
                Is(wrong, $"{who}, {after} s before", Said(told), "");
            }
            Later(h, 5);
            Into(h, (Pal, Me, 0));
            Comes(h, pal, ++count, 0);
            Is(wrong, "neither", Said(told), "(2, 0, 0)");
        });
        Told("actors of yours and guests, in you or you in them: not told, a pair's with them is", (h, wrong, told) => {
            Into(h, (Third, Me, 0), (Me, Third, 1));
            h.Call("GposeActorClimax", Third.Address);
            h.Call("climaxes.Start", true);
            Is(wrong, "they came, and you", $"{Count(h, "otherClimaxAsked")} {Shot(h)}", "1 1");
            Is(wrong, "told and said", $"{Said(told)} {Says(h)}", " null");
            Later(h, 5);
            var pal = Pair(h, Pal);
            Into(h, (Me, Pal, 0), (Me, Third, 1), (Third, Me, 0), (Pal, Me, 1));
            h.Call("climaxes.Start", true);
            Is(wrong, "you, in both", $"{Said(told)} {Says(h)}", $"(0, 2, 0) {Ident(Pal)} 0");
            h.Call("GposeActorClimax", Third.Address);
            Comes(h, pal, 3, 1);
            Is(wrong, "both in you", Said(told), "(0, 2, 0) (2, 0, 1)");
        });
        Told("a mouth on a pussy isn't come in: by the one who comes, not by how it looks to you", (h, wrong, told) => {
            h["oral.oralOnPussy"] = new[] { (Pal.Address, Me.Address), (Me.Address, Pal.Address) };
            var pal = Pair(h, Pal);
            Into(h, (Me, Pal, 2));
            h.Call("climaxes.Start", true);
            Is(wrong, "you", $"{told.Count} {Says(h)}", "0 null");
            Into(h, (Pal, Me, 2));
            Comes(h, pal, 3, 2);
            Is(wrong, "a pair, whose shaft you may not see", Said(told), "(2, 0, 2)");
        });
        Told("a pair walking with you as a copy: told as themselves", (h, wrong, told) => {
            h.Put("npcClones|companions.npcClones", Headless.New("NpcClone", ("Clone", Third.Address), ("Pair", true), ("Original", Pal.Address), ("Swapped", true)));
            Into(h, (Third, Me, 0));
            var pal = Pair(h, Third);
            Headless.Set(pal, "BoundActor", Pal.Address);
            Comes(h, pal, 3, 0);
            Is(wrong, "they in you", Said(told), "(2, 0, 0)");
            Into(h, (Me, Third, 1));
            h.Call("climaxes.Start", true);
            Is(wrong, "you in them", Said(told), "(2, 0, 0) (0, 2, 1)");
            Is(wrong, "sent", Says(h), $"{Ident(Pal)} 1");
            // (let go of in the very frame it begins: no copy of theirs any more, and still theirs)
            Later(h, 5);
            ((IList)h.Get("npcClones|companions.npcClones")!).Clear();
            Into(h, (Me, Third, 1), (Third, Me, 0));
            h.Call("climaxes.Start", true);
            Comes(h, pal, 4, 0);
            Is(wrong, "let go of", $"{Said(told)} {Says(h)}", $"(2, 0, 0) (0, 2, 1) (0, 2, 1) (2, 0, 0) {Ident(Pal)} 1");
        });
        Told("you come three times, each elsewhere: told each time, and said till it's over", (h, wrong, told) => {
            Pair(h, Pal);
            foreach(var spot in new[] { 1, 0, 2 }) {
                Into(h, (Me, Pal, spot));
                h.Call("climaxes.Start", true);
                Later(h, 3.9);
                Is(wrong, $"said, spot {spot}", Says(h), $"{Ident(Pal)} {spot}");
                Later(h, 1);
            }
            Is(wrong, "told", Said(told), "(0, 2, 1) (0, 2, 0) (0, 2, 2)");
        });
        Told("somebody else is in you where a pair says they came: not told", (h, wrong, told) => {
            Into(h, (Third, Me, 0), (Pal, Me, 1));
            Comes(h, Pair(h, Pal), 3, 0);
            Is(wrong, "told", Said(told), "");
        });
        Told("a pair first heard while they come: not told, the next is", (h, wrong, told) => {
            Into(h, (Pal, Me, 0));
            var remote = Headless.New("RemotePlayer", ("Uid", "TESTAPAL22"), ("Owner", Pal.Address), ("BoundActor", Pal.Address));
            ((IDictionary)h.Get("remotes")!)["TESTAPAL22"] = remote;
            Comes(h, remote, 3, 0);
            Is(wrong, "told", Said(told), "");
            Comes(h, remote, 4, 0);
            Is(wrong, "the next", Said(told), "(2, 0, 0)");
        });
        Told("they came, and you're in GPose before it's shown: not told", (h, wrong, told) => {
            var pal = Pair(h, Pal);
            Into(h, (Pal, Me, 0));
            Shows(h);
            Hears(h, pal, 3, 0);
            IPlayerCharacter you = Headless.Someone("Testa Probe", 201, new(100, 5, 80));
            Headless.Around(Me, Pal, Third, you);
            Headless.Answer("IClientState.IsGPosing", _ => true);
            try { Shows(h); } finally { Headless.Answer("IClientState.IsGPosing", _ => false); }
            Is(wrong, "told", Said(told), "");
        });
        Told("they came, and you turn the plugin off before it's shown: not told once it's on again", (h, wrong, told) => {
            h["Enabled"] = true;
            Into(h, (Pal, Me, 0));
            Hears(h, Pair(h, Pal), 3, 0);
            h["Enabled"] = false;
            h.Call("hearts.UpdateClimax");
            h["Enabled"] = true;
            Later(h, 600);
            Shows(h);
            Is(wrong, "told", Said(told), "");
        });
        Told("a listener that fails: they come all the same, and the next is told", (h, wrong, told) => {
            Into(h, (Pal, Me, 0));
            var pal = Pair(h, Pal);
            var warned = 0;
            Headless.Answer("IPluginLog.Warning", args => { if(args.OfType<string>().Any(line => line.Contains("Dps.Live.Came"))) warned++; return null; });
            Headless.Answer(CameSent, _ => throw new InvalidOperationException("theirs"));
            try { Comes(h, pal, 3, 0); } finally { Headless.Answer("IPluginLog.Warning", _ => null); }
            Is(wrong, "shown here", Count(h, "otherClimaxAsked"), 1);
            Is(wrong, "in the log", warned, 1);
            Listen(told);
            Comes(h, pal, 4, 0);
            Is(wrong, "the next", Said(told), "(2, 0, 0)");
        });
        Told("nobody listening, or the plugin stopped: nothing's sent", (h, wrong, told) => {
            Into(h, (Pal, Me, 0));
            var pal = Pair(h, Pal);
            Headless.Answer(CameHeard, _ => 0);
            Comes(h, pal, 3, 0);
            Is(wrong, "nobody listening", told.Count, 0);
            Headless.Answer(CameHeard, _ => 1);
            h.Call("StopIpc");
            Comes(h, pal, 4, 0);
            Is(wrong, "stopped", told.Count, 0);
            Is(wrong, "they came", Count(h, "otherClimaxAsked"), 2);
        });

        // ---- whose face goes with it, and the wait
        Case("the faces: all the way only for whose climax it is", (h, wrong) => {
            var it = Shared();
            Do(it, "Begin", Pal.Address);
            float Mood(float mood, IPlayerCharacter who, bool scene = false) => (float)Do(it, "Mood", mood, who.Address, Me.Address, scene)!;
            Is(wrong, "theirs", Mood(1f, Pal), 1f);
            Is(wrong, "yours", Mood(1f, Me), .75f);
            Is(wrong, "your rest", Mood(-.35f, Me), .4f);
            Do(it, "Join");
            Is(wrong, "yours, joined", Mood(1f, Me), 1f);
            Is(wrong, "a third's", Mood(1f, Third), .75f);
            Do(it, "Over");
            Do(it, "Begin", (nint)0);
            Is(wrong, "theirs in yours", Mood(1f, Pal), .75f);
            Is(wrong, "theirs in a scene of yours", Mood(1f, Pal, true), 1f);
        });
        Case("the wait: 15 s after your own, none after a pair's", (h, wrong) => {
            var it = Shared();
            double Ready() => (double)it.GetType().GetProperty("ReadyAt", Headless.Any)!.GetValue(it)!;
            for(var t = 100.0; t < 130; t++) Do(it, "Wait", t, false, 100.0, 13.5);
            Is(wrong, "after a pair's", Ready(), 0.0);
            for(var t = 200.0; t < 230; t++) Do(it, "Wait", t, true, 200.0, 13.5);
            Is(wrong, "after yours", Ready(), 228.5);
            Do(it, "Wait", 230.0, false, -1.0, 13.5);
            Is(wrong, "once it's over", Ready(), 228.5);
            Do(it, "Wait", 300.0, true, 300.0, 13.5);
            Do(it, "Wait", 301.0, false, -1.0, 13.5);
            Is(wrong, "stopped before coming", Ready(), 316.0);
        });

        Console.WriteLine(failed == 0 ? "all ok" : $"{failed} FAILED");
        return failed == 0 ? 0 : 1;
    }

    private const string CameSent = "ICallGateProvider`4.SendMessage", CameHeard = "ICallGateProvider.SubscriptionCount";

    private static void Told(string what, Action<Headless, List<string>, List<(int, int, int)>> look) {
        var told = new List<(int, int, int)>();
        Headless.Answer(CameHeard, _ => 1);
        Listen(told);
        try { Case(what, (h, wrong) => look(h, wrong, told)); }
        finally { StandIn.Answers.TryRemove(CameSent, out _); StandIn.Answers.TryRemove(CameHeard, out _); }
    }
    private static void Listen(List<(int, int, int)> told) => Headless.Answer(CameSent, args => { told.Add(((int)args[0]!, (int)args[1]!, (int)args[2]!)); return null; });
    private static string Said(List<(int, int, int)> told) => string.Join(" ", told);

    private static void Places(Action<Action<nint>> look) {
        var here = new nint[1];
        var occupants = Headless.Kind("Presence")!.GetField("occupants", Headless.Any)!;
        var places = Activator.CreateInstance(Headless.Kind("Occupants")!, Headless.Any, null, [1, 0, (Action<nint[], uint[]>)((who, _) => who[0] = here[0])], null)!;
        var before = occupants.GetValue(null);
        occupants.SetValue(null, places);
        try { look(who => { here[0] = who; Do(places, "Look"); }); } finally { occupants.SetValue(null, before); }
    }

    private static unsafe void Lalafell(IPlayerCharacter who, bool on) =>
        ((FFXIVClientStructs.FFXIV.Client.Game.Character.Character*)who.Address)->DrawData.CustomizeData.Race = (byte)(on ? 3 : 0);

    private static void Into(Headless h, params (IPlayerCharacter From, IPlayerCharacter On, int Spot)[] pairs) {
        var spot = Headless.New("DpsHole");
        h.Going("Dps", "dpsNow", pairs.Select(p => (object)new object[] { p.From.Address, p.On.Address, p.Spot, spot }).ToArray());
    }

    private static string Ident(IPlayerCharacter who) => (string)Headless.Kind("SyncCodes")!.GetMethod("CharacterIdent", Headless.Any)!.Invoke(null, [who.Name.TextValue, 0u])!;

    private static void Comes(Headless h, object remote, int count, int spot, IPlayerCharacter? on = null) { Hears(h, remote, count, spot, on); Shows(h); }
    private static void Hears(Headless h, object remote, int count, int spot, IPlayerCharacter? on = null) =>
        Heard(h, remote, $"{{\"cl\":[{count},1],\"cli\":[{count},\"{Ident(on ?? Me)}\",{spot}]}}");
    private static void Shows(Headless h) => h.Call("climaxes.UpdateOthers", Me.Address);

    private static string Sent(Headless h) {
        var text = new System.Text.StringBuilder("{\"v\":1");
        h.Call("ClimaxSyncState", text);
        return text.Append('}').ToString();
    }
    private static string Says(Headless h) {
        using var said = JsonDocument.Parse(Sent(h));
        if(!said.RootElement.TryGetProperty("cli", out var it)) return "null";
        var same = it[0].GetInt32() == said.RootElement.GetProperty("cl")[0].GetInt32();
        return $"{(same ? "" : "another's: ")}{it[1].GetString()} {it[2].GetInt32()}";
    }

    private static object Shared() => Activator.CreateInstance(Headless.Dll.GetType("GrabbySlappy.SharedClimax", true)!, true)!;
    private static object? Do(object it, string method, params object[] args) => it.GetType().GetMethod(method, Headless.Any)!.Invoke(it, args);
}
