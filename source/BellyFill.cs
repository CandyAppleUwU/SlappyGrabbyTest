using System;
using System.Collections.Generic;

namespace GrabbySlappy;

/// <summary>Eases the combined fill level onto the belly bones used for depth swelling.</summary>
internal sealed class Bellies(Action<nint, double, float> jiggleFill, Settings mainConfig, Pairs pairs) {
    private bool dynamicMode = mainConfig.DynamicFilling;
    internal bool ModeChanged() {
        if(dynamicMode == mainConfig.DynamicFilling) return false;
        dynamicMode = mainConfig.DynamicFilling;
        return true;
    }

    internal FillLevels Levels { get; } = new();
    private float Target(Settings c) => c.DynamicFilling
        ? Levels.Shape(c.FrontBellyFills ? c.FrontFillStrength : 0, c.BellyFills ? c.RearFillStrength : 0)
        : c.BellyFills ? bellyFillWant : 0;

    private const float BellyFillEach = 0.45f;      // (each time: this much of full)
    internal const float BellyFillMost = 0.22f;     // (full: this much wider forward)
    private const float BellyFillDrains = 900f;     // (s: full to empty by itself)
    private volatile float bellyFillWant;           // (yours: how full, 0..1)
    private readonly Dictionary<nint, float> bellyShown = ByAddress.Map<float>();   // (the bone update's: as it looks now, eased)

    /// <summary>What's sent of yours (in steps, not every little bit).</summary>
    internal float BellyFillSent(Settings config) => MathF.Round(Target(config) * 20f) / 20f;

    internal void BellyFillAdd(Settings config) {
        if(!config.BellyFills || SelfLalafell) return;
        bellyFillWant = MathF.Min(1f, bellyFillWant + BellyFillEach);
    }

    internal void BellyFillEmpty() => bellyFillWant = 0f;

    /// <summary>(Render, before the jiggle.) Each belly that's full - eased to how full it is, handed to the jiggle.</summary>
    internal void ApplyBellyFill() {
        var dt = Math.Clamp(lastDt, 0.001f, 0.1f);
        var now = clock.Elapsed.TotalSeconds;
        var me = SelfActor()?.Address ?? 0;
        ApplyYou(me, dt, now);
        foreach(var remote in pairs.All)
            if(remote.Owner != me) ApplyPair(remote.Owner, remote.Body.BellyFill, dt, now);
        Finish();
    }

    private void ApplyYou(nint me, float dt, double now) {
        if(bellyFillWant > 0f) bellyFillWant = MathF.Max(0f, bellyFillWant - dt / BellyFillDrains);
        var target = Target(mainConfig);
        if(me != 0 && (target > 0f || bellyShown.ContainsKey(me))) BellyEase(me, target, dt, now);
    }

    private void ApplyPair(nint actor, float fill, float dt, double now) {
        if(actor != 0 && (fill > 0f || bellyShown.ContainsKey(actor)) && Presence.Has(actor))
            BellyEase(actor, fill, dt, now);
    }

    private void Finish() => ByAddress.MakeRoom(bellyShown, 32);

    private void BellyEase(nint actor, float want, float dt, double now) {
        if(DrawnLalafell(actor)) want = 0f;
        bellyShown.TryGetValue(actor, out var shown);
        // (swells over a couple of seconds - goes down slower, pushed out)
        shown += (want - shown) * (1 - MathF.Exp(-dt * (want > shown ? 1.2f : 0.35f)));
        if(want <= 0f && shown < 0.002f) {
            bellyShown.Remove(actor);
            jiggleFill(actor, now, 0f);
            return;
        }
        bellyShown[actor] = shown;
        jiggleFill(actor, now, shown);   // (kept going while it's full)
    }
}
