using System;
using System.Collections.Generic;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>What comes back to whoever threw it: caught again, and ready for the next.</summary>
internal sealed class BallReturns(Props props, PropDoings propDoings, Sounds soundPlayer) {
    private readonly Dictionary<long, (int Side, bool Again, double At, bool Went)> back = new();
    private const float Catches = .62f, Waits = 6;

    /// <summary>A tennis ball's let go of: it may come back.</summary>
    internal void LetGo(RpItem item, int side, bool again) { if(item.P.Type == "rp_tennisball") back[item.P.Id] = (side, again, RpClock, false); }

    /// <summary>(The UI, every frame) near your hand again, on its way down: caught.</summary>
    /// <returns>The one that's to be thrown again. 0: none.</returns>
    internal long Step() {
        if(back.Count == 0) return 0;
        if(SelfActor() is not { } me || props.Scene is null) { back.Clear(); return 0; }
        List<long>? gone = null; long again = 0;
        foreach(var (id, b) in back) {
            if(!props.Find(id, out var item) || !item.P.Placed || RpClock - b.At > Waits || !Root(me.Address, out var at, out _, out var scale)) { (gone ??= new()).Add(id); continue; }
            var chest = at + Vector3.UnitY * (1.15f * scale.Y); var far = Vector3.Distance(item.DrawnAt, chest);
            if(!b.Went) { if(far > 1.5f) back[id] = b with { Went = true }; return 0; }
            if(far > Catches * MathF.Max(scale.Y, .6f) + .25f) continue;
            (gone ??= new()).Add(id);
            if(!propDoings.FreeHand(me.Address, b.Side)) continue;
            propDoings.RpTakeUp(item, b.Side);
            soundPlayer.Play("rp_ball_catch", item.DrawnAt, .26f, far: 10, source: me.Address);
            if(b.Again) again = id;
        }
        if(gone != null) foreach(var id in gone) back.Remove(id);
        return again;
    }
}
