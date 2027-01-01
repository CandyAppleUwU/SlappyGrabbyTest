using System;
using System.Collections.Generic;
using System.Linq;

namespace GrabbySlappy.Tests;

/// <summary>Your screen and your pair's own, both real (SkinWorld, OtherScreen): shots land on the pair on both, either of you goes to another zone or world, and
/// what each says gets to the other a moment later.</summary>
internal sealed class Two {
    /// <summary>One side of the two-player test.</summary>
    private sealed class Screen(Type world) {
        private T Its<T>(string name) where T : Delegate => world.GetMethod(name, Headless.Any)!.CreateDelegate<T>();
        public Action Begin => Its<Action>(nameof(SkinWorld.Begin));
        public Action<double> Goes { get; } = world.GetMethod(nameof(SkinWorld.Goes), Headless.Any)!.CreateDelegate<Action<double>>();
        public Func<string> State { get; } = world.GetMethod(nameof(SkinWorld.State), Headless.Any)!.CreateDelegate<Func<string>>();
        public Action<string> Hears { get; } = world.GetMethod(nameof(SkinWorld.Hears), Headless.Any)!.CreateDelegate<Action<string>>();
        public Func<string> Wrong => Its<Func<string>>(nameof(SkinWorld.Wrong));
        public Action<int, int, int, bool, double> Shoot => Its<Action<int, int, int, bool, double>>(nameof(SkinWorld.Shoot));
        public Action<int, int> Hits => Its<Action<int, int>>(nameof(SkinWorld.Hits));
        public Func<int, int, bool> Shut => Its<Func<int, int, bool>>(nameof(SkinWorld.Shut));
        public Func<int, float> Lid => Its<Func<int, float>>(nameof(SkinWorld.Lid));
        public Func<int, string> On => Its<Func<int, string>>(nameof(SkinWorld.OnThem));
        public Action Strays => Its<Action>(nameof(SkinWorld.Strays));
        public Action CleanMyself => Its<Action>(nameof(SkinWorld.CleanMyself));
        public Action CleanUp => Its<Action>(nameof(SkinWorld.CleanUp));
        public Action<bool> Sees => Its<Action<bool>>(nameof(SkinWorld.Sees));
        public Action<int> Zone => Its<Action<int>>(nameof(SkinWorld.GoTo));
        public Action<bool> Loads => Its<Action<bool>>(nameof(SkinWorld.Loads));
        public Action Drawn => Its<Action>(nameof(SkinWorld.Drawn));
        public Action Meets => Its<Action>(nameof(SkinWorld.Meets));
        public Action<int, int> Ids => Its<Action<int, int>>(nameof(SkinWorld.Ids));
        public Action<int> Known => Its<Action<int>>(nameof(SkinWorld.Known));
        public Action<bool> Stays => Its<Action<bool>>(nameof(SkinWorld.Stays));
        public Action Syncs => Its<Action>(nameof(SkinWorld.Syncs));
        public Action OffAndOn => Its<Action>(nameof(SkinWorld.OffAndOn));
    }
    private static readonly Screen mine = new(typeof(SkinWorld)), theirs = new(OtherScreen.World);

    private const double Every = 0.2, OnTheWay = 0.15;   // (s: a state of each, and till it's there)

    public readonly Random Dice;
    public bool Connected = true;
    public string TheySay = "";
    private readonly List<(double At, Action<string> To, string Words)> way = new();
    private readonly List<(double At, Action Do)> later = new();
    private double now, statesAt;

    public Two(int seed) {
        Dice = new(seed);
        mine.Begin();
        theirs.Begin();
        Wait(1);
    }

    public void In(double seconds, Action what) => later.Add((now + seconds, what));

    public void Wait(double seconds) {
        for(var till = now + seconds - .001; now < till;) {
            var step = Math.Max(SkinWorld.Step, Math.Min(.1, till - now));
            now += step;
            for(var k = 0; k < later.Count; k++) if(later[k].At <= now) { var what = later[k].Do; later.RemoveAt(k--); what(); }
            for(var k = 0; k < way.Count; k++) if(way[k].At <= now) { way[k].To(way[k].Words); way.RemoveAt(k--); }
            mine.Goes(step);
            theirs.Goes(step);
            if(now < statesAt) continue;
            statesAt = now + Every;
            var (ours, its) = (mine.State(), theirs.State());
            TheySay = its;
            if(Connected) way.AddRange([(now + OnTheWay, theirs.Hears, ours), (now + OnTheWay, mine.Hears, its)]);
        }
    }

    public void Lands(int x, int y, bool strand = false) {
        mine.Shoot(1, x, y, strand, Settles());
        There(x, y, strand);
    }
    public void There(int x, int y, bool strand = false) => theirs.Shoot(0, x, y, strand, Settles());
    private double Settles() => 3.5 + Dice.NextDouble() * 3.5;
    public void HitsEye(int side) { mine.Hits(1, side); theirs.Hits(0, side); }
    public bool ShutHere(int side) => mine.Shut(1, side);
    public bool ShutThere(int side) => theirs.Shut(0, side);
    public float LidThere(int side) => theirs.Lid(side);
    public void TheyClean() => theirs.CleanMyself();
    public void CleanUp() => mine.CleanUp();
    public void TheyCleanUp() => theirs.CleanUp();
    public void TheirPluginOffAndOn() => theirs.OffAndOn();
    public void StraysOnThem() => theirs.Strays();

    private int you = 0x10000001, they = 0x10000003, yourZone = 130, theirZone = 130;
    public void Syncs() { mine.Syncs(); theirs.Syncs(); }
    public void AnotherWorld() => (you, they) = (you + 0x100, they + 0x100);
    public void HomeWorld() => (you, they) = (0x10000001, 0x10000003);
    public void TheirsStays(bool on = true) => theirs.Stays(on);
    public void YoursStays() => mine.Stays(true);
    public void Leave(int zone, bool you = true, bool they = true) {
        if(you) yourZone = zone;
        if(they) theirZone = zone;
        mine.Sees(false); theirs.Sees(false);
        Connected = false;
        way.Clear();
        foreach(var one in Going(you, they)) { one.Zone(zone); one.Loads(true); }
    }
    public void Arrive(bool you = true, bool they = true, double known = 0, int character = 1) {
        mine.Ids(this.you, this.they);
        theirs.Ids(this.they, this.you);
        foreach(var one in Going(you, they)) {
            one.Known(known > 0 ? 0 : character);
            one.Loads(false);
            one.Sees(false);
        }
        Wait(.5);
        foreach(var one in Going(you, they)) one.Drawn();
        Wait(.5 + known);
        foreach(var one in Going(you, they)) one.Known(character);
        Wait(.5);
    }
    private static IEnumerable<Screen> Going(bool you, bool they) { if(you) yield return mine; if(they) yield return theirs; }
    public void Meet() {
        if(yourZone != theirZone) return;
        mine.Meets(); theirs.Meets();
        Connected = true;
        way.Clear();
    }
    public void Travel(int zone, bool you = true, bool they = true, double loads = 3) {
        Leave(zone, you, they);
        Wait(loads);
        Arrive(you, they);
        Meet();
        Wait(8);
    }

    public string OnHere => mine.On(1);
    public string OnThere => theirs.On(0);
    public bool Same => OnHere == OnThere;
    public string Wrong => mine.Wrong() + theirs.Wrong();

    public static bool Has(string on, int x, int y) => on.Split(' ').Any(s => s.TrimStart('~') == $"{x},{y}");
}
