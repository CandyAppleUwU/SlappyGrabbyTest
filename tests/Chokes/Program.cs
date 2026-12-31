using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using Dalamud.Game.ClientState.Objects.SubKinds;

namespace GrabbySlappy.Tests;

// A throat squeezed: how the breath goes and comes back (source/Breath.cs), who may (source/ChokeRules.cs), what's told and heard of it, and that they go down
// with none left (source/Chokes.cs). The built GrabbySlappy.dll outside the game (tests/Contracts/Headless.cs).
//   dotnet run            today's Debug build
internal static class Program {
    private const string PalUid = "TESTAPAL22", MyUid = "TESTASELF4";
    private const float Dt = 1 / 30f;
    private static int failed;
    private static Headless h = null!;
    private static readonly IPlayerCharacter Me = Headless.Someone("Testa Probe", 0, default), Pal = Headless.Someone("Proba Secunda", 2, new(0, 0, 1));

    private static int Main() {
        Headless.Load(Path.Combine(Headless.Meta("Here"), "..", "..", "source", "bin", "Debug", "GrabbySlappy.dll"));
        return Run();
    }

    // (Dalamud's own dlls are only found from there on)
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static int Run() {
        Figure.Answers();
        Breath();
        Asked();
        Down();
        Told();
        Every();
        Console.WriteLine(failed == 0 ? "all ok" : $"{failed} failed");
        return failed == 0 ? 0 : 1;
    }

    private static void Check(string what, bool ok, string saw = "") {
        Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {what}{(ok || saw == "" ? "" : $": {saw}")}");
        if(!ok) failed++;
    }

    // ---------------------------------------------------------------- the breath, by itself

    private static void Breath() {
        static (Action<float, float> Step, Func<float> Left) One() {
            var it = Headless.New("Breath");
            return (it.GetType().GetMethod("Step", Headless.Any)!.CreateDelegate<Action<float, float>>(it), () => (float)it.GetType().GetProperty("Left", Headless.Any)!.GetValue(it)!);
        }
        static float Takes(float squeeze) {
            var (step, left) = One();
            var t = 0f;
            while(left() > 0 && t < 2000) { step(Dt, squeeze); t += Dt; }
            return t;
        }
        float hard = Takes(1), half = Takes(.5f);
        Check("squeezed as hard as it goes: gone in some 25 seconds", MathF.Abs(hard - 25) < .5f, $"{hard:0.0} s");
        Check("half as hard: four times as long", MathF.Abs(half / hard - 4) < .1f, $"{half:0.0} s");
        Check("a hand that only rests there takes none", Takes(0) >= 2000);
        var (go, now) = One();
        for(var t = 0f; t < 20; t += Dt) go(Dt, 1);
        var low = now();
        for(var t = 0f; t < 7; t += Dt) go(Dt, 0);
        Check("let go of: all of it back within seven seconds", low < .25f && now() == 1, $"{low:0.00}, then {now():0.00}");
        go(Dt, float.NaN); go(float.NaN, 1); go(Dt, float.PositiveInfinity);
        Check("a number that's none changes nothing", now() == 1, $"{now()}");
        go(Dt, 1000);
        Check("harder than it goes is as hard as it goes", MathF.Abs(1 - now() - Dt / 25) < 1e-4f, $"{now()}");
    }

    // ---------------------------------------------------------------- a pair's hand on you

    private static object Remote => ((IDictionary)h.Get("remotes")!)[PalUid]!;
    private static object Chokes => h.Its("chokes");
    private static float Left => (float)Chokes.GetType().GetProperty("Left", Headless.Any)!.GetValue(Chokes)!;
    private static bool OnYou => (bool)Chokes.GetType().GetProperty("OnYou", Headless.Any)!.GetValue(Chokes)!;
    private static string Asking => (string)Headless.Field(Chokes.GetType(), "asking")!.GetValue(Chokes)!;
    private static object Rules => Headless.Field(h.Its("consents").GetType(), "Choke")!.GetValue(h.Its("consents"))!;
    private static void Rule(string what) => Rules.GetType().GetMethod(what, Headless.Any)!.Invoke(Rules, [PalUid]);
    private static object? SaysOf(string what) => Headless.PairValue(Remote, "Choke") is { } its ? Headless.Field(its.GetType(), what)!.GetValue(its) : null;
    private static string Said() {
        var text = new StringBuilder();
        Chokes.GetType().GetMethod("State", Headless.Any)!.Invoke(Chokes, [text]);
        return text.ToString();
    }

