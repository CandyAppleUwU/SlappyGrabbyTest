using System;
using System.Collections.Generic;
using System.Numerics;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>Whoever's sat on a pool's side with their legs in the water: by the game's own way of sitting, with whatever emote they do there, as on any other seat.</summary>
internal sealed class PoolSide(GameParts parts, GameHub games) : Game(parts, games) {
    private readonly Dictionary<nint, Seats.Sitter> on = ByAddress.Map<Seats.Sitter>();
    private RaceBone[] now = [], bare = []; private bool looks;
    /// <summary>Your hands lie beside you on its edge; an emote has your legs too.</summary>
    internal bool Arms => myArms; internal bool Legs => myLegs;
    private bool myArms, myLegs;
    internal void Sit(bool arms, bool legs) => (myArms, myLegs) = (arms, legs);

    /// <summary>(The UI, every frame) sits: they do now.</summary>
    internal void Step(nint who, bool sits, bool arms, bool legs) {
        if(!on.TryGetValue(who, out var s)) { if(!sits) return; on[who] = s = new(string.Empty, 0) { Way = SeatWay.Rim }; }
        (s.Wants, s.W, s.Laid, s.Free) = (sits, sits ? 1 : 0, arms, legs); var seats = Games.Around.Seats; seats.Moves(who, s, sits ? Games.Around.Poses.For(who, false) : (ushort)0);
        if(sits) s.Looks = Seats.Picked(who, SelfActor()?.Address ?? 0); else if(s.Anim == 0 || !ObjectAlive(who)) { on.Remove(who); seats.Emotes.Forget(who); }
    }
    /// <summary>(Once they've all been asked about) emotes are looked for as long as anybody sits.</summary>
    internal void Done() { if(on.Count > 0 || looks) Games.Around.Seats.Emotes.Step(); looks = on.Count > 0; }   // (once more after the last one's up: nothing's looked for then)
    /// <summary>The game has them sat by now, or in an emote over that.</summary>
    internal bool Sits(nint who) => on.TryGetValue(who, out var s) && s.Wants && (s.Emotes || s.Anim != 0 && HeldLoop.Plays(who).All == s.Anim);

    /// <summary>(The bone update) them on it, in their own room. at: the middle of its rim there; way: into the water; floor: what's under their feet. Null: they can't be.</summary>
    internal bool[]? Lays(nint who, WholeBody whole, RestBones rest, RaceBone[] to, Vector3 at, Vector3 way, float floor) {
        if(!on.TryGetValue(who, out var s) || WholeBody.SitOf(who, rest) is not { Good: true } sit) return null; var n = rest.Rest.Length; if(now.Length < n) (now, bare) = (new RaceBone[n + 32], new RaceBone[n + 32]);
        if(!whole.Reads(who, rest, now) || !Root(who, out var rootAt, out var rootTurn, out var scale)) return null; var dt = Math.Clamp(lastDt, 0, .1f); s.Moves.Free.Sees(sit, now, n, who, s.Loose, s.Run != null, dt); var emotes = s.Moves.Take(sit, now, n, s.Emotes, dt);
        var faces = MathF.Atan2(way.X, way.Z); floor = MathF.Max(floor, at.Y + sit.Flesh - sit.Shin * .97f);   // (their feet as far down as they go)
        sit.Lay(now, to, at, faces, floor, null, null);
        // (a hand either side of them, over its edge)
        s.ArmsOn = Math.Clamp(s.ArmsOn + (s.Laid && !emotes && !s.Loose ? 1 : -1) * dt / .4f, 0, 1); if(s.ArmsOn <= 0) return Ends();
        Array.Copy(to, bare, n); var left = Vector3.Cross(Vector3.UnitY, way);
        for(var side = 0; side < 2; side++) if(SeatBodies.Free(props, its.Hands, who, side)) { var out_ = left * (side == 0 ? 1 : -1); sit.Arm(to, side, new(at + out_ * .25f + way * .02f, Vector3.Normalize(way + out_ * .35f - Vector3.UnitY * .25f), Vector3.UnitY)); }
        if(s.ArmsOn < 1) { var w = SmoothStep(s.ArmsOn); for(var i = 0; i < n; i++) to[i] = new(Vector3.Lerp(bare[i].At, to[i].At, w), RaceSeat.Mid(bare[i].Turn, to[i].Turn, w)); }
        return Ends();

        bool[] Ends() {
            s.Moves.Free.Lays(sit, rest.Parents, sit.Own, to, at, at, faces);
            s.Moves.Look(sit, to, s.Looks is { } look ? Vector3.Transform(look - rootAt, Quaternion.Inverse(rootTurn)) / MathF.Max(scale.Y, .05f) : null, dt, s.Run != null); return sit.Own;
        }
    }
    /// <summary>(Once they're drawn so) their eyes.</summary>
    internal void Eyes(nint who, RestBones rest, RaceBone[] to, float w) { if(on.TryGetValue(who, out var s) && WholeBody.SitOf(who, rest) is { Good: true } sit) s.Moves.Eyes(its.Faces.Heads, who, sit, to, w); }
    internal void Off() { foreach(var (who, s) in on) { HeldLoop.Up(who, s.Anim); Games.Around.Seats.Emotes.Forget(who); } on.Clear(); }
}
