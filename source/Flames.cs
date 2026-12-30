using System;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>Candles that burn: a small flame on each wick, never quite still, and the light round it.</summary>
internal sealed class Flames(GameParts its) {
    private const float Far = 22;

    internal static bool Burns(Prop p) => p.Lit && p.Rig.Wicks.Length > 0;
    internal bool Any { get { foreach(var item in its.Props.All) if(Burns(item.P) && item.Shown) return true; return false; } }

    internal int Draw(SmokePuff[] puffs, int n, Vector3 anchor) {
        if(!CameraPosition(out var eye)) return n;
        var time = its.Effects.Time;
        foreach(var item in its.Props.All) {
            var p = item.P; if(!Burns(p) || !item.Shown || Vector3.Distance(eye, item.DrawnAt) > Far) continue;
            for(var i = 0; i < p.Rig.Wicks.Length && n + 2 < puffs.Length; i++) {
                var w = p.Rig.Wicks[i]; var tip = item.DrawnAt + Vector3.Transform((new Vector3(w[0], w[1], w[2]) - p.Rig.Anchor) * p.Size, item.DrawnTurn);
                var own = p.Id % 50 + i * 7.3f; var view = Vector3.Normalize(eye - tip);
                // (two slow ways of wavering, a quick one now and then)
                var sway = .10f * MathF.Sin(time * 2.1f + own) + .07f * MathF.Sin(time * 3.7f + own * 2) + .10f * MathF.Max(0, MathF.Sin(time * .9f + own * 3) - .75f) * MathF.Sin(time * 14); var tall = 1 + .06f * MathF.Sin(time * 5.3f + own) + .03f * MathF.Sin(time * 13 + own);
                puffs[n++] = new SmokePuff { At = tip + Vector3.UnitY * (.011f * p.Size) - anchor, Size = .0170f * p.Size * tall, Thick = 1, Turn = sway, Own = own, Stretch = 1.15f, Light = 1, Hot = 1 };
                puffs[n++] = new SmokePuff { At = tip + Vector3.UnitY * (.016f * p.Size) + view * .012f - anchor, Size = .150f * p.Size * tall, Thick = .42f * (.93f + .07f * MathF.Sin(time * 7 + own)), Stretch = 1, Light = 1, Hot = 2 };
            }
        }
        return n;
    }
}
