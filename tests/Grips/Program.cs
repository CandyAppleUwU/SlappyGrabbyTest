using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection;

namespace GrabbySlappy.Tests;

// How fingers lie round a thing: the grip of every kind of hold on two hands, which hold each prop has, and what's kept of them. The built
// dll outside the game (tests/Contracts/Headless.cs). numbers.txt was written by the build before any of it was taken out of Plugin (ec566ae).
//   dotnet run            today's Debug build
//   dotnet run -- write   numbers.txt anew: only for a new case, never to make this pass
internal static class Program {
    private static readonly List<(string Name, string Said)> seen = new();
    private static int failed;

    private static void Check(bool right, string what, object? saw = null) {
        Console.WriteLine($"{(right ? "ok  " : "FAIL")} {what}{(right || saw == null ? "" : $": {saw}")}");
        if(!right) failed++;
    }

    private static readonly bool looks = Environment.GetEnvironmentVariable("SEE") == "1";
    private static int Main(string[] args) {
        Headless.Load(Path.Combine(Headless.Meta("Here"), "..", "..", "source", "bin", "Debug", "GrabbySlappy.dll"));
        return Run(args is ["write"]);   // (Dalamud's types are there only from here on)
    }

    private static int Run(bool write) {
        Hands();
        Worked();
        Was.GripPlaceAt = (cup, width) => (float[])Ask("GripPlaceAt", cup, width)!;
        Measured.Run(Check, Holds, Method("RpGripWork", 5), at => Ask("RpFormFrom", at)!);
        Tray();
        Typing();
        Props();
        Kept();
        var file = Path.Combine(Headless.Meta("Here"), "numbers.txt");
        if(write) File.WriteAllLines(file, seen.Select(s => $"{s.Name}: {s.Said}"));
        var were = File.ReadAllLines(file).Select(l => l.Split(": ", 2)).ToDictionary(l => l[0], l => l[1]);
        Check(were.Keys.Order().SequenceEqual(seen.Select(s => s.Name).Order()), "the cases are those of numbers.txt");
        foreach(var part in seen.GroupBy(s => s.Name.Split(',')[0])) {
            var off = part.Where(s => !were.TryGetValue(s.Name, out var was) || !Same(was, s.Said)).Select(s => s.Name).ToList();
            var exact = part.Count(s => were.TryGetValue(s.Name, out var was) && was == s.Said);
            Check(off.Count == 0, $"{part.Key}: as it was, {part.Count()} of them, {exact} to the bit", string.Join("; ", off.Take(5)));
        }
        Console.WriteLine(failed == 0 ? "all passed" : $"{failed} failed");
        return failed == 0 ? 0 : 1;
    }

    /// <summary>The same, but for what another processor rounds otherwise.</summary>
    private static bool Same(string was, string now) {
        if(was == now) return true;
        string[] a = was.Split(' '), b = now.Split(' ');
        return a.Length == b.Length && a.Zip(b).All(p => p.First == p.Second || float.TryParse(p.First, CultureInfo.InvariantCulture, out var x) && float.TryParse(p.Second, CultureInfo.InvariantCulture, out var y) && MathF.Abs(x - y) < 2e-5f);
    }

    // ---- by name, wherever it is

    private static IEnumerable<Type> Ours => Headless.Dll.GetTypes().Where(t => t.FullName!.StartsWith("GrabbySlappy.") && !t.Name.Contains('<'));
    private static MethodInfo Method(string name, int parameters) =>
        Ours.SelectMany(t => t.GetMethods(Headless.Any | BindingFlags.DeclaredOnly)).Single(m => m.Name == name && m.IsStatic && m.GetParameters().Length == parameters);
    private static object? Ask(string name, params object?[] args) => Method(name, args.Length).Invoke(null, args);
    private static object? Of(object on, string name) => Headless.Field(on.GetType(), name)!.GetValue(on);

    private static string Said(object? of) => of switch {
        null => "none",
        float f => f.ToString("R", CultureInfo.InvariantCulture),
        bool b => b ? "1" : "0",
        Vector3 v => $"{Said(v.X)} {Said(v.Y)} {Said(v.Z)}",
        Array all => string.Join(' ', all.Cast<object>().Select(Said)),
        _ => of.ToString()!,
    };

    // ---- two hands: a tall body's, and a Lalafell's, whose fingers' last joints have no bones

