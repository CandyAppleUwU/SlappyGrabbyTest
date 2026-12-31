using System;
using System.Collections.Generic;
using System.Numerics;

namespace GrabbySlappy;

/// <summary>Wet skin and clothes, the game's own: out of a pool or a tub they shine till they've dried, in a sauna more the longer somebody's in it.</summary>
internal sealed class WetSkin(GameParts parts, GameHub games) : Game(parts, games) {
    private sealed class Skin {
        internal float Wet { get; set; } internal float Sweat { get; set; } internal float Set { get; set; } internal bool Known { get; set; }
        internal float Had { get; set; } = float.NaN;       // (how wet they were before that)
    }
    private readonly Dictionary<nint, Skin> all = ByAddress.Map<Skin>();
    private const float Dries = 30, SweatsIn = 50, Cools = 25;   // (seconds)
    internal bool Any => all.Count > 0;

    /// <summary>(The UI, every frame)</summary>
    internal void Step(float dt) {
        if(!config.Enabled || !config.RpWetSkin) { Off(); return; }
        foreach(var s in all.Values) s.Known = false;
        if(all.Count == 0 && !Games.Around.Seats.Any && !Games.Around.Swimmers.Any && !Games.Around.Saunas.Any) return;
        if(SelfActor() is { } me) One(me.Address, dt); foreach(var pair in pairs.All) if(pair.Owner is not 0 and var who_) One(who_, dt);
        List<nint>? gone = null; foreach(var (who, s) in all) if(!s.Known || s.Wet <= 0 && s.Sweat <= 0) { if(s.Known) Lays(who, s, 0); (gone ??= []).Add(who); } if(gone != null) foreach(var who in gone) all.Remove(who);
    }
    private void One(nint who, float dt) {
        if(!Root(who, out var at, out _, out _)) return; var around = Games.Around; var in_ = around.Seats.Water(who) != null || around.Swimmers.All.TryGetValue(who, out var swims) && swims.In && swims.Hit; var hot = 0f; var sweats = around.Saunas.Any && around.Saunas.Sweats(who, at, out hot);
        if(!all.TryGetValue(who, out var s)) { if(!in_ && !sweats) return; all[who] = s = new(); } s.Known = true;
        // (a towel in hand: soon dry)
        var towel = props.Held(who, 0) is { P.Rig.Kind: "towel" } || props.Held(who, 1) is { P.Rig.Kind: "towel" }; s.Wet = in_ ? 1 : MathF.Max(0, s.Wet - dt / Dries * (towel ? 6 : 1)); s.Sweat = sweats ? MathF.Min(1, s.Sweat + dt / SweatsIn * hot) : MathF.Max(0, s.Sweat - dt / Cools * (towel ? 4 : 1));
        Lays(who, s, Math.Clamp(MathF.Max(s.Wet, s.Sweat * .8f), 0, 1));
    }
    /// <summary>So wet, and no less than something else had them. 0: as that has them again.</summary>
    private static void Lays(nint who, Skin s, float much) { if(float.IsNaN(s.Had)) s.Had = BodyState.Soaked(who); if(!float.IsNaN(s.Had)) BodyState.Soak(who, MathF.Max(s.Had, much)); }
    internal void Off() { foreach(var (who, s) in all) if(ObjectAlive(who)) Lays(who, s, 0); all.Clear(); }
}
