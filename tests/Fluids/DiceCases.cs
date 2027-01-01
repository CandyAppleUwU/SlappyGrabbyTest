using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Text.Json;
using Dalamud.Game.ClientState.Objects.SubKinds;
using FFXIVClientStructs.Havok.Animation.Rig;
using GameObjectStruct = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;
using static GrabbySlappy.Tests.Program;

namespace GrabbySlappy.Tests;

/// <summary>The same climax on two screens: yours, and the plugin of a pair that's told of it.</summary>
internal static unsafe class DiceCases {
    private static readonly double[] Throbs = [0.3, 1.0, 1.68, 2.32, 2.95, 3.55];
    private static IPlayerCharacter you = null!, pal = null!;

    private static void Run() {
        (you, pal) = (Headless.Someone("Testa Probe", 0, new(100, 5, 80)), Headless.Someone("Proba Secunda", 2, new(101, 5, 80)));
        foreach(var one in new[] { you, pal }) {
            GroupCases.Drawn(one.Address, one.Position);
            ((GameObjectStruct*)one.Address)->EntityId = (uint)(0x10000001 + one.ObjectIndex);
        }
        Headless.Asked(typeof(hkaPose), "GetSyncedPoseModelSpace", (nint)(delegate* unmanaged<hkaPose*, nint>)&KeptDrawCases.Synced);
        try {
            var (yours, sent) = Yours();
            var again = Yours(Number(sent));
            Check("(a climax: strands and drops)", yours.Count == Throbs.Length && yours[0].Contains("strand") && yours.Any(t => t.Contains("drop")), string.Join("\n", yours));
            var theirs = Theirs(sent, Number(sent) - 1);
            Check("a climax shoots the same on a pair's screen as on yours", yours.SequenceEqual(theirs), $"{yours[0]}\n     there: {theirs.FirstOrDefault()}");
            Check("the next one otherwise", !yours.Any(again.Shots.Contains));
            Check("its number's higher than any count an older version has got to", Number(sent) >= 1_000_000 && Number(again.Sent) > Number(sent), sent);
            var numbers = Enumerable.Range(0, 40).Select(_ => Next(0)).ToList();
            Check("and says nothing of when it was: from anywhere on, then one by one", numbers.Max() - numbers.Min() > 10_000_000 && Next(numbers[0]) == numbers[0] + 1 && Next(int.MaxValue) >= 1_000_000, (numbers.Min(), numbers.Max()));
            Check("after the plugin's started anew it may be lower: shown all the same", Theirs(sent, int.MaxValue - 5).Count == Throbs.Length);
            var after = Theirs(sent, 40);
            Check("a pair that heard more of them before you started the plugin anew: shown all the same", after.Count == Throbs.Length, after.Count);
            var (old, twice) = (Theirs("{\"cl\":[3,0]}", 2), Theirs("{\"cl\":[3,0]}", 2));
            Check("an older version's, counted from 1: shown, each rolled anew", old.Count == Throbs.Length && !old.Any(twice.Contains), old.Count);
            Check("and not again while it says the same", Theirs("{\"cl\":[3,0]}", 3).Count == 0);
            Check("a number no one sends: nothing breaks", Theirs($"{{\"cl\":[{int.MaxValue},0]}}", 2).Count == Throbs.Length && Theirs($"{{\"cl\":[{int.MinValue},0]}}", 2).Count == 0);
            foreach(var (what, climax, throb, who) in new[] { ("each throb of it", 0, 1, 0), ("the next climax", 1, 0, 0), ("somebody else's of the same number", 0, 0, 1) }) {
                var step = Enumerable.Range(0, 200).Select(i => Rolls(30_000_000 + i, 0, 0x10000001) - Rolls(30_000_000 + i + climax, throb, 0x10000001 + (uint)who)).ToList();
                Check($"{what}: rolled apart, and not a set step", step.Average(Math.Abs) > .2 && step.Select(s => Math.Round((s + 1) % 1, 2)).Distinct().Count() > 50, (step.Average(Math.Abs), step.Select(s => Math.Round((s + 1) % 1, 2)).Distinct().Count()));
            }
            var (slow, fast) = (Flies(30), Flies(144));
            Check("a strand gets as far at 30 frames a second as at 144", MathF.Abs(slow - fast) < .05f, (slow, fast));
        } finally {
            foreach(var what in new[] { "IEnumerable`1.GetEnumerator", "IEnumerable.GetEnumerator" }) StandIn.Answers.TryRemove(what, out _);   // (who's around: Dalamud's other lists are answered by the same name)
        }
    }