    private static readonly Dictionary<string, (object Form, float Palm)> hands = new();

    private static void Hands() {
        // (in palm lengths: x along the fingers, y out of the palm, z to the thumb's side. Thumb, index, middle, ring, little)
        Hand("tall", .096f, true, [new(.29f, .11f, .27f), new(.985f, -.012f, .236f), new(1, 0, 0), new(.985f, -.006f, -.232f), new(.945f, .008f, -.478f)], [.76f, .52f, .57f, .53f, .42f], new(.62f, .20f, .74f));
        Hand("small", .043f, false, [new(.31f, .13f, .30f), new(.97f, -.02f, .262f), new(1, 0, 0), new(.965f, -.01f, -.255f), new(.90f, .02f, -.51f)], [.69f, .45f, .49f, .455f, .37f], new(.58f, .24f, .76f));
    }

    private static void Hand(string name, float palm, bool three, Vector3[] root, float[] first, Vector3 thumb) {
        string[] fingers = ["oya", "hito", "naka", "kusu", "ko"];
        var form = Ask("RpFormFrom", (Func<string, Vector3?>)(joint => {
            var f = Array.FindIndex(fingers, n => joint.Contains($"_{n}_"));
            var way = f == 0 ? Vector3.Normalize(thumb) : Vector3.Normalize(new Vector3(.99f, .10f, 0));
            return joint[^1] switch { 'a' => root[f], 'b' => root[f] + way * first[f], _ => three ? root[f] + way * (first[f] * 1.56f) : null };
        }))!;
        hands[name] = (form, palm);
        seen.Add(($"hand, {name}", $"{Said(Of(form, "Root"))} {Said(Of(form, "Part"))} {Said(Of(form, "ThumbWay"))} {Said(Of(form, "Three"))}"));
    }

    // ---- each kind of hold

    private static object How(string kind, float radius, params (string, object?)[] more) =>
        Headless.New("RpHow", [("Kind", Enum.Parse(Ours.Single(t => t.Name == "RpHoldKind"), kind)), ("Radius", radius), .. more]);

    private static readonly (string Name, Func<object> How, float Spot)[] Holds = [
        ("Wrap, a glass", () => How("Wrap", .0374f), .06f), ("Wrap, a thin bar", () => How("Wrap", .0050f, ("Barred", true)), 0), ("Wrap, a mug", () => How("Wrap", .0045f, ("Turned", 82f), ("OverX", .0654f), ("OverY", -.0089f)), .05f),
        ("Wrap, along", () => How("Wrap", .0140f, ("Along", true)), 0), ("Wrap, a cone", () => How("Wrap", .0300f, ("Cone", .1f)), 0), ("Wrap, upended and low", () => How("Wrap", .0200f, ("Upended", true), ("Low", .02f)), 0),
        ("Cup", () => How("Cup", .0165f), .01f), ("Palm, small", () => How("Palm", .0450f), .01f), ("Palm, large", () => How("Palm", .0760f), .02f),
        ("Pinch, a stick", () => How("Pinch", .0030f), 0), ("Pinch, a shot", () => How("Pinch", .0180f), .02f), ("Pinch, a cup's handle", () => How("Pinch", .0037f, ("Turned", 114f), ("OverX", .0604f), ("OverY", .0267f)), .03f),
        ("Pinch, a fry", () => How("Pinch", .0038f, ("Front", true)), 0), ("Pinch, a neck", () => How("Pinch", .0140f, ("Front", true), ("Above", .16f)), 0), ("Pinch, a dart", () => How("Pinch", .0036f, ("Upended", true)), 0),
        ("Between, easy", () => How("Between", .0039f), 0), ("Between, raised", () => How("Between", .0039f, ("Pose", 1)), 0), ("Between, cupped", () => How("Between", .0039f, ("Pose", 3)), 0),
        ("Between, at the lips", () => How("Between", .0039f, ("Pose", 4)), 0), ("Between, carried", () => How("Between", .0039f, ("Pose", 5)), 0), ("Between, a cigar carried", () => How("Between", .0092f, ("Pose", 6)), 0), ("Between, deep", () => How("Between", .0092f, ("Pose", 9)), 0),
        ("Dart", () => How("Dart", .0039f, ("Pose", 2)), 0), ("Dart, back", () => How("Dart", .0039f, ("Pose", 4)), 0), ("Dart, back at the lips", () => How("Dart", .0039f, ("Pose", 7)), 0), ("Dart, plucked", () => How("Dart", .0039f, ("Pose", 8)), 0),
        ("Tips, a match", () => How("Tips", .0012f), 0), ("Tips, a stem", () => How("Tips", .0045f, ("Along", true)), 0), ("Strike", () => How("Strike", .0072f), .0165f), ("Shield", () => How("Shield", 0f), 0), ("Box", () => How("Box", .0278f), .04f),
        ("Slab", () => How("Slab", .0070f, ("Faces", true)), 0), ("Slab, a biscuit", () => How("Slab", .0055f, ("Points", true), ("Front", true)), 0), ("Slab, a taco", () => How("Slab", .0270f, ("Front", true), ("Open", true)), 0), ("Slab, a bag", () => How("Slab", .0285f, ("OverX", .045f)), 0),
        ("Rings", () => How("Rings", .0102f), 0), ("Cradle", () => How("Cradle", .0405f), .05f), ("Clutch", () => How("Clutch", .0110f, ("OverX", .06f)), 0), ("Pistol", () => How("Pistol", .0149f, ("Points", true)), 0), ("Fan", () => How("Fan", .0042f), 0),
        ("Top", () => How("Top", .0360f, ("Pose", 1), ("Above", .05f)), 0), ("Top, hanging", () => How("Top", .0300f, ("Pose", 2), ("Above", .03f)), 0),
        ("Book", () => How("Book", .0120f, ("OverX", .003f), ("OverY", .02f), ("Cone", .07f)), 0), ("Book, at the chest", () => How("Book", .0120f, ("Pose", 1), ("OverX", .003f), ("OverY", .02f), ("Cone", .07f)), 0), ("Book, open", () => How("Book", .0120f, ("Pose", 2), ("OverX", .003f), ("OverY", .02f), ("Cone", .07f)), 0),
        ("Ball", () => How("Ball", .1195f), 0), ("Tip", () => How("Tip", .1195f), 0),
    ];

