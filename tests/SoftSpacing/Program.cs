using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using FFXIVClientStructs.Havok.Animation.Rig;

namespace GrabbySlappy.Tests;

// A soft shaft keeps the spacing Customize+ gives its bones (source/SoftSpacing.cs, PR #95): out of a made-up profile, on a made-up body, through the built dll.
//   dotnet run            today's Debug build
internal static unsafe class Program {
    private static int failed;
    private static Headless h = null!;
    private static long ms = 1000;

    internal static void Check(string what, bool ok, object? saw = null) {
        Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {what}{(ok ? "" : $": {saw}")}");
        if(!ok) failed++;
    }
    internal static void Case(string what, Func<(bool Ok, object? Saw)> right) {
        try { var (ok, saw) = right(); Check(what, ok, saw); } catch(Exception ex) { Check(what, false, (ex.InnerException ?? ex).ToString()); }
    }

    private static Type Of(string type) => Headless.Dll.GetType("GrabbySlappy." + type, true)!;
    private static MethodInfo Method(Type of, string name) => of.GetMethod(name, Headless.Any)!;

    // ---- the profile

    private static string Bone(int k, Vector3 move, Vector3 turn = default, string more = "") => FormattableString.Invariant(
        $"\"iv_ochinko_{(char)('a' + k)}\":{{\"Translation\":{{\"X\":{move.X},\"Y\":{move.Y},\"Z\":{move.Z}}},\"Rotation\":{{\"X\":{turn.X},\"Y\":{turn.Y},\"Z\":{turn.Z}}},\"Scaling\":{{\"X\":1,\"Y\":1,\"Z\":1}}{more}}}");
    private static string Profile(params string[] bones) => $"{{\"Bones\":{{\"j_kosi\":{{\"Translation\":{{\"X\":0.5,\"Y\":0,\"Z\":0}}}}{string.Concat(bones.Select(b => "," + b))}}}}}";
    private static Vector3[]? Offsets(string json, out string said) {
        object?[] args = [json, Built.ShaftNames, null];
        var moves = (Vector3[]?)Method(Of("SoftProfile"), "Offsets").Invoke(null, args);
        said = (string)args[2]!;
        return moves;
    }
    private static bool Near(Vector3 a, Vector3 b, float within = 1e-5f) => Vector3.Distance(a, b) < within;
    private static bool Near(Vector3[] a, Vector3[] b, float within = 1e-5f) => a.Length == b.Length && a.Zip(b).All(p => Near(p.First, p.Second, within));

    /// <summary>Apart by 1 cm more each, and all of it a little up.</summary>
    private static readonly Vector3[] Spaced = Enumerable.Range(0, 6).Select(k => new Vector3(0, 0.004f, 0.01f * k)).ToArray();

    // ---- on a body

    private static hkaPose* PoseOf(nint actor) => Built.Its;
    private static object New(object? body = null) {
        var of = Of("SoftSpacing");
        body ??= Headless.New("Body");
        var bodyOf = System.Linq.Expressions.Expression.Lambda(typeof(Func<,>).MakeGenericType(typeof(nint), body.GetType()),
            System.Linq.Expressions.Expression.Constant(body), System.Linq.Expressions.Expression.Parameter(typeof(nint))).Compile();
        var poseOf = Delegate.CreateDelegate(of.GetNestedType("PoseOf", Headless.Any)!, typeof(Program).GetMethod(nameof(PoseOf), Headless.Any)!);
        return of.GetConstructors(Headless.Any).Single(c => !c.IsStatic).Invoke([null, Built.ShaftNames, poseOf, bodyOf, (Func<long>)(() => ms)]);
    }
    private static void Do(object on, string what, params object?[] args) => Method(on.GetType(), what).Invoke(on, args);
    private static bool Put(object on, Vector3[]? its, string? pair, float length, float eased, int frame, int bend = 0) =>
        (bool)Method(on.GetType(), "Put").Invoke(on, [(nint)1, Built.Ptr, its, pair, length, eased, frame, bend])!;

