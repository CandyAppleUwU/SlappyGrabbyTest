using System;
using System.Numerics;

namespace SlappyProps;

/// <summary>A ride's moving parts: its wheels, its fork, the pedals, what it leans on.</summary>
public static class RideParts {
    private static Vector3 At(float[] a, int i = 0) => new(a[i], a[i + 1], a[i + 2]);
    private static Quaternion About(Vector3 axis, float by) => Quaternion.CreateFromAxisAngle(axis, by);
    /// <summary>One and then another.</summary>
    private static Part Then(in Part first, in Part next) => new(next.Offset + Vector3.Transform(first.Offset, next.Turn), Quaternion.Normalize(next.Turn * first.Turn), first.Scale);
    private static Part Round(Vector3 pivot, Quaternion turn, Vector3 on = default) => new(pivot + on - Vector3.Transform(pivot, turn), turn, Vector3.One);

    /// <summary>Where each is. wheels, cranks, steer: as RideMotion has them; post, bars: how far its saddle's post, its bars are out; flip: once round (a skateboard); stands: 1 stood on its stand by itself, 0 it's folded away.</summary>
    public static void Set(Part[] parts, PropRig r, float wheels, float cranks, float steer, float post, float bars, float flip, float stands) {
        for(var i = 0; i < parts.Length; i++) parts[i] = Part.Identity;
        void Put(float bone, in Part p) { var b = (int)bone; if(b > 0 && b < parts.Length) parts[b] = p; }
        var over = Part.Identity; if(flip is > 0 and < 1 && r.Deck.Length > 1) over = Round(new(0, 0, r.Deck[1] - .02f), About(Vector3.UnitX, -flip * MathF.Tau));
        var fork = Part.Identity; if(r.Steer.Length > 6) { fork = Round(At(r.Steer), About(Vector3.Normalize(At(r.Steer, 3)), steer)); Put(r.Steer[6], fork); if(r.Rises.Length > 3) Put(r.Rises[3], Then(Part.Move(At(r.Rises) * bars), fork)); }
        if(flip > 0) { Put(1, over); foreach(var t in r.Trucks) Put(t, over); }
        for(var i = 0; i < r.Wheels.Length; i++) { var w = r.Wheels[i]; var rolls = Round(At(w), About(Vector3.UnitY, wheels)); Put(w[4], i == 0 && r.Steer.Length > 6 ? Then(rolls, fork) : flip > 0 ? Then(rolls, over) : rolls); }
        if(r.Crank.Length > 7) {
            var c = At(r.Crank); Put(r.Crank[5], Round(c, About(Vector3.UnitY, cranks))); var (sn, cs) = MathF.SinCos(cranks); float cr = r.Crank[3], y = r.Crank[4];
            for(var s = 0; s < 2; s++) { var way = s == 0 ? -1f : 1; var made = c + new Vector3(way * cr, s == 0 ? y : -y, 0); var now = c + new Vector3(way * cr * cs, s == 0 ? y : -y, -way * cr * sn); Put(r.Crank[6 + s], Round(made, About(Vector3.UnitY, .10f * MathF.Sin(cranks + s * MathF.PI)), now - made)); }
        }
        if(r.Saddle.Length > 6) Put(r.Saddle[6], Part.Move(At(r.Saddle, 3) * post));
        if(r.Stand.Length > 3) Put(r.Stand[3], Round(At(r.Stand), About(Vector3.UnitY, (1 - Math.Clamp(stands, 0, 1)) * 1.42f)));
    }
}