    private static int Zone(string kind) {
        var all = (Array)Headless.Field(Headless.Dll.GetType("GrabbySlappy.ZoneDef")!, "All")!.GetValue(null)!;
        return Enumerable.Range(0, all.Length).First(i => all.GetValue(i)!.GetType().GetProperty("Kind")!.GetValue(all.GetValue(i))!.ToString() == kind);
    }

    /// <summary>A hand resting on that part of somebody's skin.</summary>
    private static object Hand(nint on, string area) {
        var cloud = Headless.New("SkinCloud");
        ((IList)Headless.Field(cloud.GetType(), "Vertices")!.GetValue(cloud)!).Add(Headless.New("SkinVertex", ("Area", Enum.Parse(Headless.Kind("TouchArea")!, area)), ("Index", 0)));
        return Headless.New("HandHold", ("Side", 0), ("Actor", on), ("Zone", Zone("Skin")), ("ClickedCloud", cloud), ("ClickedVertex", 0));
    }

    private static void Hears(string words) {
        using var message = JsonDocument.Parse("{\"t\":\"state\",\"d\":{\"v\":1,\"h\":[]" + words + "}}");
        h.Call("ReceiveState", PalUid, (nint)0, message.RootElement);
    }

    /// <summary>A pair whose hand is on you there, and wants to squeeze so hard.</summary>
    private static void Start(float squeeze = 1, string area = "Throat") {
        Headless.Around(Me, Pal);
        h = Headless.Start();
        h["syncUid"] = MyUid;
        h["RpPassOut"] = true;
        Hears("");
        Headless.Set(Remote, "Owner", Pal.Address);
        Headless.HandItems(Remote).SetValue(Hand(Me.Address, area), 0);
        Wants(squeeze);
    }
    private static void Wants(float squeeze) {
        var wanted = Array.CreateInstance(Headless.Kind("WantedHold")!, 2);
        wanted.SetValue(Headless.New("WantedHold", ("To", Headless.MyIdent()), ("Zone", Zone("Skin")), ("Squeeze", squeeze)), 0);
        Headless.Set(Remote, "Wanted", wanted);
    }
    private static void Frame(float seconds = Dt) {
        for(var t = 0f; t < seconds - 1e-4f; t += Dt) {
            h["lastDt"] = Dt;
            h.Call("chokes.Update");
        }
    }

    private static void Asked() {
        Start();
        Frame(2);
        Check("not asked yet: nothing's squeezed, and you are asked", !OnYou && Left == 1 && Asking == PalUid && Said() == "", $"{OnYou} {Left} [{Asking}] {Said()}");
        Rule("Once");
        Frame(2);
        Check("a yes for this once: it goes, and they're told", OnYou && Left < 1 && Asking == "" && Said().StartsWith($",\"chk\":[\"{PalUid}\"],\"brt\":", StringComparison.Ordinal), $"{OnYou} {Left} [{Asking}] {Said()}");
        var had = Left;
        h.Call("chokes.GetFree");
        Frame(1);
        Check("enough: it's over at once, a refusal is said, nothing's asked again", !OnYou && Left > had && Asking == "" && Said().Contains($"\"chn\":[\"{PalUid}\"]") && !Said().Contains("chk"), $"{OnYou} {Left} [{Asking}] {Said()}");
        Start();
        h["SyncPairs"] = new[] { Headless.New("SyncPair", ("Uid", PalUid), ("ChokeOk", true)) };
        Frame(1);
        Check("ticked: without a question", OnYou && Asking == "");
        h.Call("chokes.GetFree");
        Frame();
        Check("...and enough counts then too", !OnYou);
        Start();
        h["ShowNsfwOptions"] = false;
        Frame(1);
        Check("the 18+ options out of sight: a no without a question", !OnYou && Asking == "" && Said() == $",\"chn\":[\"{PalUid}\"]", $"{OnYou} [{Asking}] {Said()}");
        Start();
        h["SyncPairs"] = new[] { Headless.New("SyncPair", ("Uid", PalUid), ("ChokeOk", true)) };
        h["ShowNsfwOptions"] = false;
        Frame(1);
        Check("...but whoever's ticked is still allowed, and enough is still enough", OnYou);
        h.Call("chokes.GetFree");
        Frame();
        Check("......the way out with them out of sight too", !OnYou);
        foreach(var tick in new[] { "DpsOk", "LewdOk", "TouchOk" }) {
            Start();
            h["SyncPairs"] = new[] { Headless.New("SyncPair", ("Uid", PalUid), (tick, true)) };
            Frame();
            Check($"{tick} is no yes to it", !OnYou && Asking == PalUid);
        }
        Start(area: "Legs");
        Rule("Once");
        Frame(1);
        Check("a hand anywhere else squeezes nothing", !OnYou && Asking == "");
        Start(0);
        Frame(1);
        Check("one that only rests on it: nothing's asked", !OnYou && Asking == "");
    }