    private static void Worked() {
        var kinds = Enum.GetNames(Ours.Single(t => t.Name == "RpHoldKind"));
        Check(kinds.All(k => Holds.Any(h => h.Name.Split(',')[0] == k)), $"all {kinds.Length} kinds of hold are asked");
        foreach(var (hand, (form, palm)) in hands) foreach(var (name, how, spot) in Holds) {
            var grip = Ask("RpGripWork", how(), form, palm, 1f, spot);
            seen.Add(($"{name.Split(',')[0]}, {hand}{name[name.Split(',')[0].Length..]}", grip == null ? "none" : $"{Said(Of(grip, "At"))} {Said(Of(grip, "Axis"))} {Said(Of(grip, "Side"))} {Said(Of(grip, "Press"))} {Said(Of(grip, "Shape"))} {Said(Of(grip, "After"))}"));
        }
    }

    /// <summary>A tray on the open hand lies on all five fingers: none of them through it, none hanging under it.</summary>
    private static void Tray() {
        foreach(var (hand, (form, palm)) in hands) {
            var grip = Ask("RpGripWork", How("Palm", .1300f), form, palm, 1f, 0f)!; var shape = (float[])Of(grip, "Shape")!; var under = ((Vector3)Of(grip, "At")!).Y; var root = (Vector3[])Of(form, "Root")!; var part = (float[,])Of(form, "Part")!; var worst = 0f; var says = "";
            for(var f = 0; f < 5; f++) {
                // (its joints as the shape has them: which way each part goes, up out of the palm)
                var first = f == 0 ? 0 : 2 + (f - 1) * 3; var y = root[f].Y; for(var j = 0; j < (f == 0 ? 2 : 3); j++) y += Vector3.Normalize(new Vector3(shape[(first + j) * 6], shape[(first + j) * 6 + 1], shape[(first + j) * 6 + 2])).Y * part[f, j] * (j == 2 ? .6f : 1);
                var off = (under - y - (f == 0 ? .19f : .085f)) * palm * 1000; says += $" {off:0.0}"; worst = MathF.Max(worst, MathF.Abs(off));
            }
            Check(under > .345f, $"a tray on a {hand} hand is clear of the ball of its thumb", under);   // (.32 of a palm out of it, on the hands the game draws)
            Check(worst < 4, $"a tray on a {hand} hand lies on every finger", says + " mm");
        }
    }

