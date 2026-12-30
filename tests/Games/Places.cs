using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace GrabbySlappy.Tests;

// Where a game stands: a pool table in the place of a house's own billiard table, a hoop and a dart board up and down a wall.
internal static unsafe partial class Program {
    /// <summary>A house with these billiard tables in it, by their place in its list. What of them isn't to be seen.</summary>
    private static HashSet<int> House(params (int Place, Vector3 At, float Yaw)[] tables) {
        var hidden = new HashSet<int>();
        var table = Headless.Kind("HouseTables+Table")!; var place = games.Pool.Place;
        var look = typeof(Action<>).MakeGenericType(typeof(List<>).MakeGenericType(table));
        void Look(object into) { var list = (IList)into; list.Clear(); foreach(var (at, where, yaw) in tables) list.Add(Activator.CreateInstance(table, at, where, yaw)); }
        var fill = Delegate.CreateDelegate(look, new Fill(Look), typeof(Fill).GetMethod("Into")!);
        Action<int, bool> show = (at, on) => { if(on) hidden.Remove(at); else hidden.Add(at); };
        place.House = Activator.CreateInstance(typeof(ValueTuple<,>).MakeGenericType(look, typeof(Action<int, bool>)), fill, show);
        return hidden;
    }
    private sealed class Fill(Action<object> look) { public void Into(object into) => look(into); }

    private static void InTheirPlace() {
        var ball = Open.Of(h.Get("ballGame")!); var place = games.Pool.Place;
        var there = Stood + new Vector3(.9f, 0, 3.2f); var hidden = House((7, there, .6f), (9, Stood + new Vector3(0, 0, 30), 0));
        ball.RpSetUp("rp_pooltable"); Frames(30); var item = Mine("pool")[0]; item.Shown = true; Frames(30);
        Vector3 at = item.P.PutAt; float size = item.P.Size, yaw = item.P.PutYaw; float sunk = place.TheirSunk;
        Check(Vector3.Distance(at, there - Vector3.UnitY * sunk) < .001f && size > 1.6f && MathF.Abs(MathF.Sin(yaw - .6f)) < .001f, "a billiard table near: ours in its place, as big, the same way round", $"{at - there} {size} {yaw}");
        Check(hidden.SetEquals([7]), "...and that one, no other, isn't seen", string.Join(' ', hidden));
        Check(((string)Open.Of(h.Get("propWords")!).RpSayMore(item, 0L)).Contains("S1.65"), "...its size told");
        // (moved a little: still in it. Off to somewhere else: as big as it was, theirs is back)
        place.PoolStands(props.Scene, item, there + new Vector3(.6f, 0, 0), 0f, true); Frames(3); Check((float)item.P.Size > 1.6f && Vector3.Distance((Vector3)item.P.PutAt, at) < .001f, "pulled at a little: it stays in it");
        place.PoolStands(props.Scene, item, there + new Vector3(3, 0, 0), .2f, true); Frames(30); Check((float)item.P.Size == 1 && Vector3.Distance((Vector3)item.P.PutAt, there + new Vector3(3, 0, 0)) < .001f && hidden.Count == 0, "off somewhere else: as big as it was, theirs is back", $"{item.P.Size} {hidden.Count}");
        // (set anew there: it doesn't jump over to theirs)
        ball.RpStandsAgain(item); Check((float)item.P.Size == 1, "set anew: it stays where it is");
        place.PoolStands(props.Scene, item, there, 0f, true); Frames(3); Check(hidden.Count == 1, "back in it"); ball.RpStandsAgain(item); Check((float)item.P.Size > 1.6f, "set anew in it: it stays there too");
        Gone(item); Frames(3); Check(hidden.Count == 0, "put away: theirs is back");
        // (a pair's: by where it is)
        var theirs = Up("rp_pooltable", at, ours: false); theirs.P.Size = 1.65f; Frames(30); theirs.Shown = true; Frames(3); Check(hidden.Count == 1, "a pair's in it: theirs isn't seen either");
        h.Call("games.Off"); Check(hidden.Count == 0, "turned off: it's back"); Frames(3); Check(hidden.Count == 1, "on again");
        ball.RpSetUp("rp_pooltable"); Frames(3); Check((float)Mine("pool")[0].P.Size == 1, "somebody's in it already: yours beside it"); Gone(Mine("pool")[0]);
        Gone(theirs); Frames(3);
        // (low things carry a whole table, another table only its top - till you've said which)
        var own = Up("rp_pooltable", Stood + new Vector3(0, 0, 3)); House(); place.PoolStands(props.Scene, own, Stood + new Vector3(0, .4f, 3), 0f, true); Check((int)own.P.Pose == 0, "on a platform: the whole table"); place.PoolStands(props.Scene, own, Stood + new Vector3(0, .8f, 3), 0f, true); Check((int)own.P.Pose == 1, "on a table: its top");
        place.PoolPosed(own, 0); place.PoolStands(props.Scene, own, Stood + new Vector3(0, .8f, 3.1f), 0f, true); Check((int)own.P.Pose == 0, "said to be whole: it stays that"); Gone(own); Frames(3);
        Shots();
    }

