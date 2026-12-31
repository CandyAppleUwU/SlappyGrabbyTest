using System;

namespace GrabbySlappy;

/// <summary>Tracks the two local reservoirs and the remaining amount in the single outgoing stream.</summary>
internal sealed class FillLevels {
    private readonly float[] level = new float[2];
    private readonly double[] clearFor = new double[2], dripIn = new double[2];
    private readonly float[] spill = new float[2];
    internal int Active { get; private set; } = -1;
    internal float Left { get; private set; }
    internal bool Overflow { get; private set; }
    internal bool Any => level[0] > 0 || level[1] > 0;
    internal static float Capacity(int h) => h == 0 ? 300 : 500;
    private static float Reserve(int h) => h == 0 ? 100 : 150;
    internal float Amount(int h) => level[h];

    private readonly bool[] simulated = new bool[2], inserted = new bool[2];
    internal bool Simulated(int h) => simulated[h];
    internal bool Inserted(int h) => inserted[h];
    internal void Simulate(int h, bool blocked) => simulated[h] = blocked;
    internal void EndSimulation() => Array.Clear(simulated);
    internal double DripSeconds(int h) => Math.Max(0, dripIn[h]) * (inserted[h] || simulated[h] ? 2 : 1);
    internal float StoredOverflow(int h) => Math.Max(0, level[h] - Capacity(h));
    internal float PendingSpill(int h) => spill[h];

    internal void Add(int h, float multiplier) {
        if(level[h] == 0) dripIn[h] = 1.5;
        var total = level[h] + 50 * (float.IsFinite(multiplier) ? Math.Clamp(multiplier, .25f, 3f) : 2);
        var limit = Capacity(h) + Reserve(h);
        // A spill waiting for a free renderer isn't extra storage.
        spill[h] = Math.Min(150, spill[h] + Math.Max(0, total - limit));
        level[h] = Math.Min(total, limit);
    }

    internal void Clear() {
        ClearSpot(0);
        ClearSpot(1);
        EndSimulation();
    }

    internal void ClearSpot(int h) {
        if(Active == h) Stop();
        level[h] = spill[h] = 0;
        clearFor[h] = dripIn[h] = 0;
    }

    internal void Stop() {
        Active = -1;
        Left = 0;
        Overflow = false;
    }

    internal bool Begin(int h, float amount, bool overflow = false) {
        if(h is < 0 or > 1 || !float.IsFinite(amount) || (amount <= 0 && amount != -1)
            || level[h] <= 0 || (Active >= 0 && (Active != h || Overflow != overflow))) return false;
        Active = h;
        Overflow = overflow;
        Left = amount == -1 ? level[h] : Math.Min(level[h], Left + amount);
        return true;
    }

    internal void Advance(float dt) {
        if(Active < 0) return;
        var h = Active;
        var take = Math.Min(Left, 100 * dt);
        if(Overflow) {
            var outside = Math.Min(spill[h], take);
            spill[h] -= outside;
            take -= outside;
            Left -= outside;
        }
        level[h] = Math.Max(0, level[h] - take);
        Left -= take;
        if(Left <= 0 || level[h] == 0) Stop();
    }

    internal void Age(int h, double dt, bool inside) {
        inserted[h] = inside;
        inside |= simulated[h];
        clearFor[h] = inside ? 0 : clearFor[h] + dt;
        if(Active == h || level[h] == 0) return;
        level[h] = Math.Max(0, level[h] - (float)(dt * (h == 0 ? 20 : 15) / 60));
        dripIn[h] -= inside ? dt / 2 : dt;
    }

    internal float Excess(int h) => spill[h] + (clearFor[h] < 1 ? 0 : StoredOverflow(h));
    internal bool Due(int h) => level[h] > 0 && dripIn[h] <= 0 && Active != h;

    internal void Dripped(int h, double roll) {
        level[h] = Math.Max(0, level[h] - 5);
        var band = level[h] / Capacity(h);
        var (min, max) = h == 0
            ? band switch { < .2f => (30, 60), < .5f => (15, 30), < .8f => (8, 15), _ => (4, 8) }
            : band switch { < .2f => (60, 120), < .5f => (30, 60), < .8f => (15, 30), _ => (8, 15) };
        dripIn[h] = min + (max - min) * roll;
    }

    internal float Shape(float front, float rear) {
        if(!Any) return 0;
        var a = float.IsFinite(front) ? Math.Clamp(front, 0, 1) : 0;
        var b = float.IsFinite(rear) ? Math.Clamp(rear, 0, 1) : 0;
        var x = Curve(level[0], [0, .4f, .72f, 1]) * a;
        var y = Curve(level[1], [0, .3f, .52f, .7f, .86f, 1]) * b;
        var extra = Math.Max(0, Math.Max((level[0] - 300) / 100 * a, (level[1] - 500) / 150 * b));
        return Math.Min(1.05f, x + y - x * y + .05f * extra);
    }

    private static float Curve(float amount, ReadOnlySpan<float> points) {
        var t = Math.Min(points.Length - 1, amount / 100);
        var i = Math.Min(points.Length - 2, (int)t);
        return points[i] + (points[i + 1] - points[i]) * (t - i);
    }
}
