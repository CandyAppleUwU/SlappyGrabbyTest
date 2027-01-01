using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace GrabbySlappy.Tests;

// Pools and what floats in them, a sauna, a fire, a table to eat at.
internal static unsafe partial class Program {
    private static readonly string[] Pools_ = ["rp_pool_oval"];
    private static bool Swimming(nint who) { foreach(System.Collections.DictionaryEntry s in (System.Collections.IDictionary)((Open)Party.Swimmers.All).It!) if((nint)s.Key == who) return (bool)s.Value!.GetType().GetProperty("In", Headless.Any)!.GetValue(s.Value)!; return false; }
    private static bool Heads(object pool, out float over) { over = Drawn("j_kao").Y - (float)Party.Swimmers.Water(me); return over > 0; }

    /// <summary>The game's own steps going on under it: a knee that bends, and the bone under that, the foot, its toes.</summary>
    private static void Steps() {
        var t = (float)(Now % 1000) * 6; foreach(var (name, by) in new[] { ("j_asi_a_l", -.5f + .4f * MathF.Sin(t)), ("j_asi_b_l", .5f + .4f * MathF.Sin(t + 1)), ("j_asi_c_l", .45f + .35f * MathF.Sin(t + 2)), ("j_asi_d_l", .3f * MathF.Sin(t)), ("j_asi_a_r", -.5f - .4f * MathF.Sin(t)), ("j_asi_b_r", .5f - .4f * MathF.Sin(t + 1)), ("j_asi_c_r", .45f - .35f * MathF.Sin(t + 2)), ("j_asi_d_r", -.3f * MathF.Sin(t)) }) {
            var bone = Bone(name); var under = new bool[myPose->ModelPose.Length]; var at = myPose->ModelPose[bone].Translation; var pin = new Vector3(at.X, at.Y, at.Z); var q = Quaternion.CreateFromAxisAngle(Vector3.UnitX, by);
            for(var i = 0; i < under.Length; i++) { under[i] = i == bone || myPose->Skeleton->ParentIndices[i] >= 0 && under[myPose->Skeleton->ParentIndices[i]]; if(!under[i]) continue; var b = myPose->ModelPose.Data + i; var p = pin + Vector3.Transform(new Vector3(b->Translation.X, b->Translation.Y, b->Translation.Z) - pin, q); (b->Translation.X, b->Translation.Y, b->Translation.Z) = (p.X, p.Y, p.Z); var had = new Quaternion(b->Rotation.X, b->Rotation.Y, b->Rotation.Z, b->Rotation.W); var n = Quaternion.Normalize(q * had); (b->Rotation.X, b->Rotation.Y, b->Rotation.Z, b->Rotation.W) = (n.X, n.Y, n.Z, n.W); }
        }
    }
    private static readonly (string A, string B)[] Limbs = [("j_asi_a_l", "j_asi_b_l"), ("j_asi_b_l", "j_asi_c_l"), ("j_asi_c_l", "j_asi_d_l"), ("j_asi_a_r", "j_asi_b_r"), ("j_asi_b_r", "j_asi_c_r"), ("j_ude_a_l", "j_ude_b_l"), ("j_ude_b_l", "j_te_l"), ("j_asi_c_r", "j_asi_d_r"), ("j_asi_d_l", "j_asi_e_l"), ("j_asi_d_r", "j_asi_e_r"), ("j_kosi", "j_sebo_c")];
    private static float[]? made_;
    /// <summary>How much longer or shorter one of them is than it's made (metres, the world's).</summary>
    private static float Torn() {
        float As((string A, string B) l) => Vector3.Distance(Drawn(l.A), Drawn(l.B)); if(made_ == null) return 0; var tall = mySkeleton->Transform.Scale.Y; var worst = 0f; for(var i = 0; i < Limbs.Length; i++) { var off = MathF.Abs(As(Limbs[i]) - made_[i] * tall); if(looks && off > .006f) Console.WriteLine($"        {Limbs[i].A} to {Limbs[i].B} off by {off * 1000:0} mm"); worst = MathF.Max(worst, off); } return worst;
    }

