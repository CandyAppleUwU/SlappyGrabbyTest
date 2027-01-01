using System;
using System.Collections.Generic;
using System.Linq;

namespace GrabbySlappy.Tests;

/// <summary>"Stays on you through zone changes" (source/CumZones.cs): your pair takes what's on them along to another zone or world, and it's on them there on both screens.</summary>
internal static class ZoneCases {
    private const int Tries = 2;

    private static void Check(string what, Func<Two, bool> right) {
        var wrong = new List<string>();
        for(var seed = 1; seed <= Tries; seed++) {
            var two = new Two(seed);
            two.Syncs();
            two.TheirsStays();
            if(!right(two) || two.Wrong.Length > 0) wrong.Add($"{seed}: here {two.OnHere} there {two.OnThere} {two.Wrong}");
        }
        Program.Check("through zones: " + what, wrong.Count == 0, $"wrong in {wrong.Count} of {Tries} - {wrong.FirstOrDefault()}");
    }

    private static string Covered(Two two) {
        two.Lands(10, 10); two.Lands(20, 20); two.Lands(30, 30); two.Lands(12, 25, true);
        two.Wait(20);
        return two.OnThere;
    }
    private static bool Both(Two two, string on) => two.OnThere == on && two.OnHere == on && on != "none";
    private static bool None(Two two) { two.Wait(15); return two.OnThere == "none" && two.OnHere == "none"; }

    private static void Run() {
        Moves();
        Gone();
        Eyes();
        CleanedHere();
    }

    private static void Moves() {
        Check("both of you in another zone: still on them on both screens", two => { var on = Covered(two); two.Travel(131); return Both(two, on); });
        Check("three zones in a row", two => { var on = Covered(two); two.Travel(131); two.Travel(132); two.Travel(133); return Both(two, on); });
        Check("they go and come back", two => {
            var on = Covered(two);
            two.Travel(131, you: false, they: true);
            two.Travel(130, you: false, they: true);
            return Both(two, on);
        });
        Check("known only a while after you see them there: nothing said of what's on them till then", two => {
            var on = Covered(two);
            var said = "";
            two.Leave(131);
            two.Wait(2);
            two.In(1.5, two.Meet);
            for(var after = 2.0; after < 6; after += .25) two.In(after, () => said += two.TheySay);
            two.Arrive(known: 6);
            two.Wait(20);
            return Both(two, on) && !said.Contains("\"kc");
        });
        Check("another world, the same city: other game ids", two => { var on = Covered(two); two.AnotherWorld(); two.Travel(130); return Both(two, on); });
        Check("another world and zone, and home again", two => {
            var on = Covered(two);
            two.AnotherWorld(); two.Travel(131);
            if(!Both(two, on)) return false;
            two.HomeWorld(); two.Travel(130);
            return Both(two, on);
        });
        Check("you go and come back: theirs still there", two => { var on = Covered(two); two.Travel(131, they: false); two.Travel(130, they: false); return Both(two, on); });
        Check("a zone gone through before it's known who they are", two => {
            var on = Covered(two);
            two.Leave(131); two.Wait(2);
            two.Arrive(character: 0);
            two.There(40, 5);
            two.Wait(1);
            two.Leave(132); two.Wait(2);
            two.Arrive(known: 3); two.Meet(); two.Wait(8);
            return two.Same && Two.Has(two.OnThere, 40, 5) && two.OnThere.Split(' ').Length == on.Split(' ').Length + 1;
        });
        Check("known only a while after they're there, something landed on them before that: all of it", two => {
            var on = Covered(two);
            two.Leave(131); two.Wait(2);
            two.In(1.5, () => two.There(40, 5));
            two.Arrive(known: 3); two.Meet(); two.Wait(8);
            return Two.Has(two.OnThere, 40, 5) && Two.Has(two.OnHere, 40, 5) && two.OnThere.Split(' ').Length == on.Split(' ').Length + 1;
        });
        Check("new cum on them there: beside it", two => {
            var on = Covered(two);
            two.Travel(131);
            two.Lands(40, 5);
            two.Wait(45);
            return two.Same && two.OnThere.Split(' ').Length == on.Split(' ').Length + 1;
        });
    }

