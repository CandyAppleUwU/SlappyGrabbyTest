using System.Linq;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>A bowl of soup made as one is: a pot of it put down where you click, then ladled into the bowl till that's full.</summary>
internal sealed class SoupKitchen(PropDoings doings, Props props, PlacedProps placing) {
    private enum Stage { Pot, Ladle }
    private sealed record Order(long Bowl, long Pot, RpRecipes.Recipe Of) {
        internal long Tool { get; set; }                       // (the ladle, out for all of it)
        internal Stage At { get; set; }
        internal double Since { get; set; }
        internal int Tries { get; set; }
    }
    private const float Near = 1.9f, Full = .88f;
    private Order? now;

    internal bool On => now != null;
    internal bool For(long bowl) => now?.Bowl == bowl;
    internal string Says => now is not { } o ? string.Empty : o.At == Stage.Pot ? $"{o.Of.Name}: click where the pot goes." : o.Of.Name;

    /// <summary>That soup in that bowl. A pot of it that's in reach already does.</summary>
    internal void Serve(RpItem bowl, RpRecipes.Recipe of) {
        End();
        if(SelfActor() is not { } me || props.Scene is not { } scene) return;
        var free = bowl.P.Side is { } side ? 1 - RpSide(side) : doings.RpHandFor(me.Address, bowl.P.Grip.At);
        if(free < 0 || !doings.FreeHand(me.Address, free)) { doings.Say("Your other hand has to be free: it ladles."); return; }
        var pot = props.All.FirstOrDefault(q => !q.Going && q.P.Placed && q.P.Rig.Bail.Length > 0 && q.P.Recipe == of.Id && q.P.Fill > .2f && Vector3.Distance(q.P.Grip.At, me.Position) < Near);
        var there = pot != null;
        pot ??= doings.Equip(me.Address, free, "rp_pot", 1);
        if(pot == null) return;
        if(!there) { scene.Make(me.Address, pot.P.Id, of); placing.StartPlacing(pot.P.Id); }
        scene.Stock(me.Address, bowl.P.Id, 0, pot.P.Liquid);
        scene.Dress(bowl.P.Id, Top.None, pot.P.Dress);
        now = new(bowl.P.Id, pot.P.Id, of) { At = there ? Stage.Ladle : Stage.Pot, Since = RpClock };
    }

    /// <summary>Not gone on with: what's in the bowl so far stays, and so does the pot.</summary>
    internal void End() {
        if(now is not { } o) return;
        now = null;
        if(props.Find(o.Tool, out var ladle)) { if(ladle.P.Busy) props.Scene?.Stop(ladle.P.Owner, ladle.P.Id); props.LetGo(ladle.P.Id); }
    }

    /// <summary>(The UI, every frame)</summary>
    internal void Step() {
        if(now is not { } o) return;
        if(SelfActor() is not { } me || props.Scene is not { } scene || !props.Find(o.Bowl, out var bowl) || bowl.Going || !props.Find(o.Pot, out var pot) || pot.Going) { End(); return; }
        if(o.At == Stage.Pot) {
            if(!pot.P.Placed || pot.P.Busy || pot.Way.Over < 1) { if(!pot.P.Placed && !pot.P.Busy && !placing.Placing(pot.P.Id)) { End(); props.LetGo(pot.P.Id); } return; }
            (o.At, o.Since) = (Stage.Ladle, RpClock);
        }
        if(Vector3.Distance(pot.P.Grip.At, me.Position) > Near + .6f) { End(); doings.Say("Too far from the pot."); return; }
        if(bowl.P.Busy || doings.RpOnWay || RpClock - o.Since < .35) return;
        if(bowl.P.Fill >= Full) { scene.Finish(me.Address, bowl.P.Id, o.Of); End(); doings.Say($"{o.Of.Name}: done."); return; }
        if(!props.Find(o.Tool, out var ladle) || ladle.Going) {
            var side = bowl.P.Side is { } hand ? 1 - RpSide(hand) : doings.RpHandFor(me.Address, bowl.P.Grip.At);
            if(side < 0 || !doings.FreeHand(me.Address, side) || doings.Equip(me.Address, side, "rp_ladle", 0) is not { } one) { if(++o.Tries > 90) End(); return; }
            (o.Tool, o.Since) = (one.P.Id, RpClock + .5); return;
        }
        if(ladle.P.Busy) return;
        if(pot.P.Fill < .02f || ++o.Tries > 8) { End(); return; }
        o.Since = RpClock; doings.RpDo(ladle, Use.Ladle, bowl.P.Id);
    }
}
