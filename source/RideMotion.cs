using System;
using System.Numerics;

namespace SlappyProps;

/// <summary>What there is to ride.</summary>
public enum RideKind { Bike, Skateboard, Scooter }

/// <summary>A number that follows another softly: no jump in it, none in its speed either.</summary>
public struct Soft {
    public float At, Speed;
    public Soft(float at) => (At, Speed) = (at, 0);
    /// <summary>On its way there. quick: how fast (a second, 4 slow, 20 quick). bounce: 1 straight there, less swings past it.</summary>
    public float To(float goal, float quick, float dt, float bounce = 1) {
        // (in steps no longer than it can stand: a frame that took long isn't a kick)
        for(var left = MathF.Min(dt, .25f); left > 1e-5f;) { var h = MathF.Min(left, 1 / 120f); Speed += ((goal - At) * quick * quick - 2 * bounce * quick * Speed) * h; At += Speed * h; left -= h; }
        if(!float.IsFinite(At) || !float.IsFinite(Speed)) (At, Speed) = (goal, 0);
        return At;
    }
    /// <summary>The same for an angle: the short way round.</summary>
    public float Round(float goal, float quick, float dt, float bounce = 1) { At = goal - MathF.IEEERemainder(goal - At, MathF.Tau); return To(goal, quick, dt, bounce); }
}

// All that moves about somebody riding, off nothing but where they are, which way they look and whether they're in the air: that's all there is of a pair too, so every screen has the same.
// The game moves at once, stops at once and turns on the spot. Nothing here does: speed, turn, slope and jump each go through a spring first, and all the rest is made of those.
/// <summary>How somebody rides: how fast, how far over, where the pedals are, when they push off, a jump from the pop to the landing.</summary>
public sealed class RideMotion(RideKind kind, float wheel, uint seed) {
    public RideKind Kind { get; } = kind;
    private Soft speed, pace, heading, turning, lean, slope, stands, kick, bars, wobble, effort, sprint; private readonly RideJump jump = new(kind);
    private Vector3 was; private float yawWas, clock, coastTill, coastFrom = 6; private bool begun;

    /// <summary>Metres a second, along the ground.</summary>
    public float Speed => MathF.Max(0, speed.At);
    /// <summary>Which way it points (about the world's up).</summary>
    public float Heading => heading.At;
    /// <summary>How far over it leans, to the left (radians): into a turn.</summary>
    public float Lean => lean.At;
    /// <summary>Its nose over its tail (radians, up is more): the slope it's on, and what a jump does to it.</summary>
    public float Pitch => slope.At + jump.Nose;
    public float Slope => slope.At;
    /// <summary>How far the bars are round, to the left.</summary>
    public float Steer => bars.At;
    /// <summary>How far round the wheels are, the cranks.</summary>
    public float Wheels { get; private set; }
    public float Cranks { get; private set; } = .15f;
    /// <summary>1: stood still, a foot on the ground.</summary>
    public float Stands => Math.Clamp(stands.At, 0, 1);
    /// <summary>How deep in the knees, 0 to 1 and a bit; how far the feet are drawn up under them, in the air.</summary>
    public float Crouch => jump.Crouch;
    public float Tuck => jump.Tuck;
    /// <summary>In the air: 1.</summary>
    public float Up => jump.Up;
    /// <summary>How hard they push on: out of the saddle; over the bars.</summary>
    public float Effort => Math.Clamp(effort.At, 0, 1);
    public float Rushes => Math.Clamp(sprint.At, 0, 1);
    /// <summary>Speeding up (more than nothing) or braking, softly: what throws somebody back or on.</summary>
    public float Thrust => pace.Speed;
    /// <summary>Little corrections, to and fro: more of them slow than fast.</summary>
    public float Wobble => wobble.At;
    /// <summary>(A skateboard, a scooter) how far through a push with the foot: 0 to 1, or less than nothing: none now.</summary>
    public float Push { get; private set; } = -1;
    /// <summary>(A skateboard) how far round its long axis a kickflip has it: 0 to 1.</summary>
    public float Flip => jump.Flip;
    /// <summary>How long they've ridden (seconds): what sways goes by it. (Not by the wheels: they're only told as far as once round, and jump back there)</summary>
    public float Time => clock;
    /// <summary>In the air: since when; landed: how long ago, how hard (0 to 1).</summary>
    public float Air => jump.Air;
    public float Landed => jump.Landed;
    public float Hard => jump.Hard;
    /// <summary>How many jumps there've been: which trick comes next goes by that, and it's told to pairs.</summary>
    public int Jumps { get => jump.Count; set => jump.Had(value); }
    /// <summary>(A bicycle) it rolls, the pedals still.</summary>
    public bool Coasts => Kind == RideKind.Bike && MathF.Abs(kick.At) < .6f && speed.At > .6f;
    /// <summary>What's just happened, once each: for what's heard.</summary>
    public (bool Pops, bool Lands, bool Pushes) Now { get; private set; }
    private float pushAt = -1, pushNext = .15f;

