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
// started outside the game (tests/Contracts/Headless.cs); you, a pair in a DPS with you, and one more.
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
        var remote = Headless.New("RemotePlayer", ("Uid", uid), ("Owner", who.Address), ("ClimaxCount", 5), ("ClimaxStarts", 2), ("ReceiverStarts", 1));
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

    private static object Shared() => Activator.CreateInstance(Headless.Dll.GetType("GrabbySlappy.SharedClimax", true)!, true)!;
    private static object? Do(object it, string method, params object[] args) => it.GetType().GetMethod(method, Headless.Any)!.Invoke(it, args);
}
