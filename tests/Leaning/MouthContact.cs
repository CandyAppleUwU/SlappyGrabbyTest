using System;
using System.Collections;
using System.Collections.Generic;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Client.Game.Character;

namespace GrabbySlappy.Tests;

internal static partial class Program {
    // The bob starts before the paired animation has them, then has to hand the whole body over: both on one root as Plappy puts them,
    // the same with nobody telling us, or the mouth brought down where they stand.
    private static void AnimatedOral(bool held, bool oneRoot, bool ending = false) {
        var two = new Two();
        var giver = new Figure(Pal, At(0, 0, .5f), yaw: 180, shaft: true);
        var hole = h.Call("DpsDefault", 2);
        h.Put("dpsBender.metresNow", Pal.Address, .2f);
        // Where they stand apart the mouth is still in reach: the back may lean the rest.
        string[] legs = ["n_hara", "j_asi_b_l", "j_asi_b_r", "j_asi_d_l", "j_asi_d_r"];
        string[] parts = oneRoot || ending ? [.. legs, "j_sebo_a", "j_sebo_c", "j_kubi", "j_kao"] : legs;
        var link = new object?[] { Pal.Address, Me.Address, false, hole, (true, 40f, .15f, .6f, false, 0f, 0f, false, 0f) };
        void Go(int frames, bool linked, Action<float> seen) => two.Go(frames, t => {
            giver.Stand();
            var stood = Array.ConvertAll(parts, t.Mine.At);
            h.Going("Mouths", "", linked ? [link] : []);
            h.Call("kissFrame.Apply");
            var moved = 0f;
            for(var i = 0; i < parts.Length; i++) moved = MathF.Max(moved, Vector3.Distance(stood[i], t.Mine.At(parts[i])));
            seen(moved);
        });
        float before = 0, after = 0;
        Go(150, true, moved => before = moved);
        if(oneRoot) giver.Go(Here, 0);
        else if(!ending) two.Mine.Lower = .45f;
        if(held) (h["animationSync.animHeld"], h["animationSync.animHeldAt"]) = (new[] { Me.Address, Pal.Address }, Environment.TickCount64 + 60000);
        Go(ending ? 60 : 240, !ending, moved => {
            if(ending || two.Frame >= 330) after = MathF.Max(after, moved);
        });
        var detail = $"moved {before * 1000:F1} mm before it, {after * 1000:F1} mm after";
        if(ending) {
            var label = held ? "a paired animation takes the body back as the oral link ends" : "an oral pose still eases out when no animation takes it";
            Check(label, before > .2f && (held ? after < 1e-5f : after > .02f), detail);
        } else Check($"a paired animation takes the body back from oral DPS, held {held}, on one root {oneRoot}", before > .2f && after < 1e-5f, detail);
    }

    private static void OralOnOneRoot() {
        var two = new Two();
        var giver = new Figure(Pal, Here, shaft: true);
        var hole = h.Call("DpsDefault", 2);
        h.Put("dpsBender.metresNow", Pal.Address, .2f);
        foreach(var lick in new[] { false, true }) {
            var moved = 0f;
            two.Go(150, t => {
                giver.Stand();
                var hips = t.Mine.At("n_hara");
                h.Going("Mouths", "", [new object?[] { Pal.Address, Me.Address, lick, hole, (true, 40f, .15f, .6f, true, 50f, .04f, true, 0f) }]);
                h.Call("kissFrame.Apply");
                moved = MathF.Max(moved, Vector3.Distance(hips, t.Mine.At("n_hara")));
            });
            Check($"oral DPS on one root kneels nobody, a lick {lick}", moved < 1e-5f, $"hips moved {moved * 1000:F1} mm");
        }
    }