    private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    private float Chance(int n) { var h = seed * 2654435761u ^ (uint)n * 2246822519u; h ^= h >> 15; h *= 0x2c1b3c6d; h ^= h >> 12; return (h & 0xFFFF) / 65535f; }

    /// <summary>A moment on. at: where they stand; yaw: which way they look; jumps: in the air; floor: how high the ground is under its front and its back wheel, off where they stand (0: as they do).</summary>
    public void Step(Vector3 at, float yaw, bool jumping, (float Front, float Back, float Apart) floor, float dt, bool rushes) {
        Now = default; if(!(dt > 0)) return; dt = MathF.Min(dt, .25f); clock += dt;
        if(!begun || Vector3.DistanceSquared(at, was) > 9) { (begun, was, yawWas) = (true, at, yaw); heading = new(yaw); speed = pace = default; }
        var way = at - was; var ahead = new Vector3(MathF.Sin(yaw), 0, MathF.Cos(yaw)); var flat = way with { Y = 0 }; var goes = flat.Length() / dt; if(goes > 25) goes = 25;
        // (backwards, sideways: the game has steps for that; a ride rolls back a little, never sideways)
        var along = goes > .05f ? Vector3.Dot(flat / dt, ahead) : 0; if(along < -.3f) goes = MathF.Min(goes, 2.2f) * -.8f;
        var climbs = way.Y / dt; was = at;
        speed.To(goes, 9, dt); pace.To(goes, 3.4f, dt);
        // round: after them, never as quick as they are
        heading.Round(yaw, 7.5f, dt); var spin = MathF.IEEERemainder(yaw - yawWas, MathF.Tau) / dt; yawWas = yaw; if(MathF.Abs(spin) > 14) spin = MathF.CopySign(14, spin); turning.To(spin * .35f + heading.Speed * .65f, 6.5f, dt);
        var v = MathF.Abs(speed.At); var most = Kind == RideKind.Bike ? .42f : Kind == RideKind.Skateboard ? .36f : .30f;
        // over into the turn, as much as that speed needs (not all of it: they turn far quicker than a road would let them)
        var over = MathF.Atan(v * turning.At * .42f / 9.81f); lean.To(Math.Clamp(over, -most, most), 5.2f, dt, .85f);
        var stops = v < .35f ? 1f : 0; stands.To(stops, stops > 0 ? 5.5f : 7.5f, dt); if(stands.At < .001f && stops == 0) stands = default;
        // slow, it's kept up by the bars; fast, by itself
        var restless = v > .3f ? .055f * MathF.Exp(-v * .55f) + .006f : 0; wobble.To(restless * (MathF.Sin(clock * 5.1f) + .6f * MathF.Sin(clock * 8.3f + 1.1f)), 9, dt);
        var turnIn = v > .5f ? Math.Clamp(turning.At * 1.02f / MathF.Max(v, 2.2f), -.6f, .6f) : 0; bars.To(turnIn * (Kind == RideKind.Bike ? .75f : .9f) + wobble.At + stands.At * (Kind == RideKind.Bike ? .30f : .18f), 9, dt, .9f);
        slope.To(jumping ? slope.At * .4f : Math.Clamp(MathF.Atan2(floor.Front - floor.Back, MathF.Max(floor.Apart, .1f)), -.5f, .5f), jumping ? 3 : 8, dt);
        Wheels = MathF.IEEERemainder(Wheels + speed.At * dt / MathF.Max(wheel, .01f) * (jump.Flying ? .985f : 1), MathF.Tau);
        var (pops, lands) = jump.Step(jumping, climbs, speed.At > 1, Chance, dt); Now = Now with { Pops = pops, Lands = lands };
        sprint.To(rushes && v > 4 ? 1 : 0, 3.2f, dt);
        if(Kind == RideKind.Bike) Pedals(v, dt); else Kicks(v, dt);
    }