    /// <summary>Somebody as most are can play on one that big: what their arms are short of, all over the cloth.</summary>
    private static void Shots() {
        // (a body's measured once somebody's at a table)
        var table = Up("rp_pooltable", Stood + new Vector3(0, 0, 3)); stands = Stood + new Vector3(0, 0, .9f); Frames(3); games.Pool.PoolJoin((string)table.Key); object? body = null; Till(6, () => { return (body = h.Call("standing.BodyOf", me)) != null; }); Check(body != null, "(a body)"); if(body == null) return; var from = Headless.Field(body.GetType(), "Base") is { } f ? f.GetValue(body)! : body.GetType().GetProperty("Base")!.GetValue(body)!; var stance = Headless.Kind("PoolStance")!; var kind = Headless.Kind("PoolStance+PoolBody")!;
        var rises = Headless.Kind("PoolBodies")!.GetMethod("PoolRiseFor", Headless.Any)!;
        (float Mean, float Bad) At(float size, float cloth) {
            var sum = 0f; int bad = 0, n = 0; var rise = (float)rises.Invoke(null, [from, 1f, -cloth, size])!;
            foreach(var x in new[] { -.9f, -.45f, 0, .45f, .9f }) foreach(var y in new[] { -.42f, -.2f, 0, .2f, .42f }) for(var a = 0; a < 12; a++) {
                var way = new Vector2(MathF.Cos(a * MathF.Tau / 12), MathF.Sin(a * MathF.Tau / 12));
                var who = Activator.CreateInstance(kind, from, 1f, -cloth + rise, new Vector2(0, -2), 1, default(Vector2))!;
                var stand = stance.GetMethod("PoolStandFor", Headless.Any)!.Invoke(null, [who, size, new Vector2(x, y) * size, way, null, null])!;
                var lacks = (float)Headless.Field(stand.GetType(), "Lacks")!.GetValue(stand)!; sum += lacks; n++; if(lacks > .10f) bad++;
            }
            return (sum / n, (float)bad / n);
        }
        var usual = At(1, .76f); var big = At(1.65f, .86f); var half = At(1.35f, .76f * 1.35f);
        games.Pool.PoolLeave(); Gone(table); Till(8, () => !AnyLeft()); stands = Stood; Frames(3);
        // (as big as ours goes by itself is what's been good enough: no more out of reach than on that)
        Check(big.Bad < half.Bad && big.Mean < half.Mean, "in their place: too many shots nobody can reach", $"usual {usual}, 135 % {half}, there {big}");
    }

    private static void OnWalls() {
        var ball = Open.Of(h.Get("ballGame")!); var map = Headless.Field(((Open)ball).It!.GetType(), "<map>P")!; var was = map.GetValue(((Open)ball).It);
        // (a wall, two metres on, that looks at you: from the floor up to three and a half)
        var wall = Stood.Z + 2; Func<Vector3, Vector3, float, (Vector3, Vector3)?> hits = (from, way, far) => way.Z > .01f && (wall - from.Z) / way.Z is var t and > 0 && t < far && from.Y < Stood.Y + 3.5f ? (from + way * t, -Vector3.UnitZ) : null;
        map.SetValue(((Open)ball).It, Activator.CreateInstance(Headless.Kind("TumbleMap")!, map.FieldType.GetProperty("Look")!.GetValue(was), hits));
        try {
            foreach(var type in new[] { "rp_dartboard", "rp_hoop" }) {
                var item = Up(type, Stood + new Vector3(0, 0, 1)); Frames(3); var hoop = type == "rp_hoop";
                foreach(var high in hoop ? new[] { 1.6f, 2.4f, 3.2f } : new[] { .9f, 1.7f, 2.6f }) {
                    Check((bool)ball.RpHangs(props.Scene, item, new Vector3(Stood.X + .3f, Stood.Y + high, wall), -Vector3.UnitZ), $"{type}: on the wall at {high}"); Frames(2);
                    Vector3 mid = hoop ? ball.RpRimOf(item.P) + new Vector3(0, .23f, 0) : ball.RpBullOf(item.P); Check(MathF.Abs(mid.Y - Stood.Y - high) < .010f && MathF.Abs(mid.X - Stood.X - .3f) < .001f && mid.Z < wall, $"{type}: its middle where the mouse is, at {high}", mid - Stood);
                    Check((bool)Open.Kind("OnWalls").Hangs(item.P), $"{type}: hangs");
                }
                Check(!(bool)ball.RpHangs(props.Scene, item, new Vector3(Stood.X, Stood.Y + 3.45f, wall), -Vector3.UnitZ), $"{type}: not where the wall ends");
                // (pairs hear it by its pose; one that has it there on its stand puts it on the wall as well)
                var heard = Up(type, (Vector3)item.P.PutAt, ours: false, pose: (int)item.P.Pose); Check((bool)Open.Kind("OnWalls").Hangs(heard.P) && (!hoop || (int)item.P.Pose == 3), $"{type}: a pair's, told of it"); Gone(heard);
                // (down again, by the mouse on the floor)
                ball.RpSlideStand(props.Scene, item, Vector2.Zero, Stood, (Vector3?)(Stood + new Vector3(0, 0, -2)), true); Frames(3); Check(!(bool)Open.Kind("OnWalls").Hangs(item.P), $"{type}: on its stand again"); Gone(item); Frames(3);
            }
        } finally { map.SetValue(((Open)ball).It, was); }
    }
}
