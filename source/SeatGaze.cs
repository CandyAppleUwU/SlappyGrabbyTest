using System;
using System.Collections.Concurrent;
using System.Numerics;

namespace GrabbySlappy;

/// <summary>Whoever sits, lies or dances on something looks at whom they've picked as anybody does: the game turns their neck, head and eyes, all its own way. Only which way that one is it reckons from where they really stand,
/// and they're drawn somewhere else, turned another way. So that one direction is told it anew, each time it's worked it out. Likewise for whoever looks at somebody who's up on a prop's floor.</summary>
internal sealed unsafe class SeatGaze(Func<double> clock) {
    // (of one part of a gaze - head, eyes, back: whether it's on somebody; the direction, the world's, as long as it's far; whose it is. Read from the game's code on 2026-12-31)
    private const string Signature = "48 89 7C 24 ?? 55 48 8D 6C 24 ?? 48 81 EC ?? ?? ?? ?? 80 B9 ?? ?? ?? ?? 01 48 8B F9 74 13 32 C0";
    private const int On = 0x18, Whom = 0x20, Direction = 0x180, Whose = 0x190, First = 0x20, Each = 0x1E0, Parts = 6;
    private const uint Somebody = 1;
    private const double Fresh = .25;                       // (seconds: whoever isn't posed any more looks as the game has them)

    private delegate byte WaysDelegate(nint part);
    private readonly GameHook<WaysDelegate> hook = new("which way somebody looks");
    private double said;                                    // (when it's in the log again)
    private readonly ConcurrentDictionary<nint, (Vector3 Way, double Till)> aims = ByAddress.Shared<(Vector3, double)>();
    private readonly ConcurrentDictionary<nint, (uint Id, float High, double Till)> ups = ByAddress.Shared<(uint, float, double)>();

    /// <summary>(The bone update) That way, in their own room. Null: as the game has it.</summary>
    internal void Aims(nint who, Quaternion root, Vector3? way) {
        if(way is { } to && to.LengthSquared() is > 1e-6f and < 1e8f) aims[who] = (Vector3.Transform(to, root), clock() + Fresh); else if(!aims.IsEmpty) aims.TryRemove(who, out _);
    }
    /// <summary>(The UI, every frame) Drawn that much higher than the game has them: looked at, and looking, from there. 0: not any more.</summary>
    internal void Up(nint who, float high) { if(high > 0 && ObjectAlive(who) && CharacterAt(who) is var one && one != null) ups[who] = (one->EntityId, high, clock() + Fresh); else ups.TryRemove(who, out _); }
    private float UpOf(uint id) { if(id is 0 or 0xE0000000) return 0; var now = clock(); foreach(var (_, up) in ups) if(up.Id == id && up.Till >= now) return up.High; return 0; }
    /// <summary>(Every frame) There while somebody's asked for it.</summary>
    internal void Step() {
        var now = clock(); foreach(var (who, aim) in aims) if(aim.Till < now) aims.TryRemove(who, out _); foreach(var (who, up) in ups) if(up.Till < now) ups.TryRemove(who, out _);
        if(aims.IsEmpty && ups.IsEmpty) { if(hook.IsOn) hook.Rest(); return; }
        if(!hook.Settled(now)) hook.Ready(now, static () => Scanner.ScanText(Signature), Detour);
    }

    private byte Detour(nint part) {
        var did = hook.Original is { } game ? game(part) : (byte)0;
        try { if(did != 0 && !(aims.IsEmpty && ups.IsEmpty)) Turned(part); } catch(Exception ex) { Log.Warning(ex, "[seats] a look couldn't be aimed"); }
        return did;
    }
    /// <summary>One part of somebody's gaze, just worked out: from where they're drawn, if they're one of those. (Only if it's laid out as it was when this was made: after a game update that moved it, nothing's touched)</summary>
    internal bool Turned(nint part) {
        var gaze = *(nint*)(part + Whose); if(gaze == 0 || part < gaze + First || part >= gaze + First + Each * Parts || (part - gaze - First) % Each != 0) return false;
        var who = *(nint*)(gaze + 0x10); if(who == 0 || *(uint*)(part + On) != Somebody) return false; var moved = aims.TryGetValue(who, out var aim) && aim.Till >= clock(); if(!moved && ups.IsEmpty) return false;
        var one = CharacterAt(who); if(one == null || gaze != (nint)(&one->LookAt.Controller)) return false;
        // (somebody on their own feet: as the game has it, and as much higher as whom they look at is, or lower if they're up there themselves)
        if(!moved) { var by = UpOf(*(uint*)(part + Whom)) - UpOf(one->EntityId); if(by == 0) return false; *(Vector3*)(part + Direction) += Vector3.UnitY * by; return true; }
        if(LoggingOn && clock() > said) { said = clock() + 20; var was = *(Vector3*)(part + Direction); Log.Warning($"[seats] a look aimed anew: {MathF.Acos(Math.Clamp(Vector3.Dot(Vector3.Normalize(was), Vector3.Normalize(aim.Way)), -1, 1)) * 57.3f:0} deg from where the game had it, part {(part - gaze - First) / Each}"); }
        *(Vector3*)(part + Direction) = aim.Way; return true;
    }
    internal void Forget(nint who) => aims.TryRemove(who, out _);
    internal void Dispose() { aims.Clear(); ups.Clear(); hook.Off(); }
}