    /// <summary>In by itself or by a jump, swimming, stood, on their back, on its side, out: told of, a head that stays over the water, nothing that jumps from one frame to the next.</summary>
    private static void Swims(float tall) {
        _ = Party; stands = Stood; Frames(3); made_ = Limbs.Select(l => Vector3.Distance(Drawn(l.A), Drawn(l.B)) / mySkeleton->Transform.Scale.Y).ToArray(); var ways = Headless.Kind("SwimWay")!; var does = Headless.Kind("SwimDoes")!; object Way(string n) => Enum.Parse(ways, n);
        foreach(var type in Pools_) {
            mySkeleton->Transform.Scale = new Vector3(tall); stands = Stood; var name = $"{type}, {tall:0.00} tall"; var item = Up(type, Stood + new Vector3(0, 0, 4.2f)); Frames(5); Check((bool)Party.Pools.Any, name + ": isn't there"); Check(Party.Swimmers.You == null, name + ": in it from outside");
            foreach(var how in new[] { "Climb", "Bomb", "Dive" }) {
                stands = Stood; Frames(20); sways = Steps; Party.Swimmers.GetIn(item, Enum.Parse(does, how), false); Check(Till(9, () => Party.Swimmers.You != null), $"{name}, {how}: over to it and in"); var jump = 0f; var had = Drawn("j_kosi"); var by = Vector3.Zero; var top = -9f; var still = 0; var torn = 0f;
                for(var i = 0; i < 100; i++) { Frame(); torn = MathF.Max(torn, Torn()); if((float)h.Get("lastDt")! > .03f) still = 0; var at = Drawn("j_kosi"); var moved = (at - had) / (60 * (float)h.Get("lastDt")!); if(i > 1 && still++ > 1) { if(looks && (moved - by).Length() > .05f) Console.WriteLine($"       {how} frame {i}: {(moved - by) * 1000:0} mm, dt {(float)h.Get("lastDt")! * 1000:0.0}, hop {(float)Party.Swimmers.You.Hops(Now):0.00}, W {(float)Party.Swimmers.You.W:0.00}, {Party.Swimmers.You.Shown}"); jump = MathF.Max(jump, (moved - by).Length()); } (had, by) = (at, moved); top = MathF.Max(top, MathF.Min(Drawn("j_asi_d_l").Y, Drawn("j_asi_d_r").Y) - Stood.Y); }
                if(looks) Console.WriteLine($"     {name}, {how}: a jerk of {jump * 1000:0} mm, the feet up to {top:0.00} m"); Check(jump < .10f, $"{name}, {how}: they jump about", jump); Check(torn < .012f * tall, $"{name}, {how}: a limb that grows or shrinks", torn); Check(Finite(), $"{name}, {how}: a body that's nowhere"); Check(Heads((object)item, out float over), $"{name}, {how}: the head's under water after", over);
                sways = null; if(looks) Console.WriteLine($"     {name}, {how}: a limb off by {torn * 1000:0} mm"); if(how != "Climb") Check(Told("swim", d => d[2].GetInt32() == (how == "Bomb" ? 1 : 2)), $"{name}, {how}: told of it", Said()); if(how == "Dive") break; Party.Swimmers.GetOut(); Check(Till(9, () => Party.Swimmers.You == null), $"{name}: out again"); Frames(70);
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
        var pool = Up("rp_pool_oval", There + new Vector3(0, 0, .3f)); Frames(10); Check((bool)Party.Swimmers.All.ContainsKey(pal), "a pair in it isn't"); var n = 0;
        foreach(var bad in new[] { "[]", "[1]", "[9,1,1]", "[1,-4,1]", "[1,5,77]", "{}", "7", "\"x\"", "[1e30,1e30,1e30]", "[null,null,null]" }) { Tells(",\"swim\":" + bad); Frames(6); Check(Finite(), "told " + bad); n++; } for(var way = 0; way < 4; way++) for(var i = 0; i < 30; i++) { Tells($",\"swim\":[{way},{way + 1},{way}]"); Frame(); }
        Quiet(); Gone(pool); Check(Till(3, () => !Swimming(pal)), "the pair still swims"); Check(Till(18, () => !(bool)Party.Swimmers.Any), "they never dry"); Frames(5);
    }

    /// <summary>With the game's own animations going: swimming, sat on its side, water thrown about, an emote there. Each is asked for, and let go of after.</summary>
    private static void SwimsAsTheGame() {
        var names = new Dictionary<uint, string> { [643] = "event_base/event_base_chair_sit", [4947] = "normal/swim_on_idle", [4950] = "normal/swim_on_walk", [4954] = "normal/swim_on_run", [4807] = "emote/swim_on_emot01_loop", [4962] = "normal/swim_on_into1", [6252] = "emote_sp/sp14", [6255] = "emote_sp/sp14_swo" };
        var led = h.Get("ledAnimation")!; Headless.Set(led, "timelineKeys", names); Slots(); _ = Party; Headless.Field(Party.Poses.It.GetType(), "chair").SetValue(Party.Poses.It, null); stands = Stood; var c = (FFXIVClientStructs.FFXIV.Client.Game.Character.Character*)me; ushort Base() => c->Timeline.BaseOverride; var ways = Headless.Kind("SwimWay")!; object Way(string n) => Enum.Parse(ways, n);
        var pool = Up("rp_pool_oval", Stood + new Vector3(0, 0, 4.2f)); Frames(5); Party.Swimmers.GetIn(pool, Enum.Parse(Headless.Kind("SwimDoes")!, "Climb"), false); Check(Till(9, () => Party.Swimmers.You != null), "in"); Frames(130); Check(Base() is 4947 or 0, "in the game's own treading", Base()); Vector3 mid = pool.P.Grip.At; var asked = new HashSet<ushort>(); float jerk = 0, low = 9, high = -9; Vector3 was = default, went = default;
        for(var i = 0; i < 300; i++) {
            var a = i / 300f * MathF.Tau; stands = mid + new Vector3(MathF.Sin(a) * 1.25f, 0, MathF.Cos(a) * 1.25f); mySkeleton->Transform.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, a + MathF.PI / 2); Frame(); if(i < 60) { was = Drawn("j_kosi") - stands; continue; } asked.Add(Base()); var at = Drawn("j_kosi") - stands; var moved = at - was; if(i > 62) jerk = MathF.Max(jerk, (moved - went).Length()); (was, went) = (at, moved);
            var head = Drawn("j_kao").Y - (float)Party.Swimmers.Water(me); (low, high) = (MathF.Min(low, head), MathF.Max(high, head));
        }
        if(looks) Console.WriteLine($"     asked for {string.Join(' ', asked)}; the head {low * 100:0} to {high * 100:0} cm over the water, a jerk of {jerk * 1000:0} mm"); Check(asked.Contains(4950) || asked.Contains(4954), "not the game's own strokes", string.Join(' ', asked)); Check(low > -.03f && high < .35f, "the head isn't at the water", (low, high)); Check(jerk < .03f, "they jerk", jerk);
        Frames(60); Party.Swimmers.Splash(); Frame(); Frame(); Check(threw.Contains(6255) || threw.Contains(6252), "not the game's own splash", string.Join(' ', threw)); Frames(70);
        // on its side
        Party.Swimmers.Mine = Way("Edge"); Frames(90); Check(Base() == 643, "not sat by the game's own", Base()); var hips = InTub(pool, "j_kosi"); if(looks) Console.WriteLine($"     sat at {hips}, feet {InTub(pool, "j_asi_d_l")}"); Check(hips.Z > 1.24f && hips.Z < 1.60f, "not up on its side", hips); Check(Told("sitp", _ => true) || (int)Open.Of(h.Settings).RpSitPose == 0, "how they sit", Said());
        Party.Swimmers.Side.Sit(true, true); Frames(60); Check(Told("swim", d => d.GetArrayLength() == 5 && d[3].GetInt32() == 1 && d[4].GetInt32() == 1), "told of their hands and legs", Said()); var hand = InTub(pool, "j_te_l"); Check(hand.Z > 1.2f && hand.Z < 1.4f, "their hand isn't on it", hand);
        // an emote there: over the way they sit, never up from it
        var held = Open.Of(Headless.Field(Party.Seats.Emotes.It.GetType(), "held").GetValue(Party.Seats.Emotes.It)); Check((int)held.Count == 1, "an emote wouldn't be let through"); var side = ((System.Collections.IDictionary)Headless.Field(Party.Swimmers.Side.It.GetType(), "on").GetValue(Party.Swimmers.Side.It)!)[me]!; hips = Drawn("j_kosi"); sways = Kicks; float off = 0, kicks = 0; var foot = Drawn("j_asi_d_l"); foreach(var free in new[] { false, true }) { Party.Swimmers.Side.Sit(true, free); for(var i = 0; i < 90; i++) { Headless.Set(side, "Emotes", true); Frame(); off = MathF.Max(off, Vector3.Distance(hips, Drawn("j_kosi"))); if(free) kicks = MathF.Max(kicks, Vector3.Distance(foot, Drawn("j_asi_d_l"))); } } sways = null;
        if(looks) Console.WriteLine($"     an emote there: hips {off * 100:0} cm off, the feet up to {kicks * 100:0} cm"); Check(off < .15f, "up from it for an emote", off); Check(kicks > .05f, "free legs that don't move", kicks); Check(Finite(), "a body that's nowhere");
        Party.Swimmers.Mine = Way("Swim"); Frames(90); Check(Base() != 643, "still sat", Base()); Gone(pool); Till(4, () => Party.Swimmers.You == null); Frames(60); Check(Base() == 0, "still held after", Base()); mySkeleton->Transform.Rotation = Quaternion.Identity; stands = Stood; Headless.Set(led, "timelineKeys", new Dictionary<uint, string>()); Headless.Field(Party.Poses.It.GetType(), "chair").SetValue(Party.Poses.It, null); Frames(3);
    }
    private static readonly List<int> threw = []; private static readonly Dictionary<ushort, int> partOf = [];   // (which part of them one's for: all of them, if it isn't said)
    [System.Runtime.InteropServices.UnmanagedCallersOnly] private static nint Plays_(nint of, nint one, nint c, nint d) { *(ushort*)(of + 0xE0 + 2 * partOf.GetValueOrDefault((ushort)one)) = (ushort)one; threw.Add((ushort)one); return 0; }
    [System.Runtime.InteropServices.UnmanagedCallersOnly] private static ushort Playing(nint of, uint slot) => *(ushort*)(of + 0xE0 + 2 * slot);
    /// <summary>What's played is kept, as the game does.</summary>
    private static void Slots() { var of = typeof(FFXIVClientStructs.FFXIV.Client.Game.Control.ActionTimelineSequencer); Headless.Asked(of, "PlayTimeline", (nint)(delegate* unmanaged<nint, nint, nint, nint, nint>)&Plays_); Headless.Asked(of, "GetSlotTimeline", (nint)(delegate* unmanaged<nint, uint, ushort>)&Playing); }

    /// <summary>What floats drifts in its pool, never through its side nor through another; whoever's on one lies on it, over the water, and goes with it.</summary>
    private static void Floaties() {
        _ = Party; stands = Stood; var pool = Up("rp_pool_oval", Stood + new Vector3(0, 0, 4)); Frames(5); Vector3 mid = pool.P.Grip.At; var shape = Party.Pools.Of((long)pool.P.Id).Shape; float water = Party.Pools.Of((long)pool.P.Id).Water;
        var types = new[] { "rp_ring", "rp_float_donut", "rp_float_duck", "rp_float_flamingo", "rp_float_mattress", "rp_float_lounger", "rp_float_island", "rp_float_tray" };
        foreach(var type in types) {
            stands = Stood; var item = Up(type, mid + new Vector3(.6f, 0, .1f)); Frames(20); var up = ((Vector3)item.P.Grip.At).Y - water; Check(MathF.Abs(up) < .08f, type + ": not on the water", up); Check(!(bool)props.Games.Of(pool).MineIs(pool), type + ": the pool can't be pointed at from outside"); if(type == "rp_float_tray") { Gone(item); Frames(5); continue; }
            Party.Seats.Click(item); Check(Till(14, () => ((string)Party.Seats.Mine).Length > 0), type + ": on it"); Check((bool)props.Games.Of(pool).MineIs(pool), type + ": the pool's under the mouse still"); Party.Seats.Legs = true; Frames(90); var low = 9f; var apart = 0f; var jerk = 0f; var was = Drawn("j_kosi"); var went = Vector3.Zero;
            for(var i = 0; i < 150; i++) { if(i > 70) Party.Seats.Sitting[me].Emotes = true; Frame(); var hips = Drawn("j_kosi"); low = MathF.Min(low, Drawn("j_kao").Y - water); apart = MathF.Max(apart, Vector2.Distance(new(hips.X, hips.Z), new(((Vector3)item.P.Grip.At).X, ((Vector3)item.P.Grip.At).Z))); var moved = hips - was; if(i > 1) jerk = MathF.Max(jerk, (moved - went).Length()); (was, went) = (hips, moved); }
            if(looks) Console.WriteLine($"     {type}: head {low * 100:0} cm over the water, hips {apart * 100:0} cm from its middle, jerk {jerk * 1000:0.0} mm"); Check(low > 0, type + ": the head's under water", low); Check(apart < .75f, type + ": they aren't on it", apart); Check(jerk < .01f, type + ": they jerk", jerk); Check(Finite(), type + ": a body that's nowhere"); Check(FaceOff() < .003f, type + ": the face isn't on the head"); Check(Drawn("j_kao").Y - water < .95f, type + ": stood up on it for an emote", Drawn("j_kao").Y - water);
            Party.Seats.Legs = false; Party.Seats.GetUp(); Till(4, () => !(bool)Party.Seats.Any); Gone(item); Frames(5);
        }
        // (all eight at once: in a bigger one, an oval has no corners for them)
        stands = Stood; pool.P.Size = 1.3f; scene.Put((long)pool.P.Id, (Vector3)pool.P.PutAt, (float)pool.P.PutYaw); Frames(5); var all = new List<dynamic>(); foreach(var (type, i) in types.Select((t, i) => (t, i))) all.Add(Up(type, mid + new Vector3((i % 4 - 1.5f) * .5f, 0, (i / 4 - .5f) * .5f))); var past = -9f; var hop = 0f; Frames(600);   // (put down on top of each other: apart first)
       
        for(var i = 0; i < 240; i++) { var before = all.Select(o => (Vector3)o.P.Grip.At).ToArray(); Frame(); for(var k = 0; k < all.Count; k++) { var far = Vector3.Distance(before[k], (Vector3)all[k].P.Grip.At); if(looks && far > .012f) Console.WriteLine($"     {types[k]} {far * 1000:0} mm at frame {i}: {before[k] - mid:0.00} to {(Vector3)all[k].P.Grip.At - mid:0.00}"); hop = MathF.Max(hop, far); var own = InPool(pool, (Vector3)all[k].P.Grip.At); past = MathF.Max(past, (float)shape.Off(new Vector2(own.X, own.Y), 0f)); } }
        var near = 9f; for(var a = 0; a < all.Count; a++) for(var b = a + 1; b < all.Count; b++) near = MathF.Min(near, Vector3.Distance((Vector3)all[a].P.Grip.At, (Vector3)all[b].P.Grip.At)); if(looks) Console.WriteLine($"     eight of them: {near:0.00} m apart at least, {past:0.00} past the edge, {hop * 1000:0.0} mm a frame");
        Check(past < -.10f, "one floats through the side", past); Check(near > .30f, "they float through each other", near); Check(hop < .02f, "they hop about", hop); foreach(var one in all) Gone(one); Gone(pool); Frames(5);
        // in a pool twice as big it can go right across from where you got on: you stay on it. Out of the water, that far off, you don't
        stands = Stood; pool = Up("rp_pool_oval", Stood + new Vector3(0, 0, 5)); pool.P.Size = 2f; scene.Put((long)pool.P.Id, (Vector3)pool.P.PutAt, (float)pool.P.PutYaw); Frames(5); mid = pool.P.Grip.At; var raft = Up("rp_float_donut", Stood + new Vector3(0, 0, 2.6f)); Frames(20);
        Party.Seats.Click(raft); Check(Till(14, () => ((string)Party.Seats.Mine).Length > 0), "in the big one: on it"); Frames(120); scene.Put((long)raft.P.Id, mid + new Vector3(0, 0, 2.2f), 0f); Frames(150);
        var gone = Vector3.Distance((Vector3)raft.P.Grip.At, stands); var lies = Drawn("j_kosi"); var on = Vector2.Distance(new(lies.X, lies.Z), new(((Vector3)raft.P.Grip.At).X, ((Vector3)raft.P.Grip.At).Z)); if(looks) Console.WriteLine($"     {gone:0.0} m from where you stand, your hips {on * 100:0} cm from its middle");
        Check(gone > 3.8f, "it isn't far enough off to tell", gone); Check(((string)Party.Seats.Mine).Length > 0 && on < .75f, "dropped off it as it's gone too far", on); Party.Seats.GetUp(); Till(4, () => !(bool)Party.Seats.Any); Gone(raft); Gone(pool); Frames(5);
        // on dry ground it lies where it was put
        var dry = Up("rp_ring", Stood + new Vector3(0, 0, 2)); Frames(20); Check(MathF.Abs(((Vector3)dry.P.Grip.At).Y + ((float)dry.P.Rig.Box[2] - ((Vector3)dry.P.Rig.Anchor).Z) * (float)dry.P.Size - Stood.Y) < .03f, "a ring floats on dry ground", dry.P.Grip.At); Gone(dry); Frames(5);
    }
    /// <summary>Down on a lounger, a mattress, a ring, and up again: round it to its side, sat on its edge, then back; every bone as long as it is, nobody through it, nothing that jumps. Then they lie there, and live.</summary>
    private static void LiesDown(string type) {
        _ = Party; var limbs = new[] { ("j_asi_a_l", "j_asi_b_l"), ("j_asi_b_l", "j_asi_d_l"), ("j_asi_a_r", "j_asi_b_r"), ("j_asi_b_r", "j_asi_d_r"), ("j_ude_a_l", "j_ude_b_l"), ("j_ude_b_l", "j_te_l"), ("j_kosi", "j_sebo_c") }; var made = limbs.Select(l => Vector3.Distance(Drawn(l.Item1), Drawn(l.Item2))).ToArray();
        foreach(var from in new[] { new Vector3(0, 0, -1.9f), new Vector3(1.6f, 0, .3f), new Vector3(.1f, 0, 1.9f) }) {
            stands = Stood; var item = Up(type, Stood - from); Frames(5); var name = $"{type} from {from.X:0.0} {from.Z:0.0}"; float[] box = item.P.Rig.Box; var over = 0; Party.Seats.Click(item); float worst = 0, jump = 0, low = 9; Vector3 had = Drawn("j_kosi"), by = default; var frames = 0; var still = 0; var sat = false;
            void Look_(bool down) {
                for(var i = 0; i < 60 * 9; i++) {
                    Frame(); if((float)h.Get("lastDt")! > .03f) still = 0; var own = InPool(item, stands); var on = ((string)Party.Seats.Mine).Length > 0; if(!on && down && own.X > box[0] + .05f && own.X < box[3] - .05f && own.Y > box[1] + .05f && own.Y < box[4] - .05f) over++; var w = Party.Seats.Sitting.ContainsKey(me) ? (float)Party.Seats.Sitting[me].W : 0; if(down && !on) { had = Drawn("j_kosi"); by = default; still = 0; continue; }
                    for(var l = 0; l < limbs.Length; l++) { var off = MathF.Abs(Vector3.Distance(Drawn(limbs[l].Item1), Drawn(limbs[l].Item2)) - made[l]); if(looks && off > .03f && i % 6 == 0) Console.WriteLine($"       {limbs[l].Item1}-{limbs[l].Item2} off by {off * 1000:0} of {made[l] * 1000:0}, W {w:0.00}"); worst = MathF.Max(worst, off); } var at = Drawn("j_kosi"); var moved = (at - had) / (60 * (float)h.Get("lastDt")!); if(still++ > 2) jump = MathF.Max(jump, (moved - by).Length()); (had, by) = (at, moved); frames++;
                    low = MathF.Min(low, MathF.Min(InPool(item, Drawn("j_kosi")).Z - box[2], InPool(item, Drawn("j_kao")).Z - box[2])); if(w > .45f && w < .60f && down) sat |= MathF.Abs(Drawn("j_kao").Y - Drawn("j_kosi").Y) > .35f; if(down ? w >= 1 : w <= 0) return;
                }
                Check(false, name + (down ? ": never down" : ": never up"), Party.rpSaid);
            }
            Look_(true); Check(over == 0, name + ": they walk over it", over); Check(sat, name + ": not sat down first"); Frames(40);
            // there: breathing, looking about, a leg that shifts. Never by a jerk
            Vector3[] lo = Enumerable.Repeat(new Vector3(9e3f), 4).ToArray(), hi = Enumerable.Repeat(new Vector3(-9e3f), 4).ToArray(); var bones = new[] { "j_ude_a_l", "j_asi_b_l", "j_asi_b_r", "j_te_l" }; var turn = Ahead("j_kao"); var looks_ = 0f; var jerk = 0f; Vector3 h1 = Drawn("j_te_l"), h2 = default; still = 0; var way = 0;
            for(way = 0; way < (from.X > 1 ? 4 : 1); way++) { h.Setting("RpSitPose", way); Frames(40); (h1, h2, still) = (Drawn("j_te_l"), default, 0); for(var i = 0; i < 60 * 9; i++) { Frame(); if((float)h.Get("lastDt")! > .03f) still = 0; var p = (Vector3)item.P.Grip.At; for(var k = 0; k < 4; k++) { var at = Drawn(bones[k]) - p; lo[k] = Vector3.Min(lo[k], at); hi[k] = Vector3.Max(hi[k], at); } looks_ = MathF.Max(looks_, MathF.Acos(Math.Clamp(Vector3.Dot(turn, Ahead("j_kao")), -1, 1))); var hand = Drawn("j_te_l"); if(still++ > 2) jerk = MathF.Max(jerk, (hand - h1 - h2).Length()); (h2, h1) = (hand - h1, hand); } if(way == 0) { Check((hi[0] - lo[0]).Length() > .006f, name + ": they don't breathe", (hi[0] - lo[0]).Length()); Check(MathF.Max((hi[1] - lo[1]).Length(), (hi[2] - lo[2]).Length()) > .015f, name + ": their legs lie still"); Check(looks_ > .03f, name + ": they never look about", looks_ * 57.3f); if(looks) Console.WriteLine($"     {name}: chest {(hi[0] - lo[0]).Length() * 1000:0} mm, knees {(hi[1] - lo[1]).Length() * 1000:0} and {(hi[2] - lo[2]).Length() * 1000:0} mm, head {looks_ * 57.3f:0} deg, a jerk of {jerk * 1000:0.0} mm"); } Check(Finite() && FaceOff() < .003f, $"{name}, way {way}: a face that's off"); }
            h.Setting("RpSitPose", 0); Frames(50); Check(jerk < .006f, name + ": they jerk as they lie", jerk); (had, by, still) = (Drawn("j_kosi"), default, 0); Party.Seats.GetUp(); Look_(false);
            if(looks) Console.WriteLine($"     {name}: limbs off by {worst * 1000:0.0} mm, a jerk of {jump * 1000:0} mm, lowest {low * 100:0} cm over its foot"); Check(worst < .012f, name + ": a limb that grows or shrinks", worst); Check(jump < .030f, name + ": they jump", jump); Check(low > .05f, name + ": through it", low); Gone(item); Frames(5);
        }
        stands = Stood; Frames(3);
    }
    /// <summary>Every way there is to lie on something, looked at for a while: the hands.</summary>
    private static void HandsLaid() {
        _ = Party; var ball = Open.Of(h.Get("ballGame")!); stands = Stood; foreach(var type in new[] { "rp_float_mattress", "rp_sun_lounger", "rp_ring" }) {
            ball.RpSetUp(type); Frames(5); dynamic? item = null; foreach(var one in ((System.Collections.IDictionary)h.Get("props.items")!).Values) if((string)Open.Of(one!).P.Type == type) item = Open.Of(one!); if(item == null) { Check(false, type + ": not put up"); continue; }
            Party.Seats.Click(item); Check(Till(14, () => ((string)Party.Seats.Mine).Length > 0), type + ": never on it"); Frames(150); for(var way = 0; way < 4; way++) { h.Setting("RpSitPose", way); Frames(45); for(var i = 0; i < 3; i++) { Hands($"{type}, way {way}", i == 0); Frames(70); } }
            h.Setting("RpSitPose", 0); Party.Seats.GetUp(); Till(5, () => !(bool)Party.Seats.Any); Gone(item); stands = Stood; Frames(3);
        }
    }
    /// <summary>Their hands as they are now: not through each other, not in the face, the fingers bent a little.</summary>
    private static void Hands(string name, bool tells) {
        var k = mySkeleton->Transform.Scale.Y; (Vector3 A, Vector3 B)[] Of(string e) { var all = new List<(Vector3, Vector3)>(); foreach(var one in new[] { "hito", "naka", "kusu", "ko" }) { Vector3 w = Drawn("j_te" + e), a = Drawn($"j_{one}_a{e}"), b = Drawn($"j_{one}_b{e}"); all.Add((w, a)); all.Add((a, b)); all.Add((b, b + (b - a) * 1.0f)); } Vector3 r = Drawn("j_oya_a" + e), t = Drawn("j_oya_b" + e); all.Add((r, t)); all.Add((t, t + (t - r) * .7f)); return [.. all]; }
        var left = Of("_l"); var right = Of("_r"); var near = 9f; foreach(var (a, b) in left) foreach(var (c, d) in right) for(var i = 0; i <= 8; i++) for(var j = 0; j <= 8; j++) near = MathF.Min(near, Vector3.Distance(Vector3.Lerp(a, b, i / 8f), Vector3.Lerp(c, d, j / 8f)));
        var ahead = Ahead("j_kao"); var up = Drawn("j_kao") - Drawn("j_kubi"); up = Vector3.Normalize(up - ahead * Vector3.Dot(up, ahead)); var face = Drawn("j_kao") + (up * .075f + ahead * .045f) * k; var off = 9f; foreach(var (a, b) in left.Concat(right)) for(var i = 0; i <= 8; i++) off = MathF.Min(off, Vector3.Distance(Vector3.Lerp(a, b, i / 8f), face));
        if(looks && tells) { Console.WriteLine($"     hands {name}: {near / k * 1000:0} mm apart, {off / k * 1000:0} mm from the middle of the face"); Console.WriteLine("       bones " + string.Join(" ", new[] { "j_kosi", "j_sebo_c", "j_kubi", "j_kao" }.Concat(new[] { "_l", "_r" }.SelectMany(e => new[] { "j_ude_a", "j_ude_b", "j_te", "j_hito_a", "j_hito_b", "j_naka_a", "j_naka_b", "j_kusu_a", "j_kusu_b", "j_ko_a", "j_ko_b", "j_oya_a", "j_oya_b" }.Select(n => n + e))).Select(n => { var q = (Drawn(n) - Drawn("j_kosi")) / k; return FormattableString.Invariant($"{n}={q.X:0.0000},{q.Y:0.0000},{q.Z:0.0000}"); })) + FormattableString.Invariant($" up={up.X:0.000},{up.Y:0.000},{up.Z:0.000} ahead={ahead.X:0.000},{ahead.Y:0.000},{ahead.Z:0.000}")); }
        Check(near > .017f * k, name + ": the hands go through each other", $"{near / k * 1000:0} mm"); Check(off > .088f * k, name + ": a hand in the face", $"{off / k * 1000:0} mm");
        foreach(var e in new[] { "_l", "_r" }) { var bent = MathF.Acos(Math.Clamp(Vector3.Dot(Vector3.Normalize(Drawn("j_kusu_a" + e) - Drawn("j_te" + e)), Vector3.Normalize(Drawn("j_kusu_b" + e) - Drawn("j_kusu_a" + e))), -1, 1)) * 57.3f; Check(bent > 5, name + ": fingers like sticks", bent); }
    }
    private static Vector3 InPool(dynamic pool, Vector3 at) => Vector3.Transform(at - (Vector3)pool.P.Grip.At, Quaternion.Inverse((Quaternion)pool.P.Grip.Turn)) / (float)pool.P.Size;

    /// <summary>Put up twice as big as it's made: it is, pairs are told, and whoever sits or lies on it still does. Off it again they look the way they did.</summary>
    private static void Sized() {
        _ = Party; var ball = Open.Of(h.Get("ballGame")!); var kept = new Dictionary<string, float>(); h.Setting("RpSizes", kept); made_ = Limbs.Select(l => Vector3.Distance(Drawn(l.A), Drawn(l.B)) / mySkeleton->Transform.Scale.Y).ToArray();
        foreach(var type in new[] { "rp_ring", "rp_float_flamingo", "rp_float_mattress", "rp_float_lounger", "rp_float_island", "rp_float_tray", "rp_sun_lounger", "rp_log_seat", "rp_camp_chair", "rp_dining_table", "rp_campfire", "rp_parasol", "rp_string_lights", "rp_greenscreen" }) {
            kept[type] = 2; stands = Stood; Frames(2); ball.RpSetUp(type); Frames(5); dynamic? item = null; foreach(var one in ((System.Collections.IDictionary)h.Get("props.items")!).Values) if((string)Open.Of(one!).P.Type == type) item = Open.Of(one!); Check(item != null, type + ": not put up"); if(item == null) continue;
            Check(MathF.Abs((float)item.P.Size - 2) < .01f, type + ": not twice as big", item.P.Size); Check((bool)item.SizeSaid(), type + ": its size isn't told");
            if(((float[][])item.P.Rig.Sits).Length > 0 || type == "rp_dining_table") {
                Party.Seats.Click(item); Check(Till(14, () => ((string)Party.Seats.Mine).Length > 0), type + ": never on it", h.Get("propDoings.rpSaid")!); Frames(150); Check(Finite(), type + ": a body that's nowhere"); Check(Torn() < .02f, type + ": a limb that grows or shrinks", Torn()); var hips = InPool(item, Drawn("j_kosi")); var box = (float[])item.P.Rig.Box;
                if(looks) Console.WriteLine($"     {type} at 200 %: size now {(float)item.P.Size:0.00}, hips {hips}, feet {InPool(item, Drawn("j_asi_d_l"))}, hand {InPool(item, Drawn("j_te_l"))}"); Check(hips.X > box[0] - .1f && hips.X < box[3] + .1f && hips.Y > box[1] - .3f && hips.Y < box[4] + .3f && hips.Z > box[2] - .1f, type + ": not on it", hips);
                Party.Seats.GetUp(); Till(5, () => !(bool)Party.Seats.Any); Frames(3); Check(Finite(), type + ": up from it, a body that's nowhere");
            }
            Gone(item); Frames(3);
        }
        h.Setting("RpSizes", null); stands = Stood; Frames(3);
    }
    /// <summary>An emote that swings its hips, sat in a tub: with free legs they swing there too, off the seat and to a side, never down through it; else they stay. The table's there if it's asked for, foam never is.</summary>
    private static void HipsAndTable() {
        _ = Party; foreach(var type in new[] { "rp_hottub", "rp_jacuzzi" }) {
            stands = Stood; var tub = Up(type, Stood + new Vector3(0, 0, 2.6f)); Frames(5); bool There(int part) { var parts = (System.Collections.IList)props.Games.Of(tub).Parts(tub).It!; return ((Vector3)Headless.Field(parts[part]!.GetType(), "Scale")!.GetValue(parts[part])!).X > .01f; }
            var table = type == "rp_hottub" ? 10 : 14; int[] foam = [.. (int[])tub.P.Rig.Garden.Foam]; foreach(var pose in new[] { 0, 1, 4, 5 }) { scene.SetPose((long)me, tub.P.Id, pose); Frames(2); Check(There(table) == ((pose & 1) != 0), $"{type}, set {pose}: the table", There(table)); Check(!foam.Any(There), $"{type}, set {pose}: foam on it"); }
            scene.SetPose((long)me, tub.P.Id, 0); Party.Seats.Click(tub); Check(Till(9, () => ((string)Party.Seats.Mine).Length > 0), type + ": in it"); Frames(90); var seat = Drawn("j_kosi");
            (float Side, float Up, float Low, float Jump) Swung(bool free) {
                Party.Seats.Legs = free; Frames(40); sways = Swings; float side = 0, up = 0, low = 0, jump = 0; Vector3 was = Drawn("j_kosi"), went = default; for(var i = 0; i < 180; i++) { Party.Seats.Sitting[me].Emotes = true; Frame(); var by = Drawn("j_kosi") - seat; side = MathF.Max(side, MathF.Abs(by.X)); up = MathF.Max(up, by.Y); low = MathF.Min(low, by.Y); var moved = Drawn("j_kosi") - was; if(i > 30) jump = MathF.Max(jump, (moved - went).Length()); (was, went) = (Drawn("j_kosi"), moved); }
                sways = null; Frames(60); return (side, up, low, jump);
            }
            var locked = Swung(false); var loose = Swung(true); if(looks) Console.WriteLine($"     {type}: hips {locked.Side * 100:0} cm to a side locked, {loose.Side * 100:0} free, up {loose.Up * 100:0}, down {-loose.Low * 100:0}, a jerk of {loose.Jump * 1000:0} mm"); Check(locked.Side < .03f && locked.Up < .03f, type + ": locked hips move", locked); Check(loose.Side > .10f && loose.Up > .06f, type + ": free hips stay glued to it", loose); Check(loose.Low > -.06f, type + ": down through the seat", loose.Low); Check(loose.Jump < .03f, type + ": they jerk", loose.Jump);
            Party.Seats.Legs = false; Party.Seats.GetUp(); Till(5, () => !(bool)Party.Seats.Any); Gone(tub); Frames(3);
        }
    }
    private static void Swings() {
        var t = (float)(Now % 1000) * 5; var by = new Vector3(.18f * MathF.Sin(t), .06f + .06f * MathF.Sin(2 * t), .05f * MathF.Cos(t)); var q = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .35f * MathF.Sin(t)); var bone = Bone("j_kosi"); var under = new bool[myPose->ModelPose.Length]; var at = myPose->ModelPose[bone].Translation; var pin = new Vector3(at.X, at.Y, at.Z);
        for(var i = 0; i < under.Length; i++) { under[i] = i == bone || myPose->Skeleton->ParentIndices[i] >= 0 && under[myPose->Skeleton->ParentIndices[i]]; if(!under[i]) continue; var b = myPose->ModelPose.Data + i; var p = pin + by + Vector3.Transform(new Vector3(b->Translation.X, b->Translation.Y, b->Translation.Z) - pin, q); var r = Quaternion.Normalize(q * new Quaternion(b->Rotation.X, b->Rotation.Y, b->Rotation.Z, b->Rotation.W)); (b->Translation.X, b->Translation.Y, b->Translation.Z) = (p.X, p.Y, p.Z); (b->Rotation.X, b->Rotation.Y, b->Rotation.Z, b->Rotation.W) = (r.X, r.Y, r.Z, r.W); }
    }
    /// <summary>A way of sitting that moves its hips, its legs, its arms by itself (somebody's own animation): with nothing held it's all there, as it's played; held, the hips and feet stay. On a chair, in a tub, on a pool's side.</summary>
    private static void FreeSeat() {
        _ = Party; foreach(var type in new[] { "rp_hottub", "rp_jacuzzi", "rp_camp_chair", "rp_sauna" }) {
            stands = Stood; var item = Up(type, Stood + new Vector3(0, 0, type == "rp_sauna" ? 3.2f : 2.6f)); Frames(5); sways = Lounging; Party.Seats.Click(item); Check(Till(16, () => ((string)Party.Seats.Mine).Length > 0), type + ": on it"); Frames(120); var seat = (Vector3)Headless.Kind("Seats")!.GetMethod("SpotOf", Headless.Any)!.Invoke(null, [((Open)item.P).It, (int)Party.Seats.Sitting[me].Seat])!;
            (float Hips, float Foot, float Hand, float Off, float Jump, float Far) Moved(bool free) {
                Party.Seats.Legs = free; Frames(150); Vector3[] lo = [new(9e3f), new(9e3f), new(9e3f)], hi = [new(-9e3f), new(-9e3f), new(-9e3f)]; float off = 0, jump = 0, far = 0; Vector3 was = Drawn("j_kosi"), went = default; var names = new[] { "j_kosi", "j_asi_d_l", "j_te_r" };
                for(var i = 0; i < 260; i++) {
                    Frame(); for(var k = 0; k < 3; k++) { var p = Drawn(names[k]); (lo[k], hi[k]) = (Vector3.Min(lo[k], p), Vector3.Max(hi[k], p)); } var moved = Drawn("j_kosi") - was; if(i > 1) jump = MathF.Max(jump, (moved - went).Length()); (was, went) = (Drawn("j_kosi"), moved); far = MathF.Max(far, Vector3.Distance(Drawn("j_kosi"), seat));
                    // (each part of them as far from the hips as it's played)
                    foreach(var n in names) off = MathF.Max(off, MathF.Abs(Vector3.Distance(Drawn(n), Drawn("j_kubi")) - Vector3.Distance(played[n], played["j_kubi"])));
                }
                return ((hi[0] - lo[0]).Length(), (hi[1] - lo[1]).Length(), (hi[2] - lo[2]).Length(), off, jump, far);
            }
            var held = Moved(false); var free = Moved(true); if(looks) Console.WriteLine($"     {type}: held, hips move {held.Hips * 100:0} cm and a foot {held.Foot * 100:0}; free, {free.Hips * 100:0}, {free.Foot * 100:0}, a hand {free.Hand * 100:0}; off what's played by {free.Off * 1000:0} mm, a jerk of {free.Jump * 1000:0} mm, {free.Far * 100:0} cm from the seat"); Check(held.Hips < .06f, type + ": held hips move", held.Hips); Check(free.Hips > .20f && free.Foot > .20f && free.Hand > .10f, type + ": something's held", free); Check(free.Off < .004f, type + ": not as it's played", free.Off); Check(free.Jump < .02f, type + ": they jerk", free.Jump); Check(free.Far < .45f, type + ": not on the seat", free.Far);
            Check((bool)Party.SitsOtherwise(), type + ": /slappy cpose does nothing");
            sways = null; Party.Seats.Legs = false; Party.Seats.GetUp(); Till(5, () => !(bool)Party.Seats.Any); Gone(item); Frames(3); Check(!(bool)Party.SitsOtherwise(), "/slappy cpose on nothing");
        }
    }
    /// <summary>A dance on their feet, knees bent, that bounces and swings the hips: with nothing held the hips do all of that on the seat, up and down as well.</summary>
    private static void FreeDance() {
        _ = Party; foreach(var type in new[] { "rp_hottub", "rp_sauna" }) foreach(var bent in new[] { 0f, .20f }) {
            stands = Stood; var item = Up(type, Stood + new Vector3(0, 0, type == "rp_sauna" ? 3.2f : 2.6f)); Frames(5); Party.Seats.Click(item); Check(Till(16, () => ((string)Party.Seats.Mine).Length > 0), type + ": on it"); Party.Seats.Legs = true; Frames(90); var seat = Drawn("j_kosi"); void Dance() { var t = (float)(Now % 1000) * 5; Shifted(new(.10f * MathF.Sin(t), -bent - .09f + .09f * MathF.Cos(2 * t), .06f * MathF.Cos(t))); }
            sways = Dance; Vector3 lo = new(9e3f), hi = new(-9e3f), was = default, went = default; float jump = 0, low = 0; for(var i = 0; i < 700; i++) { Party.Seats.Sitting[me].Emotes = true; Frame(); if(i < 560) continue; var p = Drawn("j_kosi"); (lo, hi) = (Vector3.Min(lo, p), Vector3.Max(hi, p)); low = MathF.Min(low, p.Y - seat.Y); if(i > 562) jump = MathF.Max(jump, (p - was - went).Length()); (went, was) = (p - was, p); }
            var by = hi - lo; if(by.X < by.Z) by = new(by.Z, by.Y, by.X);   // (a bench along a side: across is the other way there)
            if(looks) Console.WriteLine($"     {type}, bent {bent * 100:0} cm: {by.X * 100:0} cm across, {by.Y * 100:0} up and down, {by.Z * 100:0} ahead (played: 20, 18, 12); {-low * 100:0} cm under the seat at most, a jerk of {jump * 1000:0} mm"); Check(MathF.Abs(by.X - .20f) < .03f && MathF.Abs(by.Y - .18f) < .03f && MathF.Abs(by.Z - .12f) < .03f, $"{type}, bent {bent}: the hips don't do what's played", by); Check(low > -.06f, $"{type}, bent {bent}: through the seat", low); Check(jump < .02f, $"{type}, bent {bent}: they jerk", jump);
            sways = null; Party.Seats.Legs = false; Party.Seats.GetUp(); Till(5, () => !(bool)Party.Seats.Any); Gone(item); Frames(3);
        }
    }
    /// <summary>A real emote on whatever they're on, nobody asked to be let go of: all of it as it's played, their feet on the thing, floating along with it; back down when it's over.</summary>
    private static byte Asks_(FFXIVClientStructs.FFXIV.Client.Game.Control.EmoteManager* of, ushort emote, void* how) { var c = (FFXIVClientStructs.FFXIV.Client.Game.Character.Character*)me; if(c->Timeline.BaseOverride != 0) return 0; c->Mode = FFXIVClientStructs.FFXIV.Client.Game.Character.CharacterModes.EmoteLoop; c->ModeParam = 4; return 1; }
    private static void DanceOn(params string[] all) {
        // (the way the game begins one: only the state they're in changes, nobody's told)
        _ = Party; Slots(); var one = Headless.New("EmoteLoop", [("Plays", (ushort)706), ("GoesOn", true)])!; var known = (System.Collections.IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(byte), one.GetType()))!; known[(byte)4] = one; Headless.Set(Party.Seats.Emotes.It, "going", known); var by = (System.Collections.IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(uint), one.GetType()))!; by[(uint)104] = one; Headless.Set(Party.Seats.Emotes.It, "whole", by);
        // (the game, as it is: it begins none for somebody who's held)
        var asks = Headless.Field(Party.Seats.Emotes.It.GetType(), "asks").GetValue(Party.Seats.Emotes.It)!; var original = Headless.Field(asks.GetType(), "original").GetValue(asks)!; original.GetType().GetMethod("Set", Headless.Any)!.Invoke(original, new object[] { Delegate.CreateDelegate(asks.GetType().GetGenericArguments()[0], typeof(Program).GetMethod(nameof(Asks_), Headless.Any)!) }); var asked = ((object)Party.Seats.Emotes.It).GetType().GetMethod("Asked", Headless.Any)!; var c_ = (FFXIVClientStructs.FFXIV.Client.Game.Character.Character*)me; ushort Base() => c_->Timeline.BaseOverride;
        void Begin() { if((ushort)Party.Seats.Sitting[me].Anim == 0) { Party.Seats.Sitting[me].Anim = (ushort)643; c_->Timeline.BaseOverride = 643; Party.Seats.Emotes.Holds((nint)me, (ushort)643, (ushort)643, Party.Seats.Sitting[me].On); } Check((byte)asked.Invoke((object)Party.Seats.Emotes.It, new object?[] { null, (ushort)104, null })! == 1, "the game won't have it, sat"); Check(Base() == 706, "not held in the dance at once", Base()); }
        foreach(var type in all) {
            stands = Stood; var floats = type is "rp_float_mattress" or "rp_ring"; dynamic? pool = floats ? Up("rp_pool_oval", Stood + new Vector3(0, 0, 4)) : null; if(pool != null) Frames(5); var item = Up(type, pool != null ? (Vector3)pool.P.Grip.At : Stood + new Vector3(0, 0, type == "rp_sauna" ? 3.2f : 2.6f)); Frames(20); Vector3 ankle = Drawn("j_asi_d_l"), root = stands; var foot = ankle.Y - root.Y; var tall = Drawn("j_kao").Y - root.Y;
            Party.Seats.Click(item); Check(Till(16, () => ((string)Party.Seats.Mine).Length > 0), type + ": on it"); Frames(140); var sat = Drawn("j_kao").Y - ((Vector3)item.P.Grip.At).Y; void Sways() { var t = (float)(Now % 1000) * 5; Shifted(new(.05f * MathF.Sin(t), 0, 0)); }
            sways = Sways; Begin(); Frames(80); Check(Base() == 706 && Party.Seats.Sitting[me].Run != null, type + ": a dance isn't taken up", Base()); Frames(240); var on = 0f; var g = item.P.Rig.Garden; float size = item.P.Size; if(type is "rp_hottub" or "rp_sauna") on = (float)item.P.Rig.Deep; else if(g != null && ((float[])g.On).Length > 2) on = ((float[])g.On)[2]; else on = ((float[][])item.P.Rig.Sits)[0][2];
            float worst = 0, hop = 0, side = 0, lift = 0, floated = 0; Vector3 was = default, went = default, first = item.P.Grip.At; for(var i = 0; i < 120; i++) { Frame(); Vector3 at = item.P.Grip.At; var p = Drawn("j_kosi"); worst = MathF.Max(worst, MathF.Abs(Drawn("j_asi_d_l").Y - at.Y - on * size - foot)); if(i > 2) hop = MathF.Max(hop, (p - was - went).Length()); (went, was) = (p - was, p); side = MathF.Max(side, MathF.Abs(p.X - at.X)); lift = MathF.Max(lift, MathF.Abs(Drawn("j_kao").Y - at.Y - on * size - tall)); floated = MathF.Max(floated, Vector3.Distance(at, first)); }
            if(looks) Console.WriteLine($"     {type}: sat with the head {sat * 100:0} cm up; dancing the feet {worst * 100:0.0} cm off what they stand on, the head {lift * 100:0.0} off how tall they are, it floated {floated * 100:0.0} cm, a jerk of {hop * 1000:0.0} mm");
            Check(worst < .06f, type + ": their feet aren't on it", worst); Check(lift < .06f, type + ": not stood up for it", lift); Check(hop < .03f, type + ": they jerk", hop); Check(Finite(), type + ": a body that's nowhere"); Check(Torn() < .02f, type + ": a limb that grows or shrinks", Torn());
            // (redrawn meanwhile: no body for a moment, their animations begun anew; once with the game having let go of what they're held in as well)
            foreach(var lets in new[] { false, true }) {
                var body = c_->GameObject.DrawObject; c_->GameObject.DrawObject = null; if(lets) c_->Timeline.BaseOverride = 0; var w = 1f; for(var i = 0; i < 40; i++) { Frame(); w = MathF.Min(w, (float)Party.Seats.Sitting[me].W); } c_->GameObject.DrawObject = body; c_->Timeline.TimelineSequencer.PlayTimeline(3); Frames(150);
                Check(w >= 1, type + ": got up while they're redrawn", w); Check(Base() == 706 && Party.Seats.Sitting[me].Run != null, $"{type}: redrawn, and the dance is gone (let go of: {lets})", Base()); Check((ushort)c_->Timeline.TimelineSequencer.GetSlotTimeline(0) == 706, type + ": redrawn, and it isn't played", c_->Timeline.TimelineSequencer.GetSlotTimeline(0)); Check(MathF.Abs(Drawn("j_asi_d_l").Y - ((Vector3)item.P.Grip.At).Y - on * size - foot) < .06f, type + ": redrawn, and back in the pose", Drawn("j_asi_d_l").Y);
            }
            c_->Mode = FFXIVClientStructs.FFXIV.Client.Game.Character.CharacterModes.Normal; c_->ModeParam = 0; sways = null; Frames(90); Check(Party.Seats.Sitting[me].Run == null, type + ": the dance never ends"); var after = Drawn("j_kao").Y - ((Vector3)item.P.Grip.At).Y; Check(MathF.Abs(after - sat) < .06f, type + ": not back down after it", (after, sat));
            Party.Seats.GetUp(); Till(5, () => !(bool)Party.Seats.Any); c_->Timeline.BaseOverride = 0; Gone(item); if(pool != null) Gone(pool); stands = Stood; Frames(5);
        }
    }
    /// <summary>Whoever they've picked is looked at as anybody stood would: face on, all round, up and down, the head never on the shoulder. Held in place, free, lying.</summary>
    private static void HeadTurns(params string[] all) {
        _ = Party; Vector3 to = default;
        foreach(var type in all) foreach(var free in new[] { false, true }) {
            if(free && type is "rp_float_mattress" or "rp_ring" or "rp_sun_lounger" && free) continue; stands = Stood; var item = Up(type, Stood + new Vector3(0, 0, 2.6f)); Frames(10); Party.Seats.Click(item); Check(Till(14, () => ((string)Party.Seats.Mine).Length > 0), type + ": on it"); Party.Seats.Legs = free; Frames(150);
            eased = default; var lying = type is "rp_float_mattress" or "rp_ring" or "rp_sun_lounger"; var name = type + (free ? ", free" : lying ? ", lying" : ", held"); Vector3 f0 = Ahead("j_kao"), u0 = Over("j_kao"); float worst = 0, tilt = 0, hop = 0; var where = "";
            foreach(var (round_, high) in new[] { (0f, 0f), (.6f, 0f), (1.1f, .3f), (1.1f, -.4f), (-.6f, .5f), (-1.1f, 0f) }) {
                var round = round_ * (lying ? .75f : 1);   // (lying their head has gone over to a side by itself, and the game goes no further round than it does)
                var way = Vector3.Normalize(Vector3.Transform(f0, Quaternion.CreateFromAxisAngle(u0, round)) * MathF.Cos(high) + u0 * MathF.Sin(high)); to = Drawn("j_kao") + way * 2.5f; Vector3 was = Ahead("j_kao"); sways = () => Vanilla(to); var got = 9f;
                for(var i = 0; i < 75; i++) { Party.Seats.Sitting[me].Looks = to; Frame(); var face = Ahead("j_kao"); if(i > 40) got = MathF.Min(got, MathF.Acos(Math.Clamp(Vector3.Dot(Vector3.Normalize(to - Drawn("j_kao")), face), -1, 1))); hop = MathF.Max(hop, MathF.Acos(Math.Clamp(Vector3.Dot(face, was), -1, 1))); was = face; }
                var off = lying ? got : MathF.Acos(Math.Clamp(Vector3.Dot(Vector3.Normalize(to - Drawn("j_kao")), Ahead("j_kao")), -1, 1)); if(off > worst) (worst, where) = (off, $"{round * 57.3f:0} round, {high * 57.3f:0} up"); tilt = MathF.Max(tilt, MathF.Abs(Vector3.Dot(Left("j_kao"), u0)));
            }
            if(looks) Console.WriteLine($"     {name}: off by {worst * 57.3f:0.0} deg at most ({where}), tilted {MathF.Asin(MathF.Min(tilt, 1)) * 57.3f:0.0}, {hop * 57.3f:0.0} deg a frame"); Check(worst < (lying ? .12f : .07f), name + ": they look past whom they've picked", $"{worst * 57.3f:0.0} deg, {where}"); Check(tilt < (type is "rp_camp_chair" or "rp_hottub" ? .08f : .20f), name + ": the head lies on the shoulder", MathF.Asin(MathF.Min(tilt, 1)) * 57.3f); Check(hop < .16f, name + ": the head jerks round", hop * 57.3f); Check(FaceOff() < .003f, name + ": the face isn't on the head");
            sways = null; Party.Seats.Legs = false; Party.Seats.GetUp(); Till(5, () => !(bool)Party.Seats.Any); Gone(item); stands = Stood; Frames(3);
        }
    }
    private static Vector4 roundAt; private static bool roundOurs;
    [System.Runtime.InteropServices.UnmanagedCallersOnly] private static nint Reaches_(nint model, nint into) { *(Vector4*)into = *(Vector4*)(model + 0x1E0); return into; }
    [System.Runtime.InteropServices.UnmanagedCallersOnly] private static void Looked_(nint model) { var now = *(Vector4*)(model + 0x1E0); if(now != roundGames) (roundAt, roundOurs) = (now, true); }
    private static Vector4 roundGames;
    /// <summary>The game draws somebody if a round where they stand is in the picture: on something, in somebody's arms, that round's where they're drawn, all of them in it; and the game's own again before it looks at them itself.</summary>
    private static void InSight() {
        _ = Party; var its = (FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)me; var model = (nint)its->DrawObject; var had = (*(nint*)model, *(nint*)(model + 0x80)); var table = (nint*)System.Runtime.InteropServices.NativeMemory.AllocZeroed(0x400); if(had.Item1 != 0) for(var i = 0; i < 64; i++) table[i] = ((nint*)had.Item1)[i];
        table[0x60 / 8] = (nint)(delegate* unmanaged<nint, nint, nint>)&Reaches_; table[0x30 / 8] = (nint)(delegate* unmanaged<nint, void>)&Looked_; *(nint*)model = (nint)table; *(nint*)(model + 0x80) = 1;
        void Games() { roundGames = new(stands + Vector3.UnitY * .85f, 1.05f); *(Vector4*)(model + 0x1E0) = roundGames; roundOurs = false; } sways = Games; Frames(3); Check(!roundOurs, "somebody who only stands is looked for elsewhere", roundAt);
        foreach(var type in new[] { "rp_float_mattress", "rp_hottub", "rp_camp_chair", "rp_ring", "rp_bike" }) {
            stands = Stood; var item = Up(type, Stood + new Vector3(0, 0, type == "rp_bike" ? 1 : 2.6f)); Frames(5); if(type == "rp_bike") { Party.Rides.Click(item); Till(6, () => (bool)Party.Rides.Rides_(me)); } else { Party.Seats.Click(item); Check(Till(14, () => ((string)Party.Seats.Mine).Length > 0), type + ": on it"); } Frames(150); var never = 0; var out_ = -9f; for(var i = 0; i < 60; i++) { Frame(); if(!roundOurs) never++; InIt(); }
            if(looks) Console.WriteLine($"     {type}: looked for {Vector3.Distance(new(roundAt.X, roundAt.Y, roundAt.Z), new(roundGames.X, roundGames.Y, roundGames.Z)):0.00} m from where they stand, {roundAt.W:0.00} m round, {-out_ * 100:0} cm to spare"); Check(never == 0, type + ": looked for where they stand", never); Check(out_ < -.05f, type + ": a part of them's out of what's looked for", out_); Check(*(Vector4*)(model + 0x1E0) == roundGames, type + ": not the game's own again after", *(Vector4*)(model + 0x1E0));
            if(type == "rp_bike") { Party.Rides.GetOff(); Till(4, () => !(bool)Party.Rides.Any); } else { Party.Seats.GetUp(); Till(5, () => !(bool)Party.Seats.Any); } Gone(item); stands = Stood; Frames(20); Check(!roundOurs, type + ": off it, and still looked for there", roundAt);
            void InIt() { foreach(var bone in new[] { "j_kao", "j_te_l", "j_te_r", "j_asi_d_l", "j_asi_d_r", "j_kosi" }) out_ = MathF.Max(out_, Vector3.Distance(Drawn(bone), new(roundAt.X, roundAt.Y, roundAt.Z)) - roundAt.W); }
        }
        // (in somebody's arms: over there, up)
        sways = () => { Games(); Shifted(new(1.6f, .5f, 0)); h.Call("scene.MarkCarried", (nint)me); }; Frames(3); var all = true; foreach(var bone in new[] { "j_kao", "j_te_l", "j_asi_d_r", "j_kosi" }) all &= Vector3.Distance(Drawn(bone), new(roundAt.X, roundAt.Y, roundAt.Z)) < roundAt.W - .05f; Check(roundOurs && all, "carried: a part of them's out of what's looked for", roundAt); sways = null; ((System.Collections.Generic.HashSet<nint>)h.Get("scene.carryPosed")!).Clear(); (*(nint*)model, *(nint*)(model + 0x80)) = had; Frames(3);
    }
    /// <summary>Two of them on a mattress, a chair: beside each other; the one who was there first stays where they are.</summary>
    private static void SharedPlace() {
        _ = Party; foreach(var type in new[] { "rp_float_mattress", "rp_sun_lounger", "rp_camp_chair", "rp_ring" }) {
            stands = Stood; var item = Up(type, There + new Vector3(0, 0, 1.0f)); Frames(5); string key = item.Key; void Theirs(int n) { for(var i = 0; i < n; i++) { Tells($",\"seat\":[\"{key}\",0,0]"); Frame(); } } Theirs(120); Check((bool)Party.Seats.Sitting.ContainsKey(pal), type + ": the pair isn't on it"); var places = ((float[][])item.P.Rig.Sits).Length; float size = item.P.Size;
            if(places == 1) { Party.Seats.Click(item); for(var i = 0; i < 60 * 12 && ((string)Party.Seats.Mine).Length == 0; i++) Theirs(1); Check(((string)Party.Seats.Mine).Length > 0, type + ": no room beside them"); Theirs(200); Check((bool)Party.Seats.Sitting.ContainsKey(pal) && (bool)Party.Seats.Sitting.ContainsKey(me), type + ": not both on it"); Check(MathF.Abs((float)Party.Seats.Sitting[me].By.Left) > .2f, type + ": into each other", Party.Seats.Sitting[me].By.Left); Check(Told("seat", d => d.GetArrayLength() > 4 && Math.Abs(d[4].GetInt32()) > 20), type + ": told of where", Said()); Check(Finite(), type + ": a body that's nowhere"); Check(MathF.Abs((float)item.P.Size - size) < .02f, type + ": it grows and shrinks between them", (float)item.P.Size); }
            Quiet(); Party.Seats.GetUp(); Till(5, () => !(bool)Party.Seats.Any); Gone(item); stands = Stood; Frames(5);
        }
    }
    private static void Shifted(Vector3 by) { var bone = Bone("n_hara"); var under = new bool[myPose->ModelPose.Length]; for(var i = 0; i < under.Length; i++) { under[i] = i == bone || myPose->Skeleton->ParentIndices[i] >= 0 && under[myPose->Skeleton->ParentIndices[i]]; if(!under[i]) continue; var b = myPose->ModelPose.Data + i; (b->Translation.X, b->Translation.Y, b->Translation.Z) = (b->Translation.X + by.X, b->Translation.Y + by.Y, b->Translation.Z + by.Z); } }
    /// <summary>In a sauna, a pair on the bench and you on their lap: over them, looking the way they do, inside it; up from it, on a place of your own.</summary>
    private static void SaunaLap() {
        _ = Party; stands = Stood; var item = Up("rp_sauna", There + new Vector3(0, 0, 1.2f)); Frames(5); string key = item.Key; Party.Seats.Click(item); Check(Till(16, () => ((string)Party.Seats.Mine).Length > 0), "in it"); Frames(60); Check(!(bool)Party.Seats.Laps.Any, "a lap with nobody there"); var host = ((int)Party.Seats.Sitting[me].Seat + 1) % 6;
        for(var i = 0; i < 90; i++) { Tells($",\"seat\":[\"{key}\",{host},0]"); Frame(); }
        Check((bool)Party.Seats.Laps.Any, "no lap to sit on"); Party.Seats.Laps.Next(); for(var i = 0; i < 90; i++) { Tells($",\"seat\":[\"{key}\",{host},0]"); Frame(); }
        Check(Party.Seats.Sitting[me].Way.ToString() == "Lap" && (int)Party.Seats.Sitting[me].Seat == host, "not on their lap", Said()); Vector3 mine = Party.Seats.Sitting[me].Place.Spot, theirs = Party.Seats.Sitting[pal].Place.Spot; if(looks) Console.WriteLine($"     you at {mine}, they at {theirs}"); Check(mine.Z > theirs.Z + .06f && Vector2.Distance(new(mine.X, mine.Y), new(theirs.X, theirs.Y)) is > .05f and < .35f, "not over them", (mine, theirs)); Check(Told("seat", d => d[3].GetInt32() == 2), "told of the lap", Said()); Check(Finite(), "a body that's nowhere");
        Party.Seats.MoveOver(); for(var i = 0; i < 40; i++) { Tells($",\"seat\":[\"{key}\",{host},0]"); Frame(); } Check(Party.Seats.Sitting[me].Way.ToString() == "In" && (int)Party.Seats.Sitting[me].Seat != host, "not off it again", Said()); Quiet(); Party.Seats.GetUp(); Till(5, () => !(bool)Party.Seats.Any); Gone(item); stands = Stood; Frames(5);
    }
    /// <summary>Arms along a tub's rim while the chest breathes: each hand goes along as softly as that does, never a hop.</summary>
    private static void RimArms() {
        _ = Party; foreach(var type in new[] { "rp_hottub", "rp_jacuzzi" }) {
            stands = Stood; var tub = Up(type, Stood + new Vector3(0, 0, 2.6f)); Frames(3); sways = () => Bent(.05f * MathF.Sin((float)(Now % 1000) * 1.1f)); Party.Seats.Click(tub); Check(Till(9, () => ((string)Party.Seats.Mine).Length > 0), type + ": in it"); Party.Seats.Arms = true; Frames(180); float hop = 0, goes = 0; var names = new[] { "j_te_l", "j_te_r" }; Vector3[] was = [.. names.Select(Drawn)], went = new Vector3[2], first = [.. was];
            for(var i = 0; i < 420; i++) { Frame(); for(var k = 0; k < 2; k++) { var p = Drawn(names[k]); var by = p - was[k]; if(i > 1) hop = MathF.Max(hop, (by - went[k]).Length()); goes = MathF.Max(goes, Vector3.Distance(p, first[k])); (was[k], went[k]) = (p, by); } }
            if(looks) Console.WriteLine($"     {type}: the hands go {goes * 1000:0} mm with a breath, {hop * 1000:0.00} mm of a hop at most"); Check(goes > .004f, type + ": they don't go along at all", goes); Check(hop < .0015f, type + ": a hand hops", hop); sways = null; Party.Seats.GetUp(); Till(5, () => !(bool)Party.Seats.Any); Gone(tub); Frames(3);
        }
    }
    private static readonly Dictionary<string, Vector3> played = [];
    private static void Lounging() {
        var t = (float)(Now % 1000) * 3; void Turned(string name, Quaternion q, Vector3 by) { var bone = Bone(name); var under = new bool[myPose->ModelPose.Length]; var at = myPose->ModelPose[bone].Translation; var pin = new Vector3(at.X, at.Y, at.Z); for(var i = 0; i < under.Length; i++) { under[i] = i == bone || myPose->Skeleton->ParentIndices[i] >= 0 && under[myPose->Skeleton->ParentIndices[i]]; if(!under[i]) continue; var b = myPose->ModelPose.Data + i; var p = pin + by + Vector3.Transform(new Vector3(b->Translation.X, b->Translation.Y, b->Translation.Z) - pin, q); var r = Quaternion.Normalize(q * new Quaternion(b->Rotation.X, b->Rotation.Y, b->Rotation.Z, b->Rotation.W)); (b->Translation.X, b->Translation.Y, b->Translation.Z) = (p.X, p.Y, p.Z); (b->Rotation.X, b->Rotation.Y, b->Rotation.Z, b->Rotation.W) = (r.X, r.Y, r.Z, r.W); } }
        Turned("n_hara", Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .25f * MathF.Sin(t)), new(.14f * MathF.Sin(t), -.46f + .05f * MathF.Cos(2 * t), .10f * MathF.Cos(t))); foreach(var (s, o) in new[] { ("l", 0f), ("r", 1.5f) }) { Turned("j_asi_a_" + s, Quaternion.CreateFromAxisAngle(Vector3.UnitX, -1.45f + .25f * MathF.Sin(t + o)), default); Turned("j_asi_b_" + s, Quaternion.CreateFromAxisAngle(Vector3.UnitX, 1.35f + .35f * MathF.Cos(t + o)), default); Turned("j_ude_a_" + s, Quaternion.CreateFromAxisAngle(Vector3.UnitX, -.6f + .3f * MathF.Sin(t + o)), default); }
        foreach(var n in new[] { "j_kosi", "j_asi_d_l", "j_te_r", "j_kubi" }) { var p = myPose->ModelPose[Bone(n)].Translation; played[n] = new(p.X, p.Y, p.Z); }
    }
    /// <summary>In every ring, as big as it comes and twice that, each way there is: on it, not in it. (Its tube is round: how far a leg, an arm, the back is from the middle of that)</summary>
    private static void Rings(params string[] rings) {
        _ = Party; var ball = Open.Of(h.Get("ballGame")!); var kept = new Dictionary<string, float>(); h.Setting("RpSizes", kept); (string A, string B, float R)[] parts = [("j_asi_a_l", "j_asi_b_l", .070f), ("j_asi_a_r", "j_asi_b_r", .070f), ("j_asi_c_l", "j_asi_d_l", .045f), ("j_asi_c_r", "j_asi_d_r", .045f), ("j_ude_a_l", "j_ude_b_l", .038f), ("j_ude_a_r", "j_ude_b_r", .038f), ("j_ude_b_l", "j_te_l", .030f), ("j_ude_b_r", "j_te_r", .030f), ("j_kosi", "j_sebo_b", .085f), ("j_sebo_b", "j_kubi", .080f)];
        foreach(var type in rings) foreach(var big in new[] { 1f, 1.25f, 2f }) {
            kept[type] = big; stands = Stood; Frames(2); ball.RpSetUp(type); Frames(5); dynamic? item = null; foreach(var one in ((System.Collections.IDictionary)h.Get("props.items")!).Values) if((string)Open.Of(one!).P.Type == type) item = Open.Of(one!); if(item == null) { Check(false, type + ": not put up"); continue; }
            Party.Seats.Click(item); Check(Till(14, () => ((string)Party.Seats.Mine).Length > 0), type + ": never in it"); var on = (float[])item.P.Rig.Garden.On; float round = (on[3] + on[4]) / 2, tube = (on[4] - on[3]) / 2, high = on[2] - tube;
            for(var way = 0; way < 3; way++) {
                h.Setting("RpSitPose", way); Frames(way == 0 ? 160 : 60); var worst = 0f; var what = ""; for(var f = 0; f < 90; f++) { Frame(); if(f % 15 != 0) continue; float size = item.P.Size;
                    foreach(var (a, b, r) in parts) for(var i = 0; i <= 8; i++) { var at = InPool(item, Vector3.Lerp(Drawn(a), Drawn(b), i / 8f)); var flat = new Vector2(at.X - on[0], at.Y - on[1]).Length() - round; var into = (tube - MathF.Sqrt(flat * flat + (at.Z - high) * (at.Z - high))) * size + r; if(into > worst) (worst, what) = (into, $"{a} {i}/8"); } }
                if(looks) { Console.WriteLine($"     {type} {big * 100:0} %, way {way}: {worst * 100:0.0} cm in at most ({what})"); if(way < 2) Console.WriteLine("       side " + string.Join(" ", new[] { "j_kao", "j_sebo_c", "j_kosi", "j_asi_b_l", "j_asi_d_l", "j_ude_a_l", "j_ude_b_l", "j_te_l" }.Select(n => { var q = InPool(item, Drawn(n)); return FormattableString.Invariant($"{n}={-q.Y:0.000},{q.Z:0.000},{q.X:0.000}"); })) + FormattableString.Invariant($" tube={round:0.000},{high:0.000},{tube:0.000}")); }
                float Up_(string n) => InPool(item, Drawn(n)).Z; if(way == 0) Check(Up_("j_ude_b_l") < Up_("j_ude_a_l") - .01f && Up_("j_ude_b_r") < Up_("j_ude_a_r") - .01f, $"{type} {big * 100:0} %: the elbows stick up", $"{Up_("j_ude_b_l"):0.000} {Up_("j_ude_a_l"):0.000} {Up_("j_te_l"):0.000}");
                Check(worst < .045f, $"{type} {big * 100:0} %, way {way}: through it", $"{worst} {what}"); Check(Torn() < .02f, $"{type}, way {way}: a limb that grows or shrinks", Torn());
            }
            h.Setting("RpSitPose", 0); Party.Seats.GetUp(); Till(5, () => !(bool)Party.Seats.Any); Gone(item); Frames(3);
        }
        h.Setting("RpSizes", null); stands = Stood; Frames(3);
    }
    /// <summary>A sauna's walls: there for whoever only stands in it, out of the way once they sit; always, or never, if that's what they've picked.</summary>
    private static void SaunaWalls() {
        _ = Party; stands = Stood; var item = Up("rp_sauna", Stood + new Vector3(0, 0, 3.2f)); Frames(20); int Open_() { var parts = (System.Collections.IList)Party.Saunas.Parts(item).It!; var n = 0; for(var i = 2; i < 8; i++) if(((Vector3)Headless.Field(parts[i]!.GetType(), "Scale")!.GetValue(parts[i])!).X < .01f) n++; return n; }
        Check(Open_() == 0, "open with nobody near", Open_()); stands = (Vector3)item.P.Grip.At; Frames(40); Check(Open_() == 0, "open for whoever only stands in it", Open_()); h.Setting("RpSaunaWalls", 1); Frames(40); Check(Open_() > 0, "always, and it's shut"); h.Setting("RpSaunaWalls", 0);
        stands = Stood; Frames(40); Party.Seats.Click(item); Check(Till(16, () => ((string)Party.Seats.Mine).Length > 0), "sat in it"); Frames(90); Check(Open_() > 0, "sat in it, and its walls are in the way"); h.Setting("RpSaunaWalls", 2); Frames(40); Check(Open_() == 0, "never, and it's open", Open_()); h.Setting("RpSaunaWalls", 0);
        Party.Seats.GetUp(); Till(5, () => !(bool)Party.Seats.Any); Gone(item); stands = Stood; Frames(5);
    }

    /// <summary>Off a ride they look the way it went, whichever way the game had them turned, and it stands that way itself.</summary>
    private static void FacesAfter() {
        _ = Party; foreach(var type in new[] { "rp_skateboard", "rp_bike", "rp_scooter" }) {
            stands = Stood; var item = Up(type, Stood + new Vector3(0, 0, 1)); Frames(3); Party.Rides.Click(item); Till(6, () => (bool)Party.Rides.Rides_(me)); Frames(40); mySkeleton->Transform.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, 1.19f); for(var i = 0; i < 90; i++) { stands += new Vector3(.05f, 0, .02f); Frame(); } Frames(20); Vector3 Front() => Vector3.Transform(Vector3.UnitX, (Quaternion)item.P.Grip.Turn); var went = Front();
            float heading = Party.Rides.Riders[me].Motion.Heading; var it = (FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)me; it->Rotation = heading + 1.4f; Party.Rides.GetOff(); var off = MathF.Abs(MathF.IEEERemainder(it->Rotation - heading, MathF.Tau)); if(looks) Console.WriteLine($"     {type}: heading {heading:0.00}, off by {off:0.000}"); Check(MathF.Abs(MathF.IEEERemainder(heading - 1.19f, MathF.Tau)) < .5f, type + ": where did it go", heading); Check(off < .01f, type + ": not the way it went", off);
            var turned = 0f; for(var i = 0; i < 90; i++) { Frame(); turned = MathF.Max(turned, Vector3.Distance(Front(), went)); } if(looks) Console.WriteLine($"     its front moves by {turned:0.00} till it stands"); Check(turned < .12f, type + ": it doesn't stand the way it went", turned); Check(!(bool)Party.Rides.Any, type + ": still on it");
            it->Rotation = 0; mySkeleton->Transform.Rotation = Quaternion.Identity; Gone(item); Frames(5);
        }
        stands = Stood; Frames(3);
    }
    /// <summary>Walked into: stood on its floor, up on its bench and down again, never in one jump, and what the game has of them left as it was.</summary>
    private static void OnFloors() {
        _ = Party; var body = (FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)me;
        foreach(var (type, floor, bench, out_) in new[] { ("rp_sauna", .235f, .68f, .66f), ("rp_hottub", .105f, .40f, .66f), ("rp_jacuzzi", .105f, .40f, .72f) }) foreach(var size in new[] { 1f, 2f }) {
            stands = Stood; var item = Up(type, Stood + new Vector3(0, 0, 4)); item.P.Size = size; if(type != "rp_sauna") Headless.Set(((Open)item.P).It!, "Pose", 0); Frames(5); var ground = Foot(); var step = 0f; var was = ground; var name = $"{type} {size * 100:0} %";
            void Goes(Vector3 own) { var to = (Vector3)item.P.Grip.At + Vector3.Transform(own * size, (Quaternion)item.P.Grip.Turn); for(var i = 0; i < 105; i++) { var way = (to - stands) with { Y = 0 }; stands += way.Length() < .04f ? way : Vector3.Normalize(way) * .04f; Frame(); var now = Foot(); step = MathF.Max(step, MathF.Abs(now - was)); was = now; } }
            Goes(default); var up = Foot() - ground; Check(MathF.Abs(up - floor * size) < .01f * size, name + ": not on its floor", up); Check(MathF.Abs((float)Party.Floors.LiftOf(me) - up) < .004f, name + ": the camera isn't taken up with them", Party.Floors.LiftOf(me)); Check(MathF.Abs(stands.Y - Stood.Y) < 1e-4f && MathF.Abs(body->Position.Y - Stood.Y) < 1e-4f, name + ": the game's own place for them moved");
            Goes(new(out_, 0, 0)); up = Foot() - ground; Check(MathF.Abs(up - bench * size) < .01f * size, name + ": not up on its bench", up); Goes(default); up = Foot() - ground; Check(MathF.Abs(up - floor * size) < .01f * size, name + ": not down from it again", up);
            games.Tick(); Check(MathF.Abs(mySkeleton->Transform.Position.Y - Stood.Y) < 1e-4f && MathF.Abs(body->DrawObject->Object.Position.Y - Stood.Y) < 1e-4f, name + ": not put back before the game goes on", mySkeleton->Transform.Position.Y - Stood.Y); games.Raise();
            // (somebody who looks at them: up there, not at where the game has them. And they look down at somebody who isn't up)
            if(size == 1) {
                FFXIVClientStructs.FFXIV.Client.Game.Character.Character* mine = (FFXIVClientStructs.FFXIV.Client.Game.Character.Character*)me, other = (FFXIVClientStructs.FFXIV.Client.Game.Character.Character*)pal; var had = (mine->EntityId, other->EntityId); (mine->EntityId, other->EntityId) = (0x10ABCDE1, 0x10ABCDE2); Frames(3);
                float Looks(FFXIVClientStructs.FFXIV.Client.Game.Character.Character* who, uint on) { var all = (nint)(&who->LookAt.Controller); var part = all + 0x20 + 0x1E0; *(nint*)(all + 0x10) = (nint)who; *(nint*)(part + 0x190) = all; *(uint*)(part + 0x18) = 1; *(uint*)(part + 0x20) = on; *(Vector3*)(part + 0x180) = new(0, 0, 2); ((object)Party.Seats.Gaze.It).GetType().GetMethod("Turned", Headless.Any)!.Invoke((object)Party.Seats.Gaze.It, new object[] { part }); return (*(Vector3*)(part + 0x180)).Y; }
                var (to, from, past) = (Looks(other, mine->EntityId), Looks(mine, other->EntityId), Looks(other, 0x10ABCDE9)); Check(MathF.Abs(to - up) < .004f, name + ": looked at where the game has them", to); Check(MathF.Abs(from + up) < .004f, name + ": they look as if they weren't up there", from); Check(past == 0, name + ": a look at somebody else is moved as well", past); (mine->EntityId, other->EntityId) = had; Frames(3);
            }
            // (sat on the ground by the game: up there as well. In a chair of its own: where that is)
            if(size == 1) { var c = (FFXIVClientStructs.FFXIV.Client.Game.Character.Character*)me; var had = (c->Mode, c->ModeParam); c->Mode = FFXIVClientStructs.FFXIV.Client.Game.Character.CharacterModes.InPositionLoop; c->ModeParam = 1; Frames(30); up = Foot() - ground; Check(MathF.Abs(up - floor * size) < .01f * size, name + ": sat down, and not on its floor any more", up);
                c->ModeParam = 2; Frames(60); up = Foot() - ground; Check(MathF.Abs(up) < .01f, name + ": in a chair, and put up as well", up); (c->Mode, c->ModeParam) = had; Frames(45); was = Foot(); }
            // (on the table in a tub's middle, if that's out)
            if(type != "rp_sauna") {
                var had = (int)item.P.Pose; foreach(var pose in new[] { had ^ 1, had }) { Headless.Set(((Open)item.P).It!, "Pose", pose); Goes(default); var high = (pose & 1) != 0 ? .856f : floor; up = Foot() - ground; Check(MathF.Abs(up - high * size) < .012f * size, $"{name}: pose {pose}, not as high as what's in its middle", up); }
            }
            // (and up on a tub's rim)
            if(type != "rp_sauna") { Goes(new(type == "rp_hottub" ? 1.0f : 1.1f, 0, 0)); up = Foot() - ground; Check(MathF.Abs(up - .865f * size) < .01f * size, name + ": not up on its rim", up); }
            Goes(new(0, -4 / size, 0)); up = Foot() - ground; Check(MathF.Abs(up) < .01f, name + ": still up outside of it", up); Check((float)Party.Floors.LiftOf(me) < .01f, name + ": the camera's still up outside of it", Party.Floors.LiftOf(me)); Check(step < .09f * size, name + ": up in one jump", step); if(looks) Console.WriteLine($"     {name}: {step * 100:0.0} cm in a frame at most");
            Gone(item); Frames(5); Check(!(bool)Party.Floors.Any, name + ": somebody's still kept");
        }
        // over a sun lounger: on its pad, up its back, down off it; sat on it nobody's put up any more
        {
            stands = Stood; var item = Up("rp_sun_lounger", Stood + new Vector3(0, 0, 3)); Frames(5); var ground = Foot(); var was = ground; var step = 0f;
            void To(float x, float y) { var to = (Vector3)item.P.Grip.At + Vector3.Transform(new Vector3(x, y, 0), (Quaternion)item.P.Grip.Turn); for(var i = 0; i < 110; i++) { var way = (to - stands) with { Y = 0 }; stands += way.Length() < .04f ? way : Vector3.Normalize(way) * .04f; Frame(); var now = Foot(); step = MathF.Max(step, MathF.Abs(now - was)); was = now; } }
            To(0, -.5f); Check(MathF.Abs(Foot() - ground - .415f) < .01f, "lounger: not on its pad", Foot() - ground); To(0, .5f); Check(MathF.Abs(Foot() - ground - .74f) < .02f, "lounger: not up its back", Foot() - ground); To(1.2f, 0); Check(MathF.Abs(Foot() - ground) < .004f, "lounger: still up beside it", Foot() - ground); Check(step < .08f, "lounger: up in one jump", step);
            To(0, -.5f); Party.Seats.Click(item); Check(Till(9, () => ((string)Party.Seats.Mine).Length > 0), "lounger: lain down on"); Frames(150); Check(MathF.Abs(Foot() - ground) < .004f, "lounger: lies there, and put up as well", Foot() - ground); Party.Seats.GetUp(); Till(5, () => !(bool)Party.Seats.Any); Gone(item);
        }
        stands = Stood; Frames(3);
        float Foot() => mySkeleton->Transform.Position.Y;
    }
    /// <summary>In by its door, sat inside it, water on the stones, up for an emote under its roof.</summary>
    private static void Sauna() {
        _ = Party; stands = Stood; var item = Up("rp_sauna", Stood + new Vector3(0, 0, 3.2f)); scene.SetLit((long)me, item.P.Id, true); Frames(5); var wall = 0f; Party.Seats.Click(item);
        Check(Till(16, () => { var at = InPool(item, stands); if(MathF.Abs(at.Y) < 1.15f && MathF.Abs(at.X) is > 1.0f and < 1.25f) wall++; return ((string)Party.Seats.Mine).Length > 0; }), "over to it and in"); Check(wall < 1, "through its wall, not by its door", wall); Frames(90);
        var hips = InPool(item, Drawn("j_kosi")); var head = InPool(item, Drawn("j_kao")); if(looks) Console.WriteLine($"     sauna: hips {hips}, head {head}"); Check(MathF.Abs(hips.X) < 1 && MathF.Abs(hips.Y) < 1.19f && hips.Z is > .6f and < 1.0f, "not sat on its bench", hips); Check(new Vector2(head.X, head.Z - 1.17f).Length() < 1.1f, "the head's through its roof", head);
        var acts = Headless.Kind("GardenAct")!; Party.Acts.Do(item, Enum.Parse(acts, "Ladle")); Check(Till(6, () => ((ValueTuple<float, float>)Party.Saunas.How(item)).Item2 > .3f), "no steam off the stones"); Check(Told("gact", d => d[2].GetInt32() == 1), "told of the water", Said()); Frames(120); Check(Finite(), "a body that's nowhere");
        Party.Seats.Legs = true; sways = Kicks; for(var i = 0; i < 90; i++) { Party.Seats.Sitting[me].Emotes = true; Frame(); } sways = null; Check(MathF.Abs(InPool(item, Drawn("j_kosi")).Z - hips.Z) < .1f, "up off the bench for an emote"); Party.Seats.Legs = false; Frames(90);
        for(var i = 0; i < 6; i++) { Party.Seats.MoveOver(); Frames(40); Check(Finite(), "moved over: a body that's nowhere"); } foreach(var bad in new[] { "[]", "[1,2,3]", $"[\"{(string)item.Key}\",1,9]", $"[\"{(string)item.Key}\",0,0]", $"[\"{(string)item.Key}\",1e30,0]", "{}" }) { Tells(",\"gact\":" + bad); Frames(4); Check(Finite(), "told " + bad); } Quiet();
        Party.Seats.GetUp(); Till(5, () => !(bool)Party.Seats.Any); Gone(item); stands = Stood; Frames(130); Check(!(bool)Party.Saunas.Any, "the room's still kept");
    }

    /// <summary>By a click on it, as anybody would: a lighter out, down to it, lit.</summary>
    private static void Lit(dynamic fire) {
        var words = Open.Of(h.Get("props.Games")!).Of(fire.P.Rig.Kind); var (name, does) = ((string, Action))words.It.GetType().GetMethod("First", Headless.Any)!.Invoke(words.It, new object[] { ((Open)fire).It!, 0 })!; Check(name == "Light it", "a click lights it", name); does(); Check(Till(9, () => (bool)fire.P.Lit), "never lit", h.Get("propDoings.rpSaid")!); if(looks) Console.WriteLine("     lit by a click"); Till(5, () => props.Held(me, 0) == null); Frames(30);
    }
    /// <summary>A marshmallow over the fire and into the mouth, a log on it, pairs told of both.</summary>
    private static void Campfire() {
        _ = Party; stands = Stood; var fire = Up("rp_campfire", Stood + new Vector3(0, 0, 1.5f)); Frames(5); Party.Campfires.Roast(fire); Check(((string)Party.Campfires.Mine).Length == 0, "roasted over a cold one"); Lit(fire); Frames(60); Party.Campfires.Roast(fire); Frames(120);
        Vector3 mid = fire.P.Grip.At; var tip = Tip(); if(looks) Console.WriteLine($"     its end {tip - mid}, the hand {Drawn("j_te_r") - mid}"); Check(new Vector2(tip.X - mid.X, tip.Z - mid.Z).Length() < .35f && tip.Y - mid.Y is > .25f and < .9f, "the marshmallow isn't over the fire", tip - mid); Check(Vector3.Distance(Drawn("j_te_r"), Hand()) < .16f, "the hand isn't on the stick", Vector3.Distance(Drawn("j_te_r"), Hand())); Check(Told("roast", d => d.GetArrayLength() == 3 && d[2].GetInt32() == 0), "told of it", Said());
        var jerk = 0f; var was = Drawn("j_te_r"); var went = Vector3.Zero; for(var i = 0; i < 120; i++) { Frame(); var at = Drawn("j_te_r"); var moved = at - was; if(i > 1) jerk = MathF.Max(jerk, (moved - went).Length()); (was, went) = (at, moved); } Check(jerk < .006f, "the hand jerks", jerk);
        Party.Campfires.Eat(); var near = 9f; for(var i = 0; i < 110; i++) { Frame(); near = MathF.Min(near, Vector3.Distance(Tip(), Drawn("j_kao"))); } if(looks) Console.WriteLine($"     eaten {near * 100:0} cm from the head's joint"); Check(near < .24f, "it's never at the mouth", near); Check(Till(4, () => ((string)Party.Campfires.Mine).Length == 0), "the stick stays out");
        Party.Acts.Do(fire, Enum.Parse(Headless.Kind("GardenAct")!, "Log")); Frames(90); Check(Told("gact", d => d[2].GetInt32() == 0), "told of the log", Said()); Check(Finite(), "a body that's nowhere");
        for(var i = 0; i < 60; i++) { Tells($",\"roast\":[\"{(string)fire.Key}\",{(int)(DateTime.UtcNow.TimeOfDay.TotalSeconds * 10) - 20 + 1},0]"); Frame(); } Check((bool)Party.Campfires.Any, "a pair's marshmallow"); foreach(var bad in new[] { "[]", "[1,2,3]", $"[\"{(string)fire.Key}\",-5,0]", $"[\"{(string)fire.Key}\",1e30,0]", "{}", "\"x\"" }) { Tells(",\"roast\":" + bad); Frames(4); Check(Finite(), "told " + bad); } Quiet();
        // logs and a chair to sit on round it; a lounger
        foreach(var type in new[] { "rp_log_seat", "rp_camp_chair", "rp_sun_lounger" }) { stands = Stood; var seat = Up(type, Stood + new Vector3(0, 0, -1.6f)); Frames(3); Party.Seats.Click(seat); Check(Till(9, () => ((string)Party.Seats.Mine).Length > 0), type + ": sat on it"); Frames(90); var hips = InPool(seat, Drawn("j_kosi")); if(looks) Console.WriteLine($"     {type}: hips {hips}"); Check(hips.Z is > .40f and < .75f && MathF.Abs(hips.Y) < .5f, type + ": not on it", hips); Check(FaceOff() < .003f && Finite(), type + ": a face that's off"); Party.Seats.GetUp(); Till(4, () => !(bool)Party.Seats.Any); Gone(seat); Frames(5); }
        stands = Stood; Gone(fire); Frames(130); Check(!(bool)Party.Campfires.Any, "the fire's still kept");
        Vector3 Tip() => One("Tip"); Vector3 Hand() => One("Hand"); Vector3 One(string what) { foreach(System.Collections.DictionaryEntry r in (System.Collections.IDictionary)((Open)Party.Campfires.roasts).It!) if((nint)r.Key == me) return (Vector3)r.Value!.GetType().GetProperty(what, Headless.Any)!.GetValue(r.Value)!; return default; }
    }

    /// <summary>Two to eight at a table, each on a chair of their own, looking at it; nobody gets up through it for an emote.</summary>
    private static void Dinner() {
        _ = Party; var laid = Headless.Kind("DinnerLaid")!; foreach(var type in new[] { "rp_dining_table", "rp_dining_cloth" }) for(var size = 0; size < 4; size++) {
            stands = Stood; var item = Up(type, Stood + new Vector3(0, 0, 2.6f), pose: (int)laid.GetMethod("Pose", Headless.Any)!.Invoke(null, [size, true])!); Frames(5); var name = $"{type} for {(size + 1) * 2}"; Check((int)Party.Seats.Free(item) == (size + 1) * 2, name + ": as many places", (int)Party.Seats.Free(item)); Party.Seats.Click(item); Check(Till(12, () => ((string)Party.Seats.Mine).Length > 0), name + ": sat down"); Party.Seats.Legs = true; Frames(90);
            foreach(var bone in new[] { "j_kosi", "j_kao" }) { var at = InPool(item, Drawn(bone)); Check(MathF.Abs(at.Y) > .47f, name + $": {bone} over the table", at); if(looks && bone == "j_kosi") Console.WriteLine($"     {name}: hips {at}"); } var low = InPool(item, Drawn("j_asi_b_l")); Check(low.Z < .755f, name + ": the knees are through it", low);
            var hips = Drawn("j_kosi"); for(var i = 0; i < 60; i++) { Party.Seats.Sitting[me].Emotes = true; Frame(); } Check(Vector3.Distance(hips, Drawn("j_kosi")) < .03f, name + ": up for an emote", Drawn("j_kosi") - hips); Party.Seats.Legs = false; Party.Seats.GetUp(); Till(4, () => !(bool)Party.Seats.Any); Gone(item); Frames(5);
        }
        stands = Stood;
        // the square tub: in it, and with an emote in it
        foreach(var type in new[] { "rp_jacuzzi" }) { var tub = Up(type, Stood + new Vector3(0, 0, 2.6f)); Frames(3); Party.Seats.Click(tub); Check(Till(9, () => ((string)Party.Seats.Mine).Length > 0), type + ": in it"); Party.Seats.Legs = true; Frames(90); Check(InTub(tub, "j_ude_a_l").Z > .745f, type + ": the shoulders are under water", InTub(tub, "j_ude_a_l")); Party.Seats.Legs = false; Frames(60); sways = Kicks; for(var i = 0; i < 90; i++) { Party.Seats.Sitting[me].Emotes = true; Frame(); var foot = InTub(tub, "j_asi_d_l"); Check(foot.Z > .05f, type + ": a foot through its bottom", foot); } sways = null; Check(Finite(), type + ": a body that's nowhere"); Party.Seats.Legs = false; Frames(60); Party.Seats.GetUp(); Till(4, () => !(bool)Party.Seats.Any); Gone(tub); stands = Stood; Frames(5); }
        foreach(var type in new[] { "rp_parasol", "rp_string_lights" }) { var one = Up(type, Stood + new Vector3(0, 0, 2)); Frames(20); Check((bool)one.P.Placed, type + " doesn't stand"); Gone(one); Frames(3); }
    }
}