    /// <summary>The thumb of the hand that has a phone: on whatever it's sent to type or flick at, on that and not in it.</summary>
    private static void Typing() {
        var thumbed = Headless.Dll.GetType("SlappyProps.ScenePhones")!.GetMethod("Thumbed", Headless.Any)!; var on = Method("RpThumbOn", 7);
        foreach(var (hand, (form, palm)) in hands) foreach(var (what, half, anchor, keys) in new[] { ("phone", .0381f, -.018f, false), ("flip phone", .0240f, -.040f, true) }) {
            var low = (float)Headless.Dll.GetType("SlappyProps.ScenePhones")!.GetMethod("HeldLow", Headless.Any)!.Invoke(null, [keys])!;
            var grip = Ask("RpGripWork", How("Box", half, ("Faces", true), ("OverY", -low), ("Phone", true)), form, palm, palm / .0754f, anchor)!; var size = palm / .0754f; Vector3 at = (Vector3)Of(grip, "At")!, top = (Vector3)Of(grip, "Axis")!, side = (Vector3)Of(grip, "Side")!, screen = Vector3.Cross(top, side);
            var root = ((Vector3[])Of(form, "Root")!)[0]; var part = (float[,])Of(form, "Part")!; var toThumb = MathF.Sign(Vector3.Dot(side, root - at)); var axes = Headless.New("HandAxes", [("Wrist", Vector3.Zero), ("Fingers", Vector3.UnitX), ("Out", Vector3.UnitY), ("Thumb", Vector3.UnitZ), ("Long", 1f)]); var shape = (float[])Of(grip, "Shape")!;
            var lowKnee = 9f; Vector3 Miss(Vector2 to, float up, out float pad) {
                var goal = at + (side * (toThumb * to.X) + top * (to.Y - low - anchor) + screen * (.0062f + up)) * (size / palm); var made = (float[])on.Invoke(null, [shape, new float[84], form, axes, goal, -screen, 1f])!; Vector3 W(int i) => Vector3.Normalize(new(made[i], made[i + 1], made[i + 2]));
                var knee = root + W(0) * part[0, 0]; lowKnee = MathF.Min(lowKnee, Vector3.Dot(knee - goal, screen) * palm / size + .0062f); var tip = root + W(0) * part[0, 0] + W(6) * part[0, 1] * .62f; var off = (tip - goal) * palm / size; pad = Vector3.Dot(off, screen); return off - screen * pad;
            }
            if(looks) { Console.WriteLine($"     {hand}, {what}: root {root:0.00} at {at:0.00} top {top:0.00} screen {screen:0.00} thumb's side {toThumb}"); for(var z = keys ? .05f : .02f; z > (keys ? .015f : -.01f); z -= .005f) Console.WriteLine($"       {z * 1000,4:0}: " + string.Join(" ", Enumerable.Range(-3, 7).Select(i => { var m = Miss(new(i * .005f, z), 0, out var pad); return $"{m.Length() * 1000,5:0.0}/{pad * 1000,4:0.0}"; }))); }
            float worst = 0, deep = 9; var taps = 0; lowKnee = 9; for(var id = 1L; id < 6; id++) for(var t = 0f; t < 30; t += 1 / 30f) { var said = thumbed.Invoke(null, [id, t, keys])!; var tuple = (System.Runtime.CompilerServices.ITuple)said; var pressed = (float)tuple[2]!; if(pressed < .9f) continue; taps++; var m = Miss((Vector2)tuple[1]!, 0, out var pad); worst = MathF.Max(worst, m.Length()); deep = MathF.Min(deep, pad); }
            if(looks) Console.WriteLine($"     off by {worst * 1000:0.0} mm, its pad {deep * 1000:0.0} over the glass, its joint {lowKnee * 1000:0.0}"); Check(taps > 200 && lowKnee > .008f && worst < .008f && deep > .002f, $"a {hand} hand's thumb types on a {what} it holds", $"{taps} looks, off by {worst * 1000:0.0} mm, {deep * 1000:0.0} mm over it");
        }
    }

    // ---- which hold each prop has (without its rig: none of these goes by it)

