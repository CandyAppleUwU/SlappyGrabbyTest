using System;
using System.Numerics;

namespace GrabbySlappy.Tests;

// What any seat of ours can do, at a card table and a board too; and that nobody gets up, or out of the water, but by the button.
internal static unsafe partial class Program {
    private static dynamic Part(dynamic item, int bone) => Open.Of(((System.Collections.IList)item.DrinkParts.It)[bone]!);
    private static void TablePoses(string name, string type, int kind) {
        _ = Party; var board = type == "rp_chess"; if(board) h.Setting("RpBoardGame", kind); var item = Up(type, Stood + new Vector3(0, 0, 3), pose: board ? 0 : kind); Frames(5); string key = item.Key; dynamic part = board ? games.Boards : games.Cards;
        var seat = board ? (Vector3)Open.Kind("BoardTables").BoardSeat(item, 0, 0) : Seat(item, name); stands = new(seat.X, Stood.Y, seat.Z); Frames(3);
        if(board) { part.BoardJoin(key, 0); Against(key); } else { part.CardOpen(key); Frames(3); Join(part, key, name); } Check(Till(8, () => board ? (bool)part.boardSat : (bool)part.cardSat), name + ": sat down"); Frames(150);
        dynamic tables = Party.Tables; var nudge = Headless.Kind("SeatNudge")!; object By(float left, float up, float ahead, float turn) => Activator.CreateInstance(nudge, left, up, ahead, turn)!; Vector3 Hips_() => Drawn("j_kosi"); var usual = Hips_(); var fit = games.Cards.Bodies.cardSits[me].Fit; float out_ = fit.Out, high = fit.Seat;
        float Goes(int frames) { var jump = 0f; var was = Hips_(); for(var i = 0; i < frames; i++) { Frame(); jump = MathF.Max(jump, Vector3.Distance(was, Hips_())); was = Hips_(); } return jump; }
        // back, and the chair with them
        tables.Nudge = By(0, 0, -.30f, 0); var jumped = Goes(90); var off = Hips_() - usual; Check(MathF.Abs(new Vector2(off.X, off.Z).Length() - .30f) < .03f && MathF.Abs(off.Y) < .03f, name + ": not moved back", off); Check(jumped < .06f, name + ": moved back in one go", jumped);
        Check(MathF.Abs((float)games.Cards.Bodies.cardSits[me].Fit.Out - out_ - .30f) < .01f, name + ": the chair stays where it was"); Check((object?)games.Cards.Bodies.CardHoldOf(me, 1) == null, name + ": a hand on a table that's out of reach"); Check(Told("tsit", d => d[2].GetInt32() == -30), name + ": not told", Said());
        // closer, as far as they like; higher, round, aside
        tables.Nudge = By(0, 0, .5f, 0); Goes(90); off = Hips_() - usual; Check(new Vector2(off.X, off.Z).Length() is > .47f and < .53f, name + ": not as near as they like", off); tables.Nudge = By(.10f, .12f, 0, .5f); Goes(90); off = Hips_() - usual;
        Check(MathF.Abs(off.Y - .12f) < .03f && MathF.Abs(new Vector2(off.X, off.Z).Length() - .10f) < .03f, name + ": higher and aside", off); Check(MathF.Abs((float)games.Cards.Bodies.cardSits[me].Fit.Seat - high - .12f) < .01f && MathF.Abs((float)games.Cards.Bodies.cardSits[me].Fit.Turn - .5f) < .01f, name + ": the chair isn't"); Check(Finite(), name + ": a bone that's no number");
        tables.Nudge = By(0, 0, 0, 0); Goes(90); Check(Vector3.Distance(Hips_(), usual) < .02f, name + ": not back in place", Hips_() - usual);
        // nothing held: what the game plays has the legs as well, and they stay on their seat
        Vector3 Foot() => Drawn("j_asi_d_l"); float Kicked() { sways = Kicks; var at = Foot(); var far = 0f; for(var i = 0; i < 120; i++) { Frame(); far = MathF.Max(far, Vector3.Distance(at, Foot())); } sways = null; return far; }
        tables.Legs = true; Frames(40); var free = Kicked(); Check(free > .10f, name + ": free, and the legs are held", free); Check(Vector3.Distance(Hips_(), usual) < .25f, name + ": off their seat for it", Hips_() - usual); Check(Told("tsit", d => d[4].GetInt32() == 1), name + ": free isn't told", Said()); tables.Legs = false; Goes(60);
        // as on the ground, up on it; and back
        var poses = Party.Poses; foreach(var list in new[] { "chair", "floor" }) Headless.Field(poses.It.GetType(), list).SetValue(poses.It, list == "chair" ? new ushort[] { 640 } : new ushort[] { 650 }); poses.Mine = 1; jumped = Goes(90); Check((bool)tables.Ground(me), name + ": not as on the ground"); Check(jumped < .08f && Finite(), name + ": over to that in one go", jumped); poses.Mine = 0; Goes(90); Check(!(bool)tables.Ground(me) && Vector3.Distance(Hips_(), usual) < .03f, name + ": not back on the chair", Hips_() - usual);
        // heard of a pair's; rubbish isn't
        foreach(var bad in new[] { "[]", "[1,2,3]", "\"x\"", "[1e9,0,0,0,0]", "[\"a\",1,2,3,4]" }) { Tells($",\"tsit\":{bad}"); Frames(2); } Check(Finite(), name + ": garbled, and a body that's nowhere");
        Headless.Field(poses.It.GetType(), "chair").SetValue(poses.It, null); Headless.Field(poses.It.GetType(), "floor").SetValue(poses.It, null); Gone(item); Till(26, () => !AnyLeft()); Frames(20); Check(!(bool)Party.Tables.Any, name + ": somebody's still kept"); stands = Stood; games.Cards.Hud.cardOwesOpen = false; Frames(3);
    }