    // ---- the pedals: as fast as legs go, not as the wheels do (it's got gears). Now and then they only roll, their feet level; so they do in a jump, in a hard turn, braking
    private void Pedals(float v, float dt) {
        if(clock > coastFrom) { coastTill = clock + 1.1f + 1.5f * Chance((int)(clock * 3)); coastFrom = coastTill + 6 + 9 * Chance((int)(clock * 5) + 7); }
        var rolls = jump.Flying || jump.Landed < .25f || v < .35f || pace.Speed < -3.5f || MathF.Abs(lean.At) > .30f || clock < coastTill && sprint.At < .3f;
        var turns = rolls ? 0 : (.62f + .105f * MathF.Min(v, 9)) * MathF.Tau * (1 + .10f * sprint.At);
        // (starting off: hard on them)
        effort.To(rolls ? 0 : Math.Clamp(pace.Speed * .30f, 0, 1) * .9f + .85f * sprint.At, 4.2f, dt);
        kick.To(turns, rolls ? 7 : 5, dt); var by = kick.At * dt;
        // (coming to rest level: on to the next place where they are, never back)
        if(rolls && kick.At < 2.6f) { var rest = stands.At > .3f ? .55f : 0; var on = MathF.IEEERemainder(Cranks - rest, stands.At > .3f ? MathF.Tau : MathF.PI); by = -on * (1 - MathF.Exp(-dt * 5)); kick.Speed = 0; kick.At *= MathF.Exp(-dt * 5); }
        Cranks = MathF.IEEERemainder(Cranks + by, MathF.Tau); Push = -1;
    }

    // ---- a push with the foot: to set off, and on a skateboard again every few seconds for as long as it rolls
    private void Kicks(float v, float dt) {
        const float Lasts = .92f; var may = !jump.Flying && jump.Landed > .35f && v > .45f && stands.At < .6f;
        if(pushAt >= 0) { pushAt += dt / (Lasts * (1.12f - .18f * sprint.At)) * (jump.Flying ? 2.3f : 1); if(pushAt >= 1) { pushAt = -1; pushNext = Kind == RideKind.Skateboard ? 1.15f + 1.7f * Chance((int)(clock * 7)) * (1 - .7f * sprint.At) : 1e9f; } }
        else { pushNext -= dt; if(v < .3f) pushNext = MathF.Min(pushNext, .02f); if(may && pushNext <= 0) { pushAt = 0; Now = Now with { Pushes = true }; } }
        Push = pushAt; effort.To(pushAt is > .25f and < .7f ? .6f : 0, 6, dt);
    }
}

// The game's up at once: so the pop is quick, the board or the front wheel first, then the rest of it comes level under them, down a little nose first, and the knees take it.
/// <summary>A jump on a ride, from the pop to the landing: how deep in the knees, how far the feet are drawn up, its nose, a kickflip.</summary>
internal sealed class RideJump(RideKind kind) {
    private Soft crouch, tuck, nose, up; private float fell; private bool flips;
    internal bool Flying { get; private set; }
    internal float Air { get; private set; }
    internal float Landed { get; private set; } = 9;
    internal float Hard { get; private set; }
    internal float Flip { get; private set; }
    internal int Count { get; private set; }
    internal void Had(int jumps) => Count = Math.Clamp(jumps, 0, 9999);
    internal float Nose => nose.At;
    internal float Crouch => crouch.At;
    internal float Tuck => tuck.At;
    internal float Up => Math.Clamp(up.At, 0, 1);
    private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    /// <returns>Whether it's just gone up, just come down.</returns>
    internal (bool Pops, bool Lands) Step(bool jumping, float climbs, bool rolls, Func<int, float> chance, float dt) {
        var (pops, lands) = (jumping && !Flying, !jumping && Flying);
        if(pops) { (Flying, Air, fell) = (true, 0, 0); Count++; crouch.Speed += 3.2f; flips = kind == RideKind.Skateboard && chance(Count) < .40f && rolls; }
        if(jumping) { Air += dt; fell = MathF.Min(fell, climbs); Landed = 0; }
        else if(lands) { (Flying, Landed) = (false, 0); Hard = Math.Clamp(MathF.Max(-fell / 7f, Air * .75f), .25f, 1); crouch.Speed += 5.0f * Hard + 1.2f; nose.Speed *= .3f; tuck.Speed -= 2; Air = 0; flips = false; }
        else Landed += dt;
        up.To(Flying ? 1 : 0, Flying ? 16 : 22, dt);
        // (up: its nose first. Over the top: level. Down: a little the other way)
        var first = kind switch { RideKind.Bike => .34f, RideKind.Skateboard => .52f, _ => .09f }; var pop = Flying ? first * Ease(Air / .07f) * (1 - Ease((Air - .12f) / .24f)) - .085f * Ease((Air - .42f) / .25f) : 0; nose.To(pop, 20, dt, .9f);
        tuck.To(Flying ? Ease((Air - .03f) / .16f) * (1 - .45f * Ease((Air - .48f) / .25f)) : 0, 15, dt, .85f);
        crouch.To(Flying ? .10f : 0, Flying ? 14 : 9.5f, dt, Flying ? 1 : .52f);
        Flip = flips && Flying ? Ease((Air - .10f) / .40f) : 0;
        return (pops, lands);
    }
}