    private static double Rolls(int climax, int throb, uint who) => ((Random)Headless.Dll.GetType("GrabbySlappy.ClimaxDice", true)!.GetMethod("Of", Headless.Any)!.Invoke(null, [climax, throb, who])!).NextDouble();

    private static int Next(int last) => (int)Headless.Dll.GetType("GrabbySlappy.ClimaxDice", true)!.GetMethod("Next", Headless.Any)!.Invoke(null, [last])!;

    private static float Flies(int frames) {
        Headless.Around(you, pal);
        var h = Headless.Start();
        var strand = ((Array)h.Get("shots.cumStrands")!).GetValue(0)!;
        foreach(var (field, value) in new (string, object)[] { ("On", true), ("Born", 1000.0), ("Count", 5), ("Spacing", .04f), ("Floor", float.NaN) }) Headless.Set(strand, field, value);
        var points = ((Array)Headless.PairValue(strand, "P")!).Cast<object>().ToList();
        foreach(var p in points) foreach(var (field, value) in new (string, object)[] { ("State", 1), ("OutAt", 1000.0), ("At", new Vector3(100, 9, 80)), ("Speed", new Vector3(2, 0, 0)) }) Headless.Set(p, field, value);
        for(var i = 1; i <= frames; i++) h.Call("shots.StepStrands", you.Address, 1000 + i / (double)frames, 1f / frames, Array.Empty<nint>());
        return ((Vector3)Headless.PairValue(points[0], "At")!).X - 100;
    }

    private static int Number(string sent) => JsonDocument.Parse(sent).RootElement.GetProperty("cl")[0].GetInt32();

    private static (List<string> Shots, string Sent) Yours(int last = 0) {
        Headless.Around(you, pal);
        var h = Headless.Start();
        (h["Enabled"], h["climaxStartCount"]) = (true, last);
        var said = new StringBuilder("{\"_\":0");
        return (Shot(h, () => {
            h.Call("climaxes.Start", false);
            h.Call("climaxes.ClimaxSyncState", said);
        }), said.Append('}').ToString());
    }

    private static List<string> Theirs(string sent, int before) {
        Headless.Around(pal, you);
        var h = Headless.Start();
        h["Enabled"] = true;
        var remote = Headless.New("RemotePlayer", ("Uid", "TESTAPAL22"), ("Owner", you.Address), ("ClimaxCount", 0), ("ClimaxStarts", before), ("ReceiverStarts", 0));
        h.Put("remotes", "TESTAPAL22", remote);
        using var state = JsonDocument.Parse(sent);
        return Shot(h, () => {
            h.Call("climaxes.ReceiveClimaxSync", remote, state.RootElement);
            h.Call("climaxes.UpdateOthers", pal.Address);
            h.Call("climaxes.PoseClimaxShafts");
        });
    }

    private static List<string> Shot(Headless h, Action start) {
        var clock = (Stopwatch)h.Get("clock")!;
        var ticks = typeof(Stopwatch).GetField("_elapsed", Headless.Any)!;
        clock.Stop();
        void At(double seconds) => ticks.SetValue(clock, (long)(seconds * Stopwatch.Frequency));
        At(1000);
        start();
        var all = new List<string>();
        foreach(var throb in Throbs) {
            At(1000 + throb + 0.001);
            foreach(var strand in (IEnumerable)h.Get("shots.cumStrands")!) Headless.Set(strand, "On", false);
            ((IList)h.Get("shots.shotsDue")!).Clear();
            h.Call("climaxes.ApplyClimax");
            var said = new List<string>();
            foreach(var strand in (IEnumerable)h.Get("shots.cumStrands")!)
                if(strand.GetType().GetField("On")!.GetValue(strand) is true)
                    said.Add("strand " + Fields(strand, "Count", "Spacing", "Strength", "Aim", "Wiggle", "WigglePhase") + string.Concat(((Array)strand.GetType().GetField("P")!.GetValue(strand)!).Cast<object>().Select(p => $" ({Fields(p, "Speed", "Width", "Jitter")})")));
            // (without when, which is this screen's own, and who)
            foreach(var due in (IEnumerable)h.Get("shots.shotsDue")!)
                if(due is System.Runtime.CompilerServices.ITuple of) said.Add("drop " + string.Join(" ", Enumerable.Range(1, of.Length - 1).Where(i => of[i] is not nint).Select(i => $"{of[i]:R}")));
            if(said.Count > 0) all.Add(string.Join("\n     ", said));
        }
        return all;
    }

    private static string Fields(object of, params string[] names) => string.Join(" ", names.Select(n => of.GetType().GetField(n)?.GetValue(of) is IFormattable value ? value.ToString("R", null) : "-"));
}