    /// <summary>Their keys don't get them up, nor out of a pool: they go along its side.</summary>
    private static void StaysPut() {
        _ = Party; stands = Stood; var chair = Up("rp_camp_chair", Stood + new Vector3(0, 0, 2)); Frames(3); Party.Seats.Click(chair); Check(Till(9, () => ((string)Party.Seats.Mine).Length > 0), "sat down"); Frames(40); var put = (object)Party.Stays.It; var holds = put.GetType().GetMethod("Holds", Headless.Any)!;
        (bool Held, float Left, float Ahead) Keys(float left, float ahead) { var all = new object[] { left, ahead, 0f }; var held = (bool)holds.Invoke(put, all)!; return (held, (float)all[0], (float)all[1]); }
        Check(Keys(0, 1) is { Held: true, Left: 0, Ahead: 0 }, "walking gets them off a chair"); Party.Seats.GetUp(); Check(Till(5, () => !(bool)Party.Seats.Any), "the button doesn't get them up"); Check(!Keys(0, 1).Held, "held with nothing to sit on"); Gone(chair); stands = Stood; Frames(5);
        var pool = Up("rp_pool_oval", Stood + new Vector3(0, 0, 5)); Frames(5); stands = (Vector3)pool.P.Grip.At; Check(Till(4, () => (object?)Party.Swimmers.You != null), "in the pool"); Frames(120); var far = 0f; var body = (FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)me;
        for(var way = 0; way < 6; way++) {
            stands = (Vector3)pool.P.Grip.At; Frames(4); var (sin, cos) = MathF.SinCos(way * MathF.Tau / 6); body->Rotation = 0; Vector3 before = stands;
            for(var i = 0; i < 200; i++) { var heads = (float)Headless.Kind("Walker")!.GetMethod("HeadsBy", Headless.Any)!.Invoke(null, [h.Call("SelfActor"), null])!; var (hs, hc) = MathF.SinCos(heads); var (_, left, ahead) = Keys(sin * hc - cos * hs, sin * hs + cos * hc); stands += new Vector3(hs * ahead + hc * left, 0, hc * ahead - hs * left) * (6f / 60); Frame(); if((object?)Party.Swimmers.You == null) break; } far = MathF.Max(far, Vector3.Distance(before, stands)); Check((object?)Party.Swimmers.You != null, $"out of the pool by walking, {way * 60} degrees", InPool(pool, stands));
        }
        Check(far > 1.5f, "hardly any swimming in there", far); stands = (Vector3)pool.P.Grip.At; Frames(4); Party.Swimmers.GetOut(); Check(Till(12, () => (object?)Party.Swimmers.You == null), "the button doesn't get them out"); Gone(pool); stands = Stood; Frames(20);
    }
}
