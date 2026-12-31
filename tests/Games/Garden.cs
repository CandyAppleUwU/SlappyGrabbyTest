using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace GrabbySlappy.Tests;

// Pools and what floats in them, a sauna, a fire, a table to eat at.
internal static unsafe partial class Program {
    private static readonly string[] Pools_ = ["rp_pool_round", "rp_pool_oval", "rp_pool_rect"];
    private static bool Swimming(nint who) { foreach(System.Collections.DictionaryEntry s in (System.Collections.IDictionary)((Open)Party.Swimmers.All).It!) if((nint)s.Key == who) return (bool)s.Value!.GetType().GetProperty("In", Headless.Any)!.GetValue(s.Value)!; return false; }
    private static bool Heads(object pool, out float over) { over = Drawn("j_kao").Y - (float)Party.Swimmers.Water(me); return over > 0; }

    /// <summary>In by itself or by a jump, swimming, stood, on their back, on its side, out: told of, a head that stays over the water, nothing that jumps from one frame to the next.</summary>
    private static void Swims(float tall) {
        _ = Party; var ways = Headless.Kind("SwimWay")!; var does = Headless.Kind("SwimDoes")!; object Way(string n) => Enum.Parse(ways, n);
        foreach(var type in Pools_) {
            mySkeleton->Transform.Scale = new Vector3(tall); stands = Stood; var name = $"{type}, {tall:0.00} tall"; var item = Up(type, Stood + new Vector3(0, 0, 4.2f)); Frames(5); Check((bool)Party.Pools.Any, name + ": isn't there"); Check(Party.Swimmers.You == null, name + ": in it from outside");
            foreach(var how in new[] { "Climb", "Bomb", "Dive" }) {
                stands = Stood; Frames(20); Party.Swimmers.GetIn(item, Enum.Parse(does, how), false); Check(Till(9, () => Party.Swimmers.You != null), $"{name}, {how}: over to it and in"); var jump = 0f; var had = Drawn("j_kosi"); var by = Vector3.Zero; var top = -9f; var still = 0;
                for(var i = 0; i < 100; i++) { Frame(); if((float)h.Get("lastDt")! > .03f) still = 0; var at = Drawn("j_kosi"); var moved = (at - had) / (60 * (float)h.Get("lastDt")!); if(i > 1 && still++ > 1) { if(looks && (moved - by).Length() > .05f) Console.WriteLine($"       {how} frame {i}: {(moved - by) * 1000:0} mm, dt {(float)h.Get("lastDt")! * 1000:0.0}, hop {(float)Party.Swimmers.You.Hops(Now):0.00}, W {(float)Party.Swimmers.You.W:0.00}, {Party.Swimmers.You.Shown}"); jump = MathF.Max(jump, (moved - by).Length()); } (had, by) = (at, moved); top = MathF.Max(top, MathF.Min(Drawn("j_asi_d_l").Y, Drawn("j_asi_d_r").Y) - Stood.Y); }
                if(looks) Console.WriteLine($"     {name}, {how}: a jerk of {jump * 1000:0} mm, the feet up to {top:0.00} m"); Check(jump < .10f, $"{name}, {how}: they jump about", jump); Check(Finite(), $"{name}, {how}: a body that's nowhere"); Check(Heads((object)item, out float over), $"{name}, {how}: the head's under water after", over);
                if(how != "Climb") Check(Told("swim", d => d[2].GetInt32() == (how == "Bomb" ? 1 : 2)), $"{name}, {how}: told of it", Said()); if(how == "Dive") break; Party.Swimmers.GetOut(); Check(Till(9, () => Party.Swimmers.You == null), $"{name}: out again"); Frames(70);
            }
            // round it once, by their legs: all of them stay in it
            var out_ = -9f; var low = 9f; var jerk = 0f; var was = Vector3.Zero; var went = Vector3.Zero; var shown = new HashSet<string>(); var mid = (Vector3)item.P.Grip.At;
            for(var i = 0; i < 300; i++) {
                var a = i / 300f * MathF.Tau; stands = mid + new Vector3(MathF.Sin(a) * 1.25f, 0, MathF.Cos(a) * 1.25f); mySkeleton->Transform.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, a + MathF.PI / 2); Frame(); if(i < 40) continue; shown.Add(Party.Swimmers.You.Shown.ToString());
                var at = Drawn("j_kosi") - stands; var moved = at - was; if(i > 42) jerk = MathF.Max(jerk, (moved - went).Length()); (was, went) = (at, moved); low = MathF.Min(low, Drawn("j_kao").Y - (float)Party.Swimmers.Water(me));
                foreach(var bone in new[] { "j_kao", "j_te_l", "j_te_r", "j_asi_d_l", "j_asi_d_r" }) { var own = InTub(item, bone); out_ = MathF.Max(out_, (float)Party.Pools.Of((long)item.P.Id).Shape.Off(new Vector2(own.X, own.Y), 0f)); }
            }
            if(looks) Console.WriteLine($"     {name}: {string.Join(", ", shown)}, the head {low * 100:0} cm over the water at the lowest, {out_ * 100:0} cm past its edge, a jerk of {jerk * 1000:0} mm");
            Check(shown.Contains("Swim"), name + ": they don't swim", string.Join(", ", shown)); Check(low > -.03f, name + ": the head goes under", low);   // (its joint: the jaw. The eyes are a hand over that)
            Check(out_ < .12f, name + ": through its side", out_); Check(jerk < .03f, name + ": they jerk", jerk);
            // still: on their back near the top, sat on its side; back to swimming
            Frames(30); Party.Swimmers.Mine = Way("Float"); Frames(60); var flat = MathF.Abs(Drawn("j_kao").Y - Drawn("j_kosi").Y); Check(flat < .25f * tall && MathF.Abs(Drawn("j_kosi").Y - (float)Party.Swimmers.Water(me)) < .25f, name + ": not on their back on the water", $"{flat} {Drawn("j_kosi").Y - (float)Party.Swimmers.Water(me)}"); Check(Told("swim", d => d[0].GetInt32() == 2), name + ": told they float", Said());
            Party.Swimmers.Mine = Way("Edge"); Frames(60); var rim = InTub(item, "j_kosi"); Check(rim.Z > 1.24f && rim.Z < 1.24f + .3f * tall, name + ": not sat on its side", rim); Party.Swimmers.Mine = Way("Swim"); Frames(30); Party.Swimmers.Splash(); Frames(20); Check(Told("swim", d => d[2].GetInt32() == 3), name + ": told of a splash", Said());
            // gone with somebody in it
            Gone(item); Check(Till(4, () => Party.Swimmers.You == null), name + ": gone, and they still swim"); Frames(60); mySkeleton->Transform.Rotation = Quaternion.Identity; stands = Stood; Frames(5);
        }
        mySkeleton->Transform.Scale = Vector3.One; Frames(5);
        // a pair in it, what they say, and nonsense
        var pool = Up("rp_pool_round", There + new Vector3(0, 0, .3f)); Frames(10); Check((bool)Party.Swimmers.All.ContainsKey(pal), "a pair in it isn't"); var n = 0;
        foreach(var bad in new[] { "[]", "[1]", "[9,1,1]", "[1,-4,1]", "[1,5,77]", "{}", "7", "\"x\"", "[1e30,1e30,1e30]", "[null,null,null]" }) { Tells(",\"swim\":" + bad); Frames(6); Check(Finite(), "told " + bad); n++; } for(var way = 0; way < 4; way++) for(var i = 0; i < 30; i++) { Tells($",\"swim\":[{way},{way + 1},{way}]"); Frame(); }
        Quiet(); Gone(pool); Check(Till(3, () => !Swimming(pal)), "the pair still swims"); Check(Till(18, () => !(bool)Party.Swimmers.Any), "they never dry"); Frames(5);
    }

    /// <summary>What floats drifts in its pool, never through its side nor through another; whoever's on one lies on it, over the water, and goes with it.</summary>
    private static void Floaties() {
        _ = Party; stands = Stood; var pool = Up("rp_pool_rect", Stood + new Vector3(0, 0, 4)); Frames(5); Vector3 mid = pool.P.Grip.At; var shape = Party.Pools.Of((long)pool.P.Id).Shape; float water = Party.Pools.Of((long)pool.P.Id).Water;
        var types = new[] { "rp_ring", "rp_float_donut", "rp_float_duck", "rp_float_flamingo", "rp_float_mattress", "rp_float_lounger", "rp_float_island", "rp_float_tray" };
        foreach(var type in types) {
            stands = Stood; var item = Up(type, mid + new Vector3(.6f, 0, .1f)); Frames(20); var up = ((Vector3)item.P.Grip.At).Y - water; Check(MathF.Abs(up) < .08f, type + ": not on the water", up); if(type == "rp_float_tray") { Gone(item); Frames(5); continue; }
            Party.Seats.Click(item); Check(Till(14, () => ((string)Party.Seats.Mine).Length > 0), type + ": on it"); Party.Seats.Legs = true; Frames(90); var low = 9f; var apart = 0f; var jerk = 0f; var was = Drawn("j_kosi"); var went = Vector3.Zero;
            for(var i = 0; i < 150; i++) { if(i > 70) Party.Seats.Sitting[me].Emotes = true; Frame(); var hips = Drawn("j_kosi"); low = MathF.Min(low, Drawn("j_kao").Y - water); apart = MathF.Max(apart, Vector2.Distance(new(hips.X, hips.Z), new(((Vector3)item.P.Grip.At).X, ((Vector3)item.P.Grip.At).Z))); var moved = hips - was; if(i > 1) jerk = MathF.Max(jerk, (moved - went).Length()); (was, went) = (hips, moved); }
            if(looks) Console.WriteLine($"     {type}: head {low * 100:0} cm over the water, hips {apart * 100:0} cm from its middle, jerk {jerk * 1000:0.0} mm"); Check(low > 0, type + ": the head's under water", low); Check(apart < .75f, type + ": they aren't on it", apart); Check(jerk < .01f, type + ": they jerk", jerk); Check(Finite(), type + ": a body that's nowhere"); Check(FaceOff() < .003f, type + ": the face isn't on the head"); Check(Drawn("j_kao").Y - water < .95f, type + ": stood up on it for an emote", Drawn("j_kao").Y - water);
            Party.Seats.Legs = false; Party.Seats.GetUp(); Till(4, () => !(bool)Party.Seats.Any); Gone(item); Frames(5);
        }
        stands = Stood; var all = new List<dynamic>(); foreach(var (type, i) in types.Select((t, i) => (t, i))) all.Add(Up(type, mid + new Vector3((i % 4 - 1.5f) * .5f, 0, (i / 4 - .5f) * .5f))); var past = -9f; var hop = 0f; Frames(240);
        for(var i = 0; i < 240; i++) { var before = all.Select(o => (Vector3)o.P.Grip.At).ToArray(); Frame(); for(var k = 0; k < all.Count; k++) { var far = Vector3.Distance(before[k], (Vector3)all[k].P.Grip.At); if(looks && far > .012f) Console.WriteLine($"     {types[k]} {far * 1000:0} mm at frame {i}: {before[k] - mid:0.00} to {(Vector3)all[k].P.Grip.At - mid:0.00}"); hop = MathF.Max(hop, far); var own = InPool(pool, (Vector3)all[k].P.Grip.At); past = MathF.Max(past, (float)shape.Off(new Vector2(own.X, own.Y), 0f)); } }
        var near = 9f; for(var a = 0; a < all.Count; a++) for(var b = a + 1; b < all.Count; b++) near = MathF.Min(near, Vector3.Distance((Vector3)all[a].P.Grip.At, (Vector3)all[b].P.Grip.At)); if(looks) Console.WriteLine($"     eight of them: {near:0.00} m apart at least, {past:0.00} past the edge, {hop * 1000:0.0} mm a frame");
        Check(past < -.10f, "one floats through the side", past); Check(near > .30f, "they float through each other", near); Check(hop < .02f, "they hop about", hop); foreach(var one in all) Gone(one); Gone(pool); Frames(5);
        // on dry ground it lies where it was put
        var dry = Up("rp_ring", Stood + new Vector3(0, 0, 2)); Frames(20); Check(MathF.Abs(((Vector3)dry.P.Grip.At).Y + ((float)dry.P.Rig.Box[2] - ((Vector3)dry.P.Rig.Anchor).Z) * (float)dry.P.Size - Stood.Y) < .03f, "a ring floats on dry ground", dry.P.Grip.At); Gone(dry); Frames(5);
    }
    private static Vector3 InPool(dynamic pool, Vector3 at) => Vector3.Transform(at - (Vector3)pool.P.Grip.At, Quaternion.Inverse((Quaternion)pool.P.Grip.Turn)) / (float)pool.P.Size;

    /// <summary>In by its door, sat inside it, water on the stones, up for an emote under its roof.</summary>
    private static void Sauna() {
        _ = Party; stands = Stood; var item = Up("rp_sauna", Stood + new Vector3(0, 0, 3.2f)); scene.SetLit((long)me, item.P.Id, true); Frames(5); var wall = 0f; Party.Seats.Click(item);
        Check(Till(16, () => { var at = InPool(item, stands); if(MathF.Abs(at.Y) < 1.15f && MathF.Abs(at.X) is > 1.0f and < 1.25f) wall++; return ((string)Party.Seats.Mine).Length > 0; }), "over to it and in"); Check(wall < 1, "through its wall, not by its door", wall); Frames(90);
        var hips = InPool(item, Drawn("j_kosi")); var head = InPool(item, Drawn("j_kao")); if(looks) Console.WriteLine($"     sauna: hips {hips}, head {head}"); Check(MathF.Abs(hips.X) < 1 && MathF.Abs(hips.Y) < 1.19f && hips.Z is > .6f and < 1.0f, "not sat on its bench", hips); Check(new Vector2(head.X, head.Z - 1.17f).Length() < 1.1f, "the head's through its roof", head);
        var acts = Headless.Kind("GardenAct")!; Party.Acts.Do(item, Enum.Parse(acts, "Ladle")); Check(Till(6, () => ((ValueTuple<float, float>)Party.Saunas.How(item)).Item2 > .3f), "no steam off the stones"); Check(Told("gact", d => d[2].GetInt32() == 1), "told of the water", Said()); Frames(120); Check(Finite(), "a body that's nowhere");
        Party.Seats.Legs = true; for(var i = 0; i < 90; i++) { Party.Seats.Sitting[me].Emotes = true; Frame(); } head = InPool(item, Drawn("j_kao")); var foot = InPool(item, Drawn("j_asi_d_l")); if(looks) Console.WriteLine($"     up for an emote: head {head}, foot {foot}"); Check(new Vector2(head.X, head.Z - 1.17f).Length() < 1.05f, "up for an emote: through its roof", head); Check(foot.Z is > .2f and < .42f, "up for an emote: not on its floor", foot); Party.Seats.Legs = false; Frames(90);
        for(var i = 0; i < 6; i++) { Party.Seats.MoveOver(); Frames(40); Check(Finite(), "moved over: a body that's nowhere"); } foreach(var bad in new[] { "[]", "[1,2,3]", $"[\"{(string)item.Key}\",1,9]", $"[\"{(string)item.Key}\",0,0]", $"[\"{(string)item.Key}\",1e30,0]", "{}" }) { Tells(",\"gact\":" + bad); Frames(4); Check(Finite(), "told " + bad); } Quiet();
        Party.Seats.GetUp(); Till(5, () => !(bool)Party.Seats.Any); Gone(item); stands = Stood; Frames(130); Check(!(bool)Party.Saunas.Any, "the room's still kept");
    }

    /// <summary>A marshmallow over the fire and into the mouth, a log on it, pairs told of both.</summary>
    private static void Campfire() {
        _ = Party; stands = Stood; var fire = Up("rp_campfire", Stood + new Vector3(0, 0, 1.5f)); Frames(5); Party.Campfires.Roast(fire); Check(((string)Party.Campfires.Mine).Length == 0, "roasted over a cold one"); scene.SetLit((long)me, fire.P.Id, true); Frames(60); Party.Campfires.Roast(fire); Frames(120);
        Vector3 mid = fire.P.Grip.At; var tip = Tip(); if(looks) Console.WriteLine($"     its end {tip - mid}, the hand {Drawn("j_te_r") - mid}"); Check(new Vector2(tip.X - mid.X, tip.Z - mid.Z).Length() < .35f && tip.Y - mid.Y is > .25f and < .9f, "the marshmallow isn't over the fire", tip - mid); Check(Vector3.Distance(Drawn("j_te_r"), Hand()) < .16f, "the hand isn't on the stick", Vector3.Distance(Drawn("j_te_r"), Hand())); Check(Told("roast", d => d.GetArrayLength() == 3 && d[2].GetInt32() == 0), "told of it", Said());
        var jerk = 0f; var was = Drawn("j_te_r"); var went = Vector3.Zero; for(var i = 0; i < 120; i++) { Frame(); var at = Drawn("j_te_r"); var moved = at - was; if(i > 1) jerk = MathF.Max(jerk, (moved - went).Length()); (was, went) = (at, moved); } Check(jerk < .006f, "the hand jerks", jerk);
        Party.Campfires.Eat(); var near = 9f; for(var i = 0; i < 110; i++) { Frame(); near = MathF.Min(near, Vector3.Distance(Tip(), Drawn("j_kao"))); } if(looks) Console.WriteLine($"     eaten {near * 100:0} cm from the head's joint"); Check(near < .24f, "it's never at the mouth", near); Check(Till(4, () => ((string)Party.Campfires.Mine).Length == 0), "the stick stays out");
        Party.Acts.Do(fire, Enum.Parse(Headless.Kind("GardenAct")!, "Log")); Frames(90); Check(Told("gact", d => d[2].GetInt32() == 0), "told of the log", Said()); Check(Finite(), "a body that's nowhere");
        for(var i = 0; i < 60; i++) { Tells($",\"roast\":[\"{(string)fire.Key}\",{(int)(DateTime.UtcNow.TimeOfDay.TotalSeconds * 10) - 20 + 1},0]"); Frame(); } Check((bool)Party.Campfires.Any, "a pair's marshmallow"); foreach(var bad in new[] { "[]", "[1,2,3]", $"[\"{(string)fire.Key}\",-5,0]", $"[\"{(string)fire.Key}\",1e30,0]", "{}", "\"x\"" }) { Tells(",\"roast\":" + bad); Frames(4); Check(Finite(), "told " + bad); } Quiet();
        // logs and a chair to sit on round it, a blanket; a lounger
        foreach(var type in new[] { "rp_log_seat", "rp_camp_chair", "rp_sun_lounger" }) { stands = Stood; var seat = Up(type, Stood + new Vector3(0, 0, -1.6f)); Frames(3); Party.Seats.Click(seat); Check(Till(9, () => ((string)Party.Seats.Mine).Length > 0), type + ": sat on it"); Frames(90); var hips = InPool(seat, Drawn("j_kosi")); if(looks) Console.WriteLine($"     {type}: hips {hips}"); Check(hips.Z is > .40f and < .75f && MathF.Abs(hips.Y) < .5f, type + ": not on it", hips); Check(FaceOff() < .003f && Finite(), type + ": a face that's off"); Party.Seats.GetUp(); Till(4, () => !(bool)Party.Seats.Any); Gone(seat); Frames(5); }
        stands = Stood; var blanket = Up("rp_blanket_two", Stood); Frames(40); Check(Vector3.Distance((Vector3)blanket.P.Grip.At, Drawn("j_kubi")) < .2f, "the blanket isn't round the shoulders", (Vector3)blanket.P.Grip.At - Drawn("j_kubi")); Gone(blanket); Gone(fire); Frames(130); Check(!(bool)Party.Campfires.Any, "the fire's still kept");
        Vector3 Tip() => One("Tip"); Vector3 Hand() => One("Hand"); Vector3 One(string what) { foreach(System.Collections.DictionaryEntry r in (System.Collections.IDictionary)((Open)Party.Campfires.roasts).It!) if((nint)r.Key == me) return (Vector3)r.Value!.GetType().GetProperty(what, Headless.Any)!.GetValue(r.Value)!; return default; }
    }

    /// <summary>Two to eight at a table, each on a chair of their own, looking at it; nobody gets up through it for an emote.</summary>
    private static void Dinner() {
        _ = Party; var laid = Headless.Kind("DinnerLaid")!; foreach(var type in new[] { "rp_dining_table", "rp_dining_cloth" }) for(var size = 0; size < 4; size++) {
            stands = Stood; var item = Up(type, Stood + new Vector3(0, 0, 2.6f), pose: (int)laid.GetMethod("Pose", Headless.Any)!.Invoke(null, [size, true])!); Frames(5); var name = $"{type} for {(size + 1) * 2}"; Check((int)Party.Seats.Free(item) == (size + 1) * 2, name + ": as many places", (int)Party.Seats.Free(item)); Party.Seats.Click(item); Check(Till(12, () => ((string)Party.Seats.Mine).Length > 0), name + ": sat down"); Party.Seats.Legs = true; Frames(90);
            foreach(var bone in new[] { "j_kosi", "j_kao" }) { var at = InPool(item, Drawn(bone)); Check(MathF.Abs(at.Y) > .47f, name + $": {bone} over the table", at); if(looks && bone == "j_kosi") Console.WriteLine($"     {name}: hips {at}"); } var low = InPool(item, Drawn("j_asi_b_l")); Check(low.Z < .755f, name + ": the knees are through it", low);
            var hips = Drawn("j_kosi"); for(var i = 0; i < 60; i++) { Party.Seats.Sitting[me].Emotes = true; Frame(); } Check(Vector3.Distance(hips, Drawn("j_kosi")) < .03f, name + ": up through the table for an emote", Drawn("j_kosi") - hips); Party.Seats.Legs = false; Party.Seats.GetUp(); Till(4, () => !(bool)Party.Seats.Any); Gone(item); Frames(5);
        }
        stands = Stood;
        // the plunge barrel and the square one: in them, and up in them
        foreach(var type in new[] { "rp_plunge", "rp_jacuzzi" }) { var tub = Up(type, Stood + new Vector3(0, 0, 2.6f)); Frames(3); Party.Seats.Click(tub); Check(Till(9, () => ((string)Party.Seats.Mine).Length > 0), type + ": in it"); Party.Seats.Legs = true; Frames(90); Check(InTub(tub, "j_ude_a_l").Z > (type == "rp_plunge" ? .9f : .745f), type + ": the shoulders are under water", InTub(tub, "j_ude_a_l")); for(var i = 0; i < 90; i++) { Party.Seats.Sitting[me].Emotes = true; Frame(); } var foot = InTub(tub, "j_asi_d_l"); if(looks) Console.WriteLine($"     {type}: up in it, a foot at {foot}"); Check(new Vector2(foot.X, foot.Y).Length() < (type == "rp_plunge" ? .40f : .57f) && foot.Z < .35f, type + ": up through its side", foot); Party.Seats.Legs = false; Frames(60); Party.Seats.GetUp(); Till(4, () => !(bool)Party.Seats.Any); Gone(tub); stands = Stood; Frames(5); }
        foreach(var type in new[] { "rp_parasol", "rp_string_lights" }) { var one = Up(type, Stood + new Vector3(0, 0, 2)); Frames(20); Check((bool)one.P.Placed, type + " doesn't stand"); Gone(one); Frames(3); }
    }
}
