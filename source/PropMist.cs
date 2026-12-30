using System;
using System.Collections.Generic;
using System.Numerics;

namespace GrabbySlappy;

/// <summary>Steam off warm water: slow, wide veils of it over a hot tub, thicker where the water's stirred.</summary>
internal sealed class PropMist(SmokeAir air) {
    private const float Near = 7, Far = 24, Most = 5;      // (metres from the camera: all of it, none; veils a second)
    private readonly Dictionary<long, float> owed = new();

    internal void Clear() => owed.Clear();

    internal void Step(RpItem item, float dt) {
        var p = item.P; if(!(p.Rig.Wet > 0)) return;
        if(!item.Shown || !p.Placed) { owed.Remove(p.Id); return; }
        var middle = PropsSeen.On(item, new Vector3(0, 0, p.Rig.Wet + .01f)); if(!float.IsFinite(middle.LengthSquared())) return;
        var there = CameraPosition(out var eye) ? Math.Clamp((Far - Vector3.Distance(eye, middle)) / (Far - Near), 0, 1) : 1; if(there <= .02f) return;
        owed.TryGetValue(p.Id, out var due); due += dt * Most * MathF.Sqrt(there); var wide = p.Rig.Box.Length > 3 ? p.Rig.Box[3] * .72f : .8f;
        for(; due >= 1; due--) {
            if(!air.Room(260)) { due = 0; break; }
            var (sin, cos) = MathF.SinCos(air.Some(0, MathF.Tau)); var out_ = wide * MathF.Sqrt(air.Chance.NextSingle()); var wisp = air.Chance.Next(3) == 0;
            air.Add(new SmokeAir.Puff {
                At = middle + new Vector3(cos, 0, sin) * (out_ * p.Size), Go = new Vector3(air.Some(-.030f, .030f), air.Some(.060f, .150f), air.Some(-.030f, .030f)), Life = air.Some(2.6f, 4.6f),
                From = air.Some(.050f, .095f) * p.Size, To = air.Some(.20f, .40f) * p.Size, Thick = (wisp ? .045f : .028f) * air.Some(.6f, 1.25f) * MathF.Sqrt(there), Grow = .9f, Turn = air.Some(-.4f, .4f), Spin = air.Some(-.12f, .12f),
                Own = air.Some(0, 60), Stretch = air.Some(1.1f, 1.8f), Light = air.Some(1.0f, 1.08f), Rise = .030f, Drag = .45f, Sway = .070f, Tile = wisp ? 12 + air.Chance.Next(3) : 8 + air.Chance.Next(4),
            });
        }
        owed[p.Id] = due;
    }
}