    /// <summary>Customize+, after us: each bone moved by its offset, turned with it.</summary>
    private static void Customize(Vector3[] moves) {
        for(var k = 0; k < 6; k++) {
            var bone = Built.Its->ModelPose.Data + Built.First + k;
            var by = Vector3.Transform(moves[k], new Quaternion(bone->Rotation.X, bone->Rotation.Y, bone->Rotation.Z, bone->Rotation.W));
            bone->Translation.X += by.X; bone->Translation.Y += by.Y; bone->Translation.Z += by.Z;
        }
    }

    /// <summary>Soft: each stretch so much shorter, then all of it turned down at its base, after what's done in between.</summary>
    private static readonly Quaternion Down = Quaternion.CreateFromAxisAngle(Vector3.UnitX, 80 * MathF.PI / 180);
    private static Vector3[] Shorter(float length) => Enumerable.Range(0, 6).Select(k => new Vector3(0, 0, 0.024f * k * length)).ToArray();
    private static void Soft(float length, Action between) {
        Built.Pose();
        for(var k = 0; k < 6; k++) Built.Its->ModelPose.Data[Built.First + k].Translation.Z = 0.1f + 0.024f * k * length;
        between();
        for(var k = 0; k < 6; k++) {
            var bone = Built.Its->ModelPose.Data + Built.First + k;
            var at = new Vector3(0, 1, 0.1f) + Vector3.Transform(new Vector3(bone->Translation.X, bone->Translation.Y - 1, bone->Translation.Z - 0.1f), Down);
            (bone->Translation.X, bone->Translation.Y, bone->Translation.Z) = (at.X, at.Y, at.Z);
            (bone->Rotation.X, bone->Rotation.Y, bone->Rotation.Z, bone->Rotation.W) = (Down.X, Down.Y, Down.Z, Down.W);
        }
    }
    /// <summary>Its joints off its base, turned back up.</summary>
    private static Vector3[] Straight() => Built.Shaft().Select(p => Vector3.Transform(p - new Vector3(0, 1, 0.1f), Quaternion.Conjugate(Down))).ToArray();
    /// <summary>What it should be drawn as: the shape it has hard, with its spacing, as much shorter; moved as a whole as much as ever.</summary>
    private static Vector3[] Right(float length) => Enumerable.Range(0, 6).Select(k => new Vector3(0, 0.004f, (0.024f + 0.01f) * k * length)).ToArray();

