using System;
using System.Collections.Generic;
using System.Numerics;

namespace GrabbySlappy;

/// <summary>The game's own swimming, for whoever's in a pool of ours: it plays it on them as in any water, by how fast they go and which way. What it can't know is how high our water is (SwimBodies).</summary>
internal sealed class SwimLoops(GameParts its) {
    private const float Runs = 3.6f, Sprints = 7.4f, Aside = .62f;   // (metres a second, for somebody of the usual size; how much of their way is to a side, for that one)
    private const float Settles = .12f;                     // (seconds: it's on their bones by then)
    private sealed class Loop { internal ushort Id { get; set; } internal double Since { get; set; } internal int Asked { get; set; } }
    private readonly Dictionary<nint, Loop> loops = ByAddress.Map<Loop>();
    private readonly Dictionary<string, ushort> known = new();

    /// <summary>The one for how they swim. went: how fast, in their own room (x left, z ahead). 0: it has none.</summary>
    internal ushort For(Swimmers.SwimPose does, Vector3 went, float size) => does switch {
        Swimmers.SwimPose.Float => Id("emote/swim_on_emot01_loop"), Swimmers.SwimPose.Tread => Id("normal/swim_on_idle"), Swimmers.SwimPose.Swim => Id("normal/swim_on_" + Stroke(went, size)), _ => 0,
    };
    internal static string Stroke(Vector3 went, float size) {
        var fast = new Vector2(went.X, went.Z).Length() / MathF.Max(size, .05f); if(fast < .05f) return "walk"; var (left, ahead) = (went.X / size / fast, went.Z / size / fast); var side = left > 0 ? "_l" : "_r";
        // (back: at a walk only)
        if(ahead < -Aside) return "walk_b"; if(MathF.Abs(left) > 1.2f * MathF.Abs(ahead)) return (fast > Runs ? "run" : "walk") + side;
        return fast > Sprints ? "sprint" : fast > Runs ? "run" : "walk";
    }
    private ushort Id(string key) {
        if(known.TryGetValue(key, out var id)) return id;
        foreach(var (row, name) in its.Timelines.TimelineNames()) if(row <= ushort.MaxValue && string.Equals(name, key, StringComparison.OrdinalIgnoreCase)) { id = (ushort)row; break; }
        if(LoggingOn) Log.Warning($"[pool] the game's {key}: {id}"); return known[key] = id;
    }

    /// <summary>One of the game's moves, once: getting into the water, water thrown about. False: it has none.</summary>
    internal bool Once(nint who, string key) { var id = Id(key); HeldLoop.Once(who, id); return id != 0; }
    internal const string Splash = "emote_sp/sp14", SplashSwimming = "emote_sp/sp14_swo", GetsIn = "normal/swim_on_into1";

    /// <summary>Held in that one from now on (0: in none). Whether the game has them swimming already: it may have to be loaded first. (From one stroke to another it goes by itself)</summary>
    internal bool Holds(nint who, ushort wants) {
        loops.TryGetValue(who, out var loop); var had = loop?.Id ?? 0; if(had == 0 && wants == 0) return false;
        var now = HeldLoop.Sits(who, had, wants); if(now == 0) { loops.Remove(who); return false; }
        if(loop == null) loops[who] = loop = new() { Since = RpClock }; (loop.Id, loop.Asked) = (now, renderFrame);
        if(HeldLoop.Plays(who).All is var plays && (plays == 0 || !known.ContainsValue(plays))) { loop.Since = RpClock; return false; } return RpClock - loop.Since > Settles;
    }
    /// <summary>(Once everyone's been asked for) whoever wasn't is let go of: out of the water, on a float, too far off.</summary>
    internal void Rest() {
        List<nint>? gone = null; foreach(var (who, loop) in loops) if(loop.Asked != renderFrame) (gone ??= []).Add(who);
        if(gone != null) foreach(var who in gone) { HeldLoop.Up(who, loops[who].Id); loops.Remove(who); }
    }
    internal void Off() { foreach(var (who, loop) in loops) HeldLoop.Up(who, loop.Id); loops.Clear(); }
}
