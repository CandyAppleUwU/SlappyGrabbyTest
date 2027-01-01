using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace GrabbySlappy.Tests;

internal static unsafe partial class Program {
    private static float Flat(Vector3 by) => new Vector2(by.X, by.Z).Length();
    /// <summary>Whatever's put up and can be dyed has its colours in its menu. (A jacuzzi had none, and so no menu at all)</summary>
    private static void Coloured() {
        _ = Party;
        var garden = Headless.Kind("GardenDyes")!.GetMethod("Words", Headless.Any)!; var party = Headless.Kind("PartyDyes")!.GetMethod("Words", Headless.Any)!; var all = (IEnumerable)Headless.Kind("PropPack")!.GetProperty("Rigs", Headless.Any)!.GetValue(h.Get("propPack")!)!; var stood = Headless.Dll.GetType("SlappyProps.PropScene")!.GetMethod("Fixture", Headless.Any)!; var seen = 0;
        foreach(dynamic pair in all) { string type = pair.Key; dynamic rig = Open.Of(pair.Value); if(!(bool)stood.Invoke(null, [(string)rig.Kind])! || garden.Invoke(null, [type]) == null && party.Invoke(null, [type]) == null) continue; var game = props.Games.Of((string)rig.Kind); if(game == null) continue; seen++; Check(game.Words(type) != null, type + ": its colours are written down, and its menu doesn't know them"); }
        Check(seen > 15, "hardly any looked at", seen); if(looks) Console.WriteLine($"     {seen} with colours");
    }
    /// <summary>A tub's lights, and a ring on its water: in the middle, small enough, no table under it; along with the tub, to be got on, on the ground once the tub's gone.</summary>
    private static void TubExtras(string type) {
        _ = Party; stands = Stood; var tub = Up(type, Stood + new Vector3(0, 0, 2.8f)); Frames(5); dynamic Game() => props.Games.Of((string)tub.P.Rig.Kind);
        bool There(int part) { var parts = (IList)Game().Parts(tub).It!; return ((Vector3)Headless.Field(parts[part]!.GetType(), "Scale")!.GetValue(parts[part])!).X > .01f; }
        int glows = tub.P.Rig.Garden.Glows; Check(glows > 0, type + ": no lights made"); Check(!There(glows), type + ": lit by itself"); Check((bool)props.Scene.SetLit((long)me, (long)tub.P.Id, true), type + ": can't be lit"); Frames(2); Check(There(glows), type + ": lit, and not to be seen"); props.Scene.SetLit((long)me, (long)tub.P.Id, false); Frames(2); Check(!There(glows), type + ": never out again");
        Check((bool)Headless.Kind("TubFloats")!.GetMethod("Is", Headless.Any)!.Invoke(null, [((Open)tub.P).It])!, type + ": no room in its middle");
        var table = type == "rp_hottub" ? 10 : 14; props.Scene.SetPose((long)me, (long)tub.P.Id, 1); Frames(2); Check(There(table), type + ": no table"); object floats = Party.TubFloats.It; dynamic? ring = null;
        foreach(var one in new[] { "rp_ring", "rp_float_donut", "rp_float_duck", "rp_float_flamingo" }) {
            Till(4, () => false); floats.GetType().GetMethod("Puts", Headless.Any)!.Invoke(floats, [((Open)tub).It, one]); Frames(150); ring = Party.TubFloats.In(tub); Check(ring != null && (string)ring!.P.Type == one, $"{type}: no {one} in it", (string?)ring?.P.Type); if(ring == null) return;
            Vector3 at = ring.P.Grip.At, mid = tub.P.Grip.At; float water = mid.Y + (float)tub.P.Rig.Wet * (float)tub.P.Size; float[] box = ring.P.Rig.Box; var far = new[] { -box[0], box[3], -box[1], box[4] }.Max() * (float)ring.P.Size;
            if(looks) Console.WriteLine($"     {type}, {one}: {far * 100:0} cm out at {(float)ring.P.Size * 100:0} %, {(at.Y - water) * 1000:0} mm over the water, {Flat(at - mid) * 100:0.0} cm off the middle"); Check(MathF.Abs(at.Y - water) < .02f, $"{type}, {one}: not on the water", at.Y - water); Check(Flat(at - mid) < .06f, $"{type}, {one}: not in the middle", Flat(at - mid)); Check(far < .66f, $"{type}, {one}: too big for it", far); Check(!There(table), $"{type}, {one}: the table's through it");
        }
        // the tub's moved: it goes along
        var there = Stood + new Vector3(1.5f, 0, 3.4f); props.Scene.Put((long)tub.P.Id, there, 1f); Frames(20); Vector3 now = ring!.P.Grip.At, tubAt = tub.P.Grip.At; Check(Flat(now - tubAt) < .06f && Party.TubFloats.In(tub) != null, type + ": left behind", now - tubAt); Check(Flat((Vector3)ring.P.PutAt - tubAt) < .06f, type + ": the others have it where the tub was", (Vector3)ring.P.PutAt - tubAt);
        // somebody in the tub, and one on the ring
        Party.Seats.Click(tub); Check(Till(16, () => ((string)Party.Seats.Mine).Length > 0), type + ": in it"); Frames(150); float edge = new[] { -(float)ring.P.Rig.Box[0], (float)ring.P.Rig.Box[3] }.Max() * (float)ring.P.Size; foreach(var bone in new[] { "j_kosi", "j_sebo_c", "j_asi_b_l", "j_asi_b_r" }) { var p = Drawn(bone); var out_ = Flat(p - (Vector3)ring.P.Grip.At); if(looks) Console.WriteLine($"     {type}: {bone} {out_ * 100:0} cm from its middle (it's {edge * 100:0}), {(p.Y - ((Vector3)ring.P.Grip.At).Y) * 100:0} cm over the water"); Check(out_ > edge - .02f || p.Y < ((Vector3)ring.P.Grip.At).Y + (float)ring.P.Rig.Box[2] * (float)ring.P.Size - .02f, $"{type}: {bone} is in the ring", out_); }
        Party.Seats.Click(ring); Check(Till(16, () => (string)Party.Seats.Mine == (string)ring.Key), type + ": never on the ring", (string)Party.Seats.Mine); Frames(160); Check(Flat(Drawn("j_kosi") - (Vector3)ring.P.Grip.At) < .45f && Finite(), type + ": not on it", Flat(Drawn("j_kosi") - (Vector3)ring.P.Grip.At)); Party.Seats.GetUp(); Till(5, () => !(bool)Party.Seats.Any); stands = Stood; Frames(60);
        // the tub's gone: the ring's on the ground, as big as they're made
        Gone(tub); Frames(20); Check(((Vector3)ring.P.Grip.At).Y < Stood.Y + .25f, type + ": hangs in the air", ((Vector3)ring.P.Grip.At).Y - Stood.Y); Check((float)ring.P.Size >= 1, type + ": still small", (float)ring.P.Size); Gone(ring); Frames(3);
    }
}
