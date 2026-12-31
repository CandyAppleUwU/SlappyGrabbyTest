using System;
using System.Collections.Generic;
using System.Threading;

namespace GrabbySlappy;

/// <summary>Whose bodies the arms are to have ready: those a hand needs, and the one the mouse rests on, whose making is stopped once it's no longer wanted.</summary>
internal sealed class ArmDemand {
    private const long PointFor = 250;                      // (ms the mouse has to stay on somebody: not everyone it passes in a crowd)
    private readonly List<(nint Who, bool Skin)> wanted = new(3);   // (two hands and a resting partner; made anew every frame)
    private (nint Who, long Since) pointed; private bool keys;
    private (nint Who, CancellationTokenSource Stop)? ahead;   // (what's being made is for the mouse alone. Null: for you, or a hand of yours)

    internal List<(nint Who, bool Skin)> Wanted => wanted;
    internal void Clear() => wanted.Clear();
    /// <summary>That one, for a hand. skin: theirs is asked for here too. Again: the first place kept, the stronger of the two.</summary>
    internal void Want(nint who, bool skin) {
        if(who == 0) return;
        for(var i = 0; i < wanted.Count; i++) if(wanted[i].Who == who) { if(skin) wanted[i] = (who, true); return; }
        wanted.Add((who, skin));
    }
    private bool Has(nint who) { foreach(var one in wanted) if(one.Who == who) return true; return false; }

    /// <summary>(Every frame) who the mouse is on, 0: nobody. keys: the grab keys are held; without them it asks for nobody.</summary>
    internal void Points(nint who, bool keys, long now) { this.keys = keys; if(!keys) who = 0; if(who != pointed.Who) pointed = (who, now); }
    /// <summary>Whom it's rested on for long enough, and no hand's after. 0: nobody.</summary>
    internal nint Rests(nint me, long now) => pointed.Who != 0 && pointed.Who != me && now - pointed.Since >= PointFor && !Has(pointed.Who) ? pointed.Who : 0;

    /// <summary>Making that one begins, for the mouse alone.</summary>
    internal CancellationToken Begins(nint who) {
        var stop = CancellationTokenSource.CreateLinkedTokenSource(Background.Stopping);
        ahead = (who, stop); return stop.Token;
    }
    /// <summary>(While it's being made) stopped if the keys are up, the mouse has settled on somebody else, or a hand waits for its turn.</summary>
    internal void Stops(long now, bool handWaits) {
        if(ahead is not { } one || Has(one.Who)) return;
        if(handWaits || !keys || pointed.Who != 0 && pointed.Who != one.Who && now - pointed.Since >= PointFor) one.Stop.Cancel();
    }
    /// <summary>It's done. Whose was stopped before that: to be made the next time it's asked for. 0: nobody's.</summary>
    internal nint Ends() {
        if(ahead is not { } one) return 0;
        var stopped = one.Stop.IsCancellationRequested; one.Stop.Dispose(); ahead = null; return stopped ? one.Who : 0;
    }
}
