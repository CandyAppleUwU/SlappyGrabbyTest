using System;
using System.Numerics;

namespace GrabbySlappy;

/// <summary>Joins fresh floor shots to nearby drops in the same look, leaving drips and push-out pools to their own growers.</summary>
internal static class FloorDrops {
    private const float Cell = 4f, MaxWidth = 20f; // metres per cell, centimetres across the short axis
    private const float Gap = .01f, MetresPerRadius = .005f; // diameters in cm, radii in metres
    private const float MaxStreak = 1.6f; // Shots: longest floor mark relative to its width

    // The distance to the edge along the line between the two centres, in the ellipse's own axes.
    private static float Radius(KeptBlob b, Vector3 direction) {
        var local = Vector3.Transform(direction, Quaternion.Conjugate(b.Turn));
        var x = local.X / b.Stretch.X;
        var z = local.Z / b.Stretch.Z;
        return MetresPerRadius / MathF.Sqrt(x * x + z * z);
    }

    private static int Index(float x) => (int)MathF.Floor(x / Cell);
    private static string Key(int x, int z) => $"f{x},{z}";
    internal static string Key(Vector3 at) => Key(Index(at.X), Index(at.Z));

    internal static bool Merge(KeptStore store, KeptBlob drop, double now, string? home = null) {
        var at = drop.Centre;
        KeptBlob? best = null;
        string? cell = null;
        var nearest = float.MaxValue;
        float scale = 0;
        // At most four cells, even at a corner. The centre can cross a boundary as the puddle grows.
        var incoming = MetresPerRadius * MathF.Max(drop.Stretch.X, drop.Stretch.Z);
        var maxReach = Gap + MaxWidth * MaxStreak * MetresPerRadius + incoming;
        var ix = Index(at.X);
        var iz = Index(at.Z);
        for(var dx = -1; dx <= 1; dx++) {
            if(dx != 0 && ix == Index(at.X + dx * maxReach)) continue;
            for(var dz = -1; dz <= 1; dz++) {
                if(dz != 0 && iz == Index(at.Z + dz * maxReach)) continue;
                var key = dx == 0 && dz == 0 && home != null ? home : Key(ix + dx, iz + dz);
                if(store.Find(key) is not { Owner: 0 } group) continue;
                foreach(var b in group.Blobs) {
                    if(!b.FloorShot || b.Shooter != drop.Shooter || b.Look != drop.Look || b.Foreign != drop.Foreign || b.ExpireAt <= now) continue;
                    var delta = at - b.Centre;
                    var d = delta.X * delta.X + delta.Z * delta.Z;
                    var remaining = b.Fade.Fading ? b.Fade.Scale(now) : 1f;
                    var bound = Gap + incoming + MetresPerRadius * MathF.Max(b.Stretch.X, b.Stretch.Z) * remaining;
                    if(d >= nearest || d > bound * bound) continue;
                    var distance = MathF.Sqrt(d);
                    if(MathF.Abs(delta.Y) > Math.Clamp(distance * (20f / 35f), 0.01f, 0.04f)) continue;
                    if(distance > Gap) {
                        var direction = new Vector3(delta.X, 0, delta.Z) / distance;
                        if(distance > Gap + Radius(b, direction) * remaining + Radius(drop, direction)) continue;
                    }
                    // Preserve the old ellipse's aspect and turn. Its area is proportional to X times Z.
                    var area = b.Stretch.X * b.Stretch.Z;
                    if(area <= 0) continue;
                    var grow = MathF.Sqrt(remaining * remaining + drop.Stretch.X * drop.Stretch.Z / area);
                    if(b.Stretch.X * grow > MaxWidth) continue;
                    best = b;
                    cell = key;
                    nearest = d;
                    scale = grow;
                }
            }
        }
        if(best == null) return false;
        var old = best.Centre;
        if(best.Fade.From != best.Fade.To)
            best.Fade = new(now, best.Fade.Scale(now) / scale, 1);
        best.Stretch *= new Vector3(scale, 1, scale);
        best.Centre = Vector3.Lerp(old, at with { Y = old.Y }, 0.04f);
        best.Where = best.Centre;
        best.Pool = true;
        best.Updated = now;
        if(Index(old.X) != Index(best.Centre.X) || Index(old.Z) != Index(best.Centre.Z)) {
            store.Take(cell!, best);
            store.Add(Key(best.Centre), 0, best.Centre, best);
        }
        return true;
    }
}