    private static unsafe void MouthContact() {
        AnimatedOral(true, true);
        AnimatedOral(false, true);
        AnimatedOral(false, false);
        AnimatedOral(true, false, ending: true);
        AnimatedOral(false, false, ending: true);
        OralOnOneRoot();
        static float Turn(Quaternion a, Quaternion b) {
            var q = Quaternion.Inverse(a) * b;
            return 2 * MathF.Atan2(new Vector3(q.X, q.Y, q.Z).Length(), MathF.Abs(q.W)) * 180 / MathF.PI;
        }

        // With one seated the legs cannot share a standing plan. Let the moving partner be
        // shorter, the same height, then taller. Neither body may leave the lips behind.
        foreach(var scale in new[] { .88f, 1f, 1.12f }) {
            var seated = new Two(1f, scale, .55f);
            var other = (Character*)Pal.Address;
            var mode = other->Mode;
            float worst = 0, turn = 0;
            Quaternion was = default;
            var landed = true;
            try {
                other->Mode = CharacterModes.InPositionLoop;
                seated.Go(150, t => {
                    t.Theirs.Go(At(.02f * MathF.Sin(t.Time * 4), 0, .55f), 180);
                    var target = KissAt(t, MathF.Min(1, t.Time * 3), new(6f, -3f), false);
                    if(t.Frame < 60) return;
                    landed &= target.HasValue;
                    var q = t.Mine.TurnOf("j_kao");
                    if(was != default) turn = MathF.Max(turn, Turn(q, was));
                    was = q;
                    worst = MathF.Max(worst, Vector3.Distance(t.Theirs.Lip(), t.Mine.Lip()));
                });
            } finally { other->Mode = mode; }
            Check($"a kiss on a seated partner at size {scale} meets with both backs", landed && worst < .005f && turn < 3,
                $"gap {worst * 1000:F2} mm, turn {turn:F2} degrees");
        }

        foreach(var (y, z) in new[] { (.82f, .5f), (.73f, .45f), (.88f, .58f) }) {
            var pair = new Two(apart: .6f);
            float worst = 0, maxTurn = 0, high = float.MinValue, low = float.MaxValue;
            var was = pair.Mine.TurnOf("j_kao");
            pair.Go(300, t => {
                var s = MathF.Sin(t.Time * MathF.Tau);
                var at = At(0, y, z + .01f * MathF.Sin(t.Time * MathF.PI));
                var nod = Vector3.UnitY * .005f * s;
                t.Lean(new(at, -Vector3.UnitZ, MathF.Min(1, t.Time), Lick: true, LegsAt: at, Paced: true,
                    Nod: nod, Sway: 1.5f * s, Fresh: t.Frame == 0, Contact: true));
                var q = t.Mine.TurnOf("j_kao");
                maxTurn = MathF.Max(maxTurn, Turn(was, q));
                was = q;
                if(t.Frame < 180) return;
                var d = t.Mine.Lip() - at;
                low = MathF.Min(low, d.Y);
                high = MathF.Max(high, d.Y);
                worst = MathF.Max(worst, t.Leant ? Vector3.Distance(d, nod) : float.PositiveInfinity);
            });
            Check($"a lick at {y} m follows the moving spot and keeps its nod",
                worst < .01f && maxTurn < 3 && high - low is > .007f and < .013f,
                $"miss {worst * 1000:F2} mm, turn {maxTurn:F2} degrees, nod {(high - low) * 1000:F2} mm");
        }

        // A vertex moves with the other body. The click stays put on that vertex until we select its neighbour.
        var two = new Two();
        var cloud = Headless.New("SkinCloud", ("Done", true));
        ((IDictionary)h.Get("skins.there")!)[Pal.Address] = cloud;
        object Field(string name) => Headless.Field(cloud.GetType(), name)!.GetValue(cloud)!;
        ((List<string>)Field("BoneNames")).Add("n_root");
        ((IDictionary)Field("Rest"))["n_root"] = (Vector3.Zero, Quaternion.Identity, Vector3.One);
        var points = (IList)Field("Vertices");
        for(var i = 0; i < 2; i++)
            points.Add(Headless.New("SkinVertex", ("Rest", new Vector3(i == 0 ? 0f : -.08f, 1.32f, .16f)), ("RestNormal", Vector3.UnitZ),
                ("Bones", new[] { 0 }), ("Weights", new[] { 1f }), ("Kind", "Skin"), ("PartBone", "n_root"), ("Index", i), ("OwnSkin", true)));
        float lag = 0, miss = 0, retarget = 0, end = 0, step = 0;
        var last = Quaternion.Identity;
        var before = Vector3.Zero;
        two.Go(220, t => {
            int vertex = t.Frame < 160 ? 0 : 1;
            var at = new Vector3(vertex == 0 ? .032f * MathF.Sin(t.Time * MathF.Tau) : -.08f, 1.32f, .16f);
            Headless.Set(points[vertex]!, "Rest", at);
            var there = t.Theirs.World(at);
            var target = (Vector3?)h.Call("kissing.KissPose", Me.Address, Pal.Address, vertex, MathF.Min(1, t.Time * 3), new Vector2(8, -4), false);
            if(t.Frame < 60) return;
            if(target == null) throw new InvalidOperationException("No kiss on the selected vertex");
            var head = t.Mine.TurnOf("j_kao");
            if(vertex == 0) {
                lag = MathF.Max(lag, Vector3.Distance(target.Value, there));
                miss = MathF.Max(miss, Vector3.Distance(t.Mine.Lip(), there));
            } else if(t.Frame == 160) retarget = Vector3.Distance(before, target.Value);
            if(t.Frame > 60) step = MathF.Max(step, Turn(last, head));
            end = Vector3.Distance(t.Mine.Lip(), there);
            (before, last) = (target.Value, head);
        });
        Check("a kiss follows the same vertex without lag and glides to a new one", lag < .0001f && retarget is > 0 and < .02f,
            $"lag {lag * 1000:F2} mm, first step {retarget * 1000:F2} mm");
        Check("the tilted lips reach the moving spot and the second spot without a neck snap", miss < .005f && end < .005f && step < 5,
            $"moving {miss * 1000:F2} mm, last {end * 1000:F2} mm, turn {step:F2} degrees");

        foreach(var (name, y, z, legs) in new[] {
            ("high", 1.35f, .33f, false), ("low", 1.15f, .30f, false), ("kneeling", .95f, .45f, true)
        }) {
            var pair = new Two(apart: .7f);
            var middle = At(0, y, z);
            var axis = Vector3.Normalize(new Vector3(0, .1f, -1));
            var rest = pair.Mine.TurnOf("j_sebo_c");
            var neck = pair.Mine.TurnOf("j_kubi");
            var face = pair.Mine.TurnOf("j_kao");
            float worst = 0, snap = 0, nod = 0, body = 0, bend = 0;
            var ok = true;
            pair.Go(240, t => {
                var stroke = axis * (.04f * MathF.Sin(t.Time * MathF.Tau));
                t.Lean(new(middle, axis, MathF.Min(1, t.Time + Dt), Legs: legs, LegsAt: middle, Paced: legs, Stroke: stroke, Contact: true));
                if(t.Frame < 120) return;
                ok &= t.Leant;
                var head = t.Mine.TurnOf("j_kao");
                var now = t.Mine.TurnOf("j_kubi");
                var chest = t.Mine.TurnOf("j_sebo_c");
                if(t.Frame == 120) face = head;
                else snap = MathF.Max(snap, MathF.Max(Turn(neck, now), Turn(last, head)));
                (last, neck) = (head, now);
                var lips = t.Mine.Lip() + .004f * t.Mine.Faces("j_kao");
                worst = MathF.Max(worst, Vector3.Distance(lips, middle + stroke));
                nod = MathF.Max(nod, Turn(face, head));
                body = MathF.Max(body, Turn(rest, chest));
                bend = MathF.Max(bend, MathF.Acos(Math.Clamp(Vector3.Dot(t.Mine.Faces("j_sebo_c"), t.Mine.Faces("j_kao")), -1, 1)) * 180 / MathF.PI);
            });
            Check($"{name} bob brings the mouth to the requested depth with the back, face steady",
                ok && worst < .006f && snap < 5 && nod < 1 && body > 3 && bend < 80,
                $"{worst * 1000:F2} mm off, turn {snap:F2}, nod {nod:F2}, back {body:F2}, head from chest {bend:F2} degrees");
        }
    }
}