    private static int Main() {
        Headless.Load(Path.Combine(Headless.Meta("Here"), "..", "..", "source", "bin", "Debug", "GrabbySlappy.dll"));

        Case("a profile's offsets, those of the shaft's bones only", () => {
            var moves = Offsets(Profile(Bone(1, new(0, 0.01f, 0)), Bone(5, new(0.02f, 0, -0.03f))), out _);
            return (moves != null && Near(moves, [default, new(0, 0.01f, 0), default, default, default, new(0.02f, 0, -0.03f)]), moves == null ? "none" : string.Join(' ', moves));
        });
        Case("...an offset and a turn on one bone: turned with it, yaw first of the numbers", () => {
            var yaw = Offsets(Profile(Bone(2, new(0, 0, 0.01f), new(90, 0, 0))), out _);
            var pitch = Offsets(Profile(Bone(2, new(0, 0, 0.01f), new(0, 90, 0))), out _);
            return (Near(yaw![2], new(0.01f, 0, 0)) && Near(pitch![2], new(0, -0.01f, 0)), $"{yaw[2]} {pitch![2]}");
        });
        Case("...none, handed on to the next bones, too far, or no profile at all: left alone, and said why", () => {
            string[] said = new string[5];
            var none = new[] { Profile(), Profile(Bone(0, new(0.01f, 0, 0), default, ",\"PropagateScale\":true")), Profile(Bone(0, new(1, 0, 0))), "{\"Bones\":[]}", "[]" }
                .Select((json, i) => Offsets(json, out said[i]) == null).ToArray();
            return (none.All(n => n) && said.All(s => s.Length > 0) && said[..3].Distinct().Count() == 3, string.Join(" | ", said));
        });
        Case("carried along the shaft: the first whole, what's between them as much shorter", () => {
            var by = new Vector3[6];
            bool Carry(Vector3[] moves, Vector3[] result) => (bool)Method(Of("SoftSpacing"), "Carried").Invoke(null,
                [moves, Enumerable.Repeat(Quaternion.Identity, 6).ToArray(), 0.5f, result, null])!;
            var far = Spaced.Select((s, k) => s + Vector3.UnitX * 0.2f * k).ToArray();
            return (Carry(Spaced, by) && Near(by, Enumerable.Range(0, 6).Select(k => new Vector3(0, 0.004f, 0.005f * k)).ToArray()) &&
                !Carry(far, new Vector3[6]), string.Join(' ', by));
        });

        // ---- which profile, and when it's read
        Case("the profile: read when it's another one or every 5 s, kept between areas, gone with Customize+", () => {
            var (reads, there, which, json) = (0, true, new Guid(1, 0, 0, new byte[8]), Profile(Bone(1, new(0, 0.01f, 0))));
            int? version = 6;
            var its = Activator.CreateInstance(Of("SoftProfile"), Headless.Any, null, [Built.ShaftNames, (Func<int?>)(() => version), (Func<int, Guid?>)(i => i is 0 or 201 && there ? which : null), (Func<Guid, string?>)(_ => { reads++; return json; })], null)!;
            void Look(bool on, int? self, long now, Func<int?>? copy = null) => Do(its, "Look", on, self, copy, now);
            object? Has(string what) => its.GetType().GetProperty(what, Headless.Any)!.GetValue(its);
            var wrong = "";
            void Is(string what, bool so) { if(!so) wrong += $" {what} ({reads}, {Has("Said")});"; }
            Look(false, 0, 1000); Is("off", Has("Moves") == null && reads == 0);
            Look(true, 0, 2000); Is("on", Has("Moves") != null && reads == 1 && (int)Has("Shown")! == 0);
            Look(true, 0, 2500); Look(true, 0, 3100); Is("same one", reads == 1);
            Look(true, 0, 7200); Is("changed in its window", reads == 2);
            which = new Guid(2, 0, 0, new byte[8]); Look(true, 0, 8300); Is("another", reads == 3);
            Look(true, null, 9400); Is("between areas", Has("Moves") != null);
            Look(true, 0, 9500, () => 201); Is("GPose at once", (int)Has("Shown")! == 201);
            Look(true, 0, 10600, () => 202); Is("a copy without it", (int)Has("Shown")! == -1 && Has("Moves") != null);
            version = 7; Look(true, 0, 11700, () => 201); Is("another Customize+", Has("Moves") == null);
            version = null; Look(true, 0, 12800); Is("no Customize+", Has("Moves") == null);
            version = 6; Look(true, 0, 13900); Is("back", Has("Moves") != null);
            there = false; Look(true, 0, 15000); Is("none on", Has("Moves") == null);
            there = true; json = "{"; Look(true, 0, 16100); Is("broken", Has("Moves") == null);
            Look(false, 0, 16200); Is("off again", Has("Moves") == null);
            return (wrong.Length == 0, wrong);
        });

        // ---- on a body
        h = Built.Begin();
        Case("resting bend: the original axes, each parent's bend and only one share of the late translation", () => {
            var on = New();
            var before = Enumerable.Range(0, 6).Select(i => Quaternion.CreateFromAxisAngle(Vector3.UnitY, .12f * i)).ToArray();
            var bends = Enumerable.Range(0, 6).Select(i => Quaternion.CreateFromAxisAngle(Vector3.UnitX, .25f + .2f * i)).ToArray();
            var moves = Spaced.Select((v, i) => Vector3.Transform(v, Quaternion.Conjugate(before[i]))).ToArray();
            void SetTurn(int i, Quaternion q) {
                var b = Built.Its->ModelPose.Data + Built.First + i;
                (b->Rotation.X, b->Rotation.Y, b->Rotation.Z, b->Rotation.W) = (q.X, q.Y, q.Z, q.W);
            }
            foreach(var bend in new[] { -5, 0, 35, 100, 110 }) foreach(var eased in new[] { 0f, .5f, 1f }) {
                Built.Pose();
                var start = Built.Shaft();
                var length = 1 - .45f * eased;
                var late = Math.Clamp(bend, 0, 100) / 100f * eased;
                for(var i = 0; i < 6; i++) SetTurn(i, before[i]);
                var pending = Put(on, moves, null, length, eased, 1, bend);
                var early = start.Select((v, i) => v + new Vector3(0, .004f, .01f * i * length) * (eased - late)).ToArray();
                if(pending != (late > 0) || !Near(early, Built.Shaft())) return (false, ("before", bend, eased));
                // Change orientation independently at each joint. A uniform turn can't catch using the wrong parent.
                for(var i = 0; i < 6; i++) SetTurn(i, bends[i] * before[i]);
                if(pending) Do(on, "AfterSwing", (nint)1, Built.Ptr, length, eased);
                var offset = Spaced[0];
                for(var i = 0; i < 6; i++) {
                    if(i > 0) offset += Vector3.Transform(Vector3.UnitZ, bends[i - 1]) * (.01f * length);
                    early[i] += offset * late;
                }
                if(!Near(early, Built.Shaft())) return (false, ("after", bend, eased));
                Do(on, "TakeOff");
                Customize(moves);
                Do(on, "AsDrawn", 1);
                var drawn = early.Select((v, i) => v + Vector3.Transform(Spaced[i], bends[i]) * (1 - eased)).ToArray();
                if(!Near(drawn, Built.Shaft())) return (false, ("drawn", bend, eased));
            }
            return (true, null);
        });
        Case("an invalid turn after swing cancels only the part already applied", () => {
            var on = New();
            Soft(.55f, () => Put(on, Spaced, null, .55f, 1, 1, 50));
            var early = Built.Shaft();
            var bone = Built.Its->ModelPose.Data + Built.First + 4;
            var turn = bone->Rotation;
            bone->Rotation = default;
            Do(on, "AfterSwing", (nint)1, Built.Ptr, .55f, 1f);
            bone->Rotation = turn;
            Do(on, "TakeOff");
            Customize(Spaced);
            return (Near(Built.Shaft(), early.Select((p, i) => p + Vector3.Transform(Spaced[i], Down) * .5f).ToArray()), null);
        });
        Case("soft and hanging, Customize+ after it: drawn with the spacing it has hard, as much shorter", () => {
            var on = New();
            Soft(0.6f, () => Put(on, Spaced, null, 0.6f, 1, 1));
            Do(on, "TakeOff");
            Customize(Spaced);
            Do(on, "AsDrawn", 1);
            return (Near(Straight(), Right(0.6f), 1e-4f), string.Join(' ', Straight()));
        });
        Case("...half soft: half of it from here, half Customize+'s own", () => {
            var on = New();
            Soft(0.8f, () => Put(on, Spaced, null, 0.8f, 0.5f, 1));
            Do(on, "TakeOff");
            Customize(Spaced);
            var right = Enumerable.Range(0, 6).Select(k => new Vector3(0, 0.004f, 0.024f * k * 0.8f + 0.01f * k * 0.9f)).ToArray();
            return (Near(Straight(), right, 1e-4f), string.Join(' ', Straight()));
        });
        Case("a pair's: measured in one frame, kept from the next, not a frame later than that", () => {
            var on = New();
            var seen = new bool[3];
            for(var f = 1; f <= 3; f++) {
                var frame = f == 3 ? 9 : f;
                Soft(0.6f, () => Put(on, null, "PAIR", 0.6f, 1, frame));
                Do(on, "TakeOff");
                Customize(Spaced);
                seen[f - 1] = Near(Straight(), Right(0.6f), 1e-4f);
                Do(on, "AsDrawn", frame);
            }
            return (!seen[0] && seen[1] && !seen[2], string.Join(' ', seen));
        });
        Case("...one who isn't moved by Customize+: as it was", () => {
            var on = New();
            for(var f = 1; f <= 3; f++) { Soft(0.6f, () => Put(on, null, "PAIR", 0.6f, 1, f)); Do(on, "TakeOff"); Do(on, "AsDrawn", f); }
            return (Near(Straight(), Shorter(0.6f), 1e-4f), string.Join(' ', Straight()));
        });
        Case("not taken off in a frame (its step failed): left alone for 3 s, then on again", () => {
            var on = New();
            var plain = Shorter(0.6f);
            Soft(0.6f, () => Put(on, Spaced, null, 0.6f, 1, 1));
            Do(on, "Over");
            ms += 100;
            Soft(0.6f, () => Put(on, Spaced, null, 0.6f, 1, 2));
            Do(on, "TakeOff");
            var still = Near(Straight(), plain, 1e-4f);
            Do(on, "AsDrawn", 2);
            ms += 3100;
            Soft(0.6f, () => Put(on, Spaced, null, 0.6f, 1, 3));
            var again = Near(Straight(), Right(0.6f), 1e-4f);
            Do(on, "Over");
            return (still && again, $"{still} {again}");
        });

        // ---- said to pairs, and heard
        Case("a pair sees the same bend after measuring the spacing, even while going soft", () => {
            var mine = New();
            var pair = New();
            var frame = 0;
            Vector3[] Draw(object on, string? who, float eased, int bend) {
                var length = 1 - .45f * eased;
                var pending = false;
                Soft(length, () => pending = Put(on, who == null ? Spaced : null, who, length, eased, frame, bend));
                if(pending) Do(on, "AfterSwing", (nint)1, Built.Ptr, length, eased);
                Do(on, "TakeOff");
                Customize(Spaced);
                Do(on, "AsDrawn", frame);
                return Built.Shaft();
            }
            Draw(pair, "PAIR", 1, 0);
            foreach(var eased in new[] { .5f, 1f }) foreach(var bend in new[] { 0, 35, 100 }) {
                frame++;
                if(!Near(Draw(mine, null, eased, bend), Draw(pair, "PAIR", eased, bend))) return (false, (eased, bend));
            }
            frame++;
            return (!Near(Draw(mine, null, 1, 100), Draw(pair, "OTHER", 1, 100)), "reused a previous pair's measurements");
        });
        Case("only an active profile sends spacing and bend, and neither goes in a preset", () => {
            var json = Profile(Bone(1, new(0, 0.01f, 0)));
            Headless.Plugins(new() { ["General"] = _ => (6, 0), ["Profile"] = args => args[0] is Guid ? (0, (string?)json) : (0, (Guid?)new Guid(1, 0, 0, new byte[8])) });
            try {
                var remote = Headless.New("RemotePlayer");
                h["penisSoftSent"] = .8f;
                h.Setting("PenisSoftTransfer", true);
                h.Setting("PenisSoftBend", 100);
                string State(int without = 0) => h.Call("stateOut.Write", without)!.ToString()!;
                if(State().Contains("\"psb\"")) return (false, "no profile yet");
                h.Call("SoftProfileUpdate");
                foreach(var bend in new[] { 100, 35, 0, 130, -5 }) {
                    h.Setting("PenisSoftBend", bend);
                    using var sent = JsonDocument.Parse(State());
                    var d = sent.RootElement;
                    if(d.GetProperty("pst").GetInt32() != 1 || d.TryGetProperty("psb", out _) != (bend > 0)) return (false, bend);
                    h.Call("stateIn.Read", remote, d);
                    if((int)Headless.PairValue(remote, "PenisSoftBend")! != Math.Clamp(bend, 0, 100)) return (false, ("received", bend));
                }
                h.Setting("PenisSoftBend", 100);
                if(State(2).Contains("\"psb\"")) return (false, "on a shortened message");
                h.Setting("PenisSoftTransfer", false);
                var off = State();
                var preset = Headless.SettingsFields("DpsPresetFields").Cast<object>().Any(f => f.ToString() is "PenisSoftTransfer" or "PenisSoftBend");
                return (!off.Contains("\"pst\"") && !off.Contains("\"psb\"") && !preset, preset);
            } finally { Headless.Plugins(null); }
        });
        Case("an older pair, missing spacing or a bad percentage clears an earlier bend", () => {
            var remote = Headless.New("RemotePlayer");
            int Heard(string words) {
                using var msg = JsonDocument.Parse("{\"v\":1,\"h\":[],\"pd\":[1,1],\"ps\":0.6," + words + "}");
                h.Call("stateIn.Read", remote, msg.RootElement);
                return (int)Headless.PairValue(remote, "PenisSoftBend")!;
            }
            foreach(var words in new[] { "\"pst\":1", "\"psb\":100", "\"pst\":0,\"psb\":50", "\"pst\":1,\"psb\":101",
                    "\"pst\":1,\"psb\":-1", "\"pst\":1,\"psb\":3.5", "\"pst\":1,\"psb\":\"50\"" })
                if(Heard("\"pst\":1,\"psb\":65") != 65 || Heard(words) != 0) return (false, words);
            return (true, null);
        });
        Case("disconnect clears the bend on a pair's GPose copy too", () => {
            using var msg = JsonDocument.Parse("""{"v":1,"h":[],"pd":[1,1],"ps":0.8,"pst":1,"psb":65}""");
            h.Call("remoteStates.Take", "PAIR", (nint)0, msg.RootElement);
            var pair = ((System.Collections.IDictionary)h.Get("remotes")!)["PAIR"]!;
            var had = (int)Headless.PairValue(pair, "PenisSoftBend")!;
            h.Call("remoteStates.Drop", "PAIR");
            return (had == 65 && (int)Headless.PairValue(pair, "PenisSoftBend")! == 0, had);
        });
        Case("only a reset of your own settings resets the bend", () => {
            h.Setting("PenisSoftBend", 100);
            var field = Headless.Field(Headless.SettingsType, "PenisSoftBend")!;
            h.Call("DpsSectionReset", 13, Headless.New("Settings"), null);
            var kept = (int)field.GetValue(h.Settings)! == 100;
            h.Call("DpsSectionReset", 13, h.Settings, h.Settings);
            return (kept && (int)field.GetValue(h.Settings)! == 0, field.GetValue(h.Settings));
        });
        Case("...heard: 1 with a softness, nothing else", () => {
            bool Heard(string json) {
                var remote = Headless.New("RemotePlayer");
                h.Call("ReceivePenisSoft", remote, JsonDocument.Parse(json).RootElement);
                return (bool)Headless.PairValue(remote, "PenisSoftTransfer")!;
            }
            const string Pd = "\"pd\":[1,1,0,0,0,1,60,80,1,60,0,0]";
            var yes = Heard($"{{\"ps\":0.5,{Pd},\"pst\":1}}");
            var no = new[] { $"{{\"ps\":0.5,{Pd}}}", $"{{{Pd},\"pst\":1}}", $"{{\"ps\":0.5,{Pd},\"pst\":0}}", $"{{\"ps\":0.5,{Pd},\"pst\":\"1\"}}", $"{{\"ps\":0.5,{Pd},\"pst\":[1]}}" }.Select(Heard).ToArray();
            return (yes && !no.Any(n => n), $"{yes} {string.Join(' ', no)}");
        });
        Case("the settings' defaults: off", () => ((bool)Headless.Field(Headless.SettingsType, "PenisSoftTransfer")!.GetValue(Activator.CreateInstance(Headless.SettingsType))! == false, null));

        Console.WriteLine(failed == 0 ? "all passed" : $"{failed} failed");
        return failed == 0 ? 0 : 1;
    }
}