    private static void Gone() {
        Check("off: none of it, in another zone", two => { Covered(two); two.TheirsStays(false); two.Travel(131); return None(two); });
        Check("off on a fresh plugin", _ => !(bool)Headless.PairValue(Headless.New("Settings"), "CumThroughZones")!);
        Check("turned off on the way", two => { Covered(two); two.Leave(131); two.TheirsStays(false); two.Wait(3); two.Arrive(); two.Meet(); return None(two); });
        Check("cleaned themselves on the loading screen", two => { Covered(two); two.Leave(131); two.Wait(1); two.TheyClean(); two.Wait(2); two.Arrive(); two.Meet(); return None(two); });
        Check("a clean up on the loading screen", two => { Covered(two); two.Leave(131); two.Wait(1); two.TheyCleanUp(); two.Wait(2); two.Arrive(); two.Meet(); return None(two); });
        Check("cleaned themselves before it's known who they are there", two => {
            Covered(two);
            two.Leave(131); two.Wait(2);
            two.In(1.5, two.TheyClean);
            two.Arrive(known: 3); two.Meet();
            return None(two);
        });
        Check("somebody else logged in", two => { Covered(two); two.Leave(131); two.Wait(2); two.Arrive(character: 2); two.Meet(); return None(two); });
        Check("their plugin turned off and on while loading", two => { Covered(two); two.Leave(131); two.TheirPluginOffAndOn(); two.Wait(2); two.Arrive(); two.Meet(); return None(two); });
        Check("a stranger's, and a strand that lies on the floor too: left behind", two => {
            two.Lands(20, 20);
            two.Wait(20);
            two.StraysOnThem();
            two.Wait(1);
            two.Travel(131);
            return Both(two, "20,20");
        });
        Check("on others: gone, as ever", two => { two.Lands(20, 20); two.Wait(20); two.Travel(131, they: false); return two.OnHere == "none" && two.OnThere == "20,20"; });
    }

    private static void Eyes() {
        Check("an eye shut by what comes along: stays shut", two => {
            two.HitsEye(0); two.Lands(23, 40);
            two.Wait(20);
            two.Travel(131);
            return two.ShutThere(0) && two.ShutHere(0) && two.LidThere(0) > .3f;
        });
        Check("an eye shut by what's not on them any more: opens", two => {
            two.HitsEye(0); two.Lands(10, 10);
            two.Wait(20);
            two.Travel(131);
            return !two.ShutThere(0) && !two.ShutHere(0);
        });
        Check("off: an eye opens", two => {
            two.TheirsStays(false);
            two.HitsEye(0); two.Lands(23, 40);
            two.Wait(20);
            two.Travel(131);
            return !two.ShutThere(0) && !two.ShutHere(0);
        });
        Check("the other eye hit there: both shut", two => {
            two.HitsEye(0); two.Lands(23, 40);
            two.Wait(20);
            two.Travel(131);
            two.HitsEye(1); two.Lands(17, 40);
            two.Wait(20);
            return two.ShutThere(0) && two.ShutThere(1) && two.ShutHere(0) && two.ShutHere(1);
        });
        Check("cleaned on the loading screen: the eye opens", two => {
            two.HitsEye(0); two.Lands(23, 40);
            two.Wait(20);
            two.Leave(131); two.TheyClean(); two.Wait(2); two.Arrive(); two.Meet();
            return None(two) && !two.ShutThere(0) && !two.ShutHere(0);
        });
    }

    private static void CleanedHere() {
        foreach(var (where, world, zone) in new[] { ("zone", false, 131), ("world", true, 131), ("world, the same city", true, 130) }) {
            Check($"cleaned off them here, then another {where}: stays off here", two => {
                Covered(two);
                two.CleanUp();
                two.Wait(5);
                if(world) two.AnotherWorld();
                two.Travel(zone);
                two.Wait(30);
                return two.OnHere == "none" && two.OnThere != "none";
            });
            Check($"a clean up of yours on the way to another {where}: off them, what's new shows", two => {
                Covered(two);
                two.Leave(zone);
                two.Wait(1);
                two.CleanUp();
                two.Wait(1);
                if(world) two.AnotherWorld();
                two.Arrive();
                two.There(40, 5);
                two.Meet();
                two.Wait(20);
                return two.OnHere == "40,5";
            });
        }
        foreach(var stays in new[] { false, true })
            Check($"a clean up of yours in another world, them not back in sight yet: what's new on them shows{(stays ? " (yours stays too)" : "")}", two => {
                if(stays) two.YoursStays();
                Covered(two);
                two.AnotherWorld();
                two.Leave(130);
                two.Wait(2);
                two.Arrive(you: false);
                two.Arrive(they: false);
                two.CleanUp();
                two.Wait(.7);
                two.There(40, 5);
                two.Wait(.6);
                two.Meet();
                two.Wait(30);
                return two.OnHere == "40,5" && Two.Has(two.OnThere, 10, 10);
            });
        Check("cleaned off them here in another world, and home again: stays off here", two => {
            Covered(two);
            two.AnotherWorld(); two.Travel(131);
            two.CleanUp();
            two.Wait(5);
            two.HomeWorld(); two.Travel(130);
            two.Wait(30);
            return two.OnHere == "none" && two.OnThere != "none";
        });
        Check("a clean up of yours on the way to someone you haven't seen for a while: what's on them there shows", two => {
            two.Travel(131, you: false);
            two.Travel(132, they: false);
            two.There(20, 20);
            two.Wait(20);
            two.Leave(131, they: false);
            two.CleanUp();
            two.Wait(2);
            two.In(0, two.Meet);
            two.Arrive(they: false);
            two.Wait(15);
            return two.OnHere == "20,20";
        });
    }
}