    private static string Stage => h.Get("passedOut.sleepy") is var s ? s!.GetType().GetProperty("Now", Headless.Any)!.GetValue(s)!.ToString()! : "";
    private static void Down() {
        foreach(var wanted in new[] { true, false }) {
            Start();
            h["RpPassOut"] = wanted;
            Rule("Once");
            var t = 0f;
            for(; t < 40 && Stage == "Awake"; t += Dt) { Frame(); h.Call("passedOut.Update"); }
            if(!wanted) { Check("passing out not wanted: never, out of breath or not", Stage == "Awake" && Left == 0, $"{Stage} {Left}"); continue; }
            Check("no breath left: down", Stage == "Going" && MathF.Abs(t - 25) < 1, $"{Stage} after {t:0.0} s");
            Frame();
            var sleepy = h.Get("passedOut.sleepy")!;
            var left = (float)sleepy.GetType().GetProperty("Left", Headless.Any)!.GetValue(sleepy)!;
            Check("...for some twenty seconds, not the minute of a bottle too many", left is > 18 and <= 20, $"{left:0.0} s");
            Check("...and nobody squeezes somebody who's out", !OnYou && Left > 0, $"{OnYou} {Left}");
        }
        h.Call("chokes.Clear");
        Check("turned off: all of it back, nobody's yes left", Left == 1 && !OnYou && Said() == "", Said());
    }

    // ---------------------------------------------------------------- your hand on a pair

    private static void Told() {
        Start(0);
        var mine = Hand(Pal.Address, "Throat");
        Headless.Set(mine, "Squeeze", .6f);
        h.Put(Headless.OwnHands, mine);
        float Shown() => (float)Headless.HandValue(mine, "SqueezeShown")!;
        float Want() => (float)Headless.HandValue(mine, "Squeeze")!;
        Frame(1);
        Check("they haven't said yes: your fingers don't close", Shown() == 0 && Want() == .6f, $"{Shown()} {Want()}");
        h["ShowNsfwOptions"] = false;
        Frame();
        Check("the 18+ options out of sight: none is begun", Want() == 0);
        h["ShowNsfwOptions"] = true;
        Headless.Set(mine, "Squeeze", .6f);
        Hears($",\"chk\":[\"{MyUid}\"],\"brt\":0.4");
        Frame(2);
        Check("they have: they do, and their breath's seen", MathF.Abs(Shown() - .6f) < 1e-3f && MathF.Abs((float)SaysOf("Breath")! - .4f) < .01f, $"{Shown()} {SaysOf("Breath")}");
        Hears($",\"chn\":[\"{MyUid}\"]");
        Frame(1);
        Check("a no: open again and let go of, all their breath back", Shown() == 0 && Want() == 0 && (float)SaysOf("breath")! == 1, $"{Shown()}");
        foreach(var bad in new[] { "\"brt\":-5", "\"brt\":1e30", "\"brt\":\"x\"", "\"chk\":5,\"chn\":{}", "\"chk\":[1,null,\"\",{}]" }) {
            Hears("," + bad);
            Check($"nonsense is taken for nothing: {bad}", (float)SaysOf("breath")! is >= 0 and <= 1 && ((ICollection)Enumerable.ToList(((IEnumerable)SaysOf("takes")!).Cast<string>())).Count == 0);
        }
        Headless.Set(mine, "Squeeze", .6f);
        Hears($",\"chk\":[\"{MyUid}\"],\"rpo\":[2,1,0,10,0.2]");
        h.Call("passedOut.Update");
        Frame();
        Check("they're out: over, and not on again by itself as they wake", Want() == 0, $"{Want()}");
    }

    private static void Every() {
        Start();
        Rule("Once");
        var update = Chokes.GetType().GetMethod("Update", Headless.Any)!.CreateDelegate<Action>(Chokes);
        h["lastDt"] = 1e-5f;
        for(var i = 0; i < 50; i++) update();
        long from = GC.GetAllocatedBytesForCurrentThread(), made = StandIn.Bytes;
        for(var i = 0; i < 100; i++) update();
        var leaves = (GC.GetAllocatedBytesForCurrentThread() - from - (StandIn.Bytes - made)) / 100;
        Check("every frame: nothing for the garbage collector", leaves == 0, $"{leaves} bytes a frame");
    }
}