    private static readonly string[] Types = [
        "rp_rocks", "rp_highball", "rp_shot", "rp_decanter", "rp_shaker", "rp_bottle", "rp_syrup", "rp_juice", "rp_vodka", "rp_sake", "rp_whiskey", "rp_liqueur", "rp_winebottle", "rp_champagne", "rp_water", "rp_can_energy", "rp_can_citrus", "rp_can_cola",
        "rp_wine", "rp_martini", "rp_coupe", "rp_mug", "rp_latte", "rp_coffeepot", "rp_teapot", "rp_milkjug", "rp_cup", "rp_espresso", "rp_teacup", "rp_soda", "rp_shake", "rp_iced", "rp_togo", "rp_beer_amber", "rp_beer_lager", "rp_can_dry", "rp_can_stout",
        "rp_six_amber", "rp_six_lager", "rp_six_dry", "rp_six_stout", "rp_cigar", "rp_cigarbox", "rp_pizzabox", "rp_ashtray", "rp_ashtray_big", "rp_cutter", "rp_matchbox", "rp_match", "rp_torch", "rp_spoon", "rp_lolly", "rp_sandwich", "rp_burger", "rp_pizza", "rp_donut",
        "rp_cookie", "rp_onigiri", "rp_chocolate", "rp_crisp", "rp_popcorn_bit", "rp_fry", "rp_hotdog", "rp_taco", "rp_icecream", "rp_apple", "rp_crisps", "rp_popcorn", "rp_fries", "rp_vape", "rp_vapepen", "rp_lipstick", "rp_joint", "rp_cigarette", "rp_lighter", "rp_pack",
        "rp_newscam", "rp_mic", "rp_pressmic", "rp_basketball", "rp_volleyball", "rp_dart", "rp_pistol", "rp_bubbles", "rp_dumbbell", "rp_fan", "rp_towel", "rp_nothing_of_the_kind",
    ];

    private static void Props() {
        foreach(var type in Types) seen.Add(($"prop, {type}", Said(Ask("RpHowOf", type, null))));
        foreach(var helps in new[] { "page", "wand", "tab", "lid", "straw", "handle", "lens", "top", "cap" }) seen.Add(($"other hand, {helps}", Said(Ask("RpOnHow", helps))));
        for(var pose = 0; pose < 5; pose++) seen.Add(($"smoke, {pose}", Said(Ask("RpSmokeHolds", How(pose is 2 or 4 ? "Dart" : "Between", .0039f, ("Pose", pose)), pose))));
    }

    // ---- what's kept: Grips

    private static object Made(bool atOnce) => Activator.CreateInstance(Ours.Single(t => t.Name == "Grips"), Headless.Any, null, [atOnce], null)!;
    private static object? Of(object grips, string what, object how, float size) =>
        grips.GetType().GetMethods(Headless.Any).Single(m => m.Name == what && m.GetParameters()[0].Name == "how").Invoke(grips, [how, hands["tall"].Form, hands["tall"].Palm, size, 0f]);

    private static void Kept() {
        var (grips, palm) = (Made(false), How("Palm", .0450f));
        Check(Of(grips, "WhenReady", palm, 1) == null, "the first request leaves the work to another thread");
        var ready = (bool)Of(grips, "Ready", palm, 1)!;
        for(var till = Environment.TickCount64 + 30000; !ready && Environment.TickCount64 < till; System.Threading.Thread.Sleep(1)) ready = (bool)Of(grips, "Ready", palm, 1)!;
        var first = Of(grips, "WhenReady", palm, 1);
        Check(ready && first != null && ReferenceEquals(first, Of(grips, "For", palm, 1)), "asked for ahead, it's ready a while later, and the same one from then on");
        Check(!ReferenceEquals(first, Of(Made(false), "For", palm, 1)), "another's are its own");
        // (160 kept: the one just asked for stays, the one longest not asked for goes)
        var second = Of(grips, "For", palm, 2);
        for(var i = 0; i < 158; i++) Of(grips, "For", palm, 3 + i);
        Of(grips, "For", palm, 1);
        Of(grips, "For", palm, 200);
        Check(ReferenceEquals(first, Of(grips, "For", palm, 1)) && !ReferenceEquals(second, Of(grips, "For", palm, 2)), "at the most 160: the one longest not asked for goes");
        Check((bool)Of(Made(true), "Ready", palm, 1)!, "one that works them out at once is always ready");
    }
}
