using System;

namespace GrabbySlappy;

// Too much: how it comes to passing out, what's between that and waking up again. No game in here, only time and how drunk.
internal sealed class RpSleepy {
    internal enum Stage : byte { Awake, Going, Out, Waking }
    internal const float From = 1.12f;                     // (how drunk before it starts: "Hammered". 12 drinks or so)
    private const float WaveIn = 1.15f, WaveLong = 2.7f;   // (seconds: a wave's top, and all of it)
    private const float RestAfter = 120;                   // (seconds awake again before it comes back)
    private const float KeyTime = 1.2f;                    // (a movement key held so long wakes you)
    internal Stage Now { get; private set; }
    /// <summary>0 to 1: at 1 it's over.</summary>
    internal float Tired { get; private set; }
    /// <summary>Seconds in this stage.</summary>
    internal float For { get; private set; }
    private float wave = -1, waveSize, next = 20, fought, rest, woken, sleeps;
    private int waves;

    /// <summary>How fast it comes: seconds from fine to gone, standing about.</summary>
    internal static float Takes(float drunk) => 480 * MathF.Pow(55f / 480, Math.Clamp((drunk - From) / (2 - From), 0, 1));
    private static float Ease(float x) { x = Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
    /// <summary>The wave there is right now, 0 to 1: the eyes go, the knees too.</summary>
    internal float Wave => Now != Stage.Awake || wave < 0 ? 0 : waveSize * (wave < WaveIn ? Ease(wave / WaveIn) : 1 - Ease((wave - WaveIn) / (WaveLong - WaveIn)));

    /// <param name="drunk">0 to 2, as RpTipsy has it.</param>
    /// <param name="may">Off, a fight, a duty: nothing comes on, and whoever's out gets up.</param>
    /// <param name="moves">A movement key's held.</param>
    /// <param name="sits">Sitting or leaning on something: it comes on quicker.</param>
    /// <param name="wakes">Woken by someone, so much of it this frame: 1 is awake.</param>
    /// <param name="sleepsFor">Seconds out, if nobody wakes them. Under 0: till someone does, or a key.</param>
    /// <param name="falls">How long going down takes, and getting up.</param>
    internal void Step(float dt, float drunk, bool may, bool moves, bool sits, float wakes, float sleepsFor, float falls, float rises) {
        Go(dt, drunk, may, moves, sits, wakes, sleepsFor, falls, rises);
        // (whichever way it goes from one to the next: gone over to, never in one go)
        var to = Screen(falls, rises); var k = 1 - MathF.Exp(-dt * 5);
        Shown = new(Shown.Blur + (to.Blur - Shown.Blur) * k, Shown.Dark + (to.Dark - Shown.Dark) * k, Shown.Shut + (to.Shut - Shown.Shut) * k);
        if(to == default && Shown.Blur + Shown.Dark + Shown.Shut < .003f) Shown = default;
    }
    private void Go(float dt, float drunk, bool may, bool moves, bool sits, float wakes, float sleepsFor, float falls, float rises) {
        For += dt;
        rest = MathF.Max(0, rest - dt);
        switch(Now) {
            case Stage.Awake:
                if(!may || drunk < From || rest > 0) { Tired = MathF.Max(0, Tired - dt / (may ? 45 : 4)); if(wave >= 0) wave = (wave += dt) > WaveLong ? -1 : wave; return; }
                Tired = Math.Clamp(Tired + dt / Takes(drunk) * (moves ? .5f : sits ? 1.25f : 1) - wakes * .35f, 0, 1);
                if(wave >= 0) {
                    // (fought off: a key pressed in it, once. It buys time, it doesn't save anyone)
                    if(moves && fought <= 0 && Tired < 1) { fought = 1; Tired = MathF.Max(0, Tired - .045f); wave = MathF.Max(wave, WaveIn); }
                    wave += dt * (fought > 0 ? 1.8f : 1);
                    if(Tired >= 1 && wave >= WaveIn - .1f && waveSize > .95f) { To(Stage.Going); return; }
                    if(wave > WaveLong) wave = -1;
                    return;
                }
                next -= dt;
                if(Tired >= 1 || Tired > .3f && next <= 0) {
                    var far = Math.Clamp((Tired - .3f) / .7f, 0, 1);
                    waveSize = Tired >= 1 ? 1 : .35f + .55f * far;
                    (wave, fought) = (0, 0);
                    // (closer together the nearer it is, never quite the same time apart)
                    next = Math.Clamp(Takes(drunk) * (.20f - .12f * far), 5, 60) * (.8f + .4f * RpTipsy.Hash((uint)++waves * 7919));
                }
                return;
            case Stage.Going:
                if(!may) { To(Stage.Waking); return; }
                if(For >= falls) { To(Stage.Out); (woken, sleeps) = (0, sleepsFor); }
                return;
            case Stage.Out:
                woken = moves ? woken + dt / KeyTime : wakes > 0 ? woken + wakes : MathF.Max(0, woken - dt * .1f);
                if(!may || woken >= 1 || sleeps >= 0 && For >= sleeps) To(Stage.Waking);
                return;
            default:
                if(For >= rises) { To(Stage.Awake); Tired = 0; rest = RestAfter; next = 20; wave = -1; }
                return;
        }
    }
    /// <summary>Down, now: because they say so.</summary>
    internal void GoNow() { if(Now == Stage.Awake) To(Stage.Going); }
    internal void WakeNow() { if(Now is Stage.Out or Stage.Going) To(Stage.Waking); }
    internal void Clear() { Now = Stage.Awake; For = Tired = rest = woken = 0; wave = -1; next = 20; Shown = default; }
    private void To(Stage stage) { Now = stage; For = 0; }

    // ---------------------------------------------------------------- your own screen

    /// <summary>How it looks from in there. Blur, Dark: 0 to 1. Shut: the lids, 0 open. Slow all of it: nothing on it ever flashes.</summary>
    internal readonly record struct View(float Blur, float Dark, float Shut);
    internal View Shown { get; private set; }
    private View Screen(float falls, float rises) {
        switch(Now) {
            case Stage.Awake: { var w = Wave; return new(.80f * w, .62f * w, .55f * w * w); }
            case Stage.Going: {
                // the wave that did it, held; the lids drop, come up half way once, and that's it
                var half = Ease((For - 1.1f) / .5f) * (1 - Ease((For - 1.9f) / .6f));
                return new(.80f + .20f * Ease(For / 1.2f), .62f + .33f * Ease((For - .8f) / 2), MathF.Max(.55f, Ease((For - .25f) / .7f)) * (1 - .55f * half));
            }
            case Stage.Out: {
                // black - but every so often the eyes come open a crack: lights, someone's shape
                var n = MathF.Floor(For / 11); var t = For - n * 11 - 5; var crack = n > 0 || t > 0 ? Ease(t / 1.1f) * (1 - Ease((t - 2.2f) / 1.3f)) : 0;
                return new(1, .95f - .33f * crack, 1 - .42f * crack);
            }
            default: {
                // open, shut again, open: and it takes a while to come clear
                var open = .45f * Ease(For / 1.0f) * (1 - .8f * Ease((For - 1.5f) / .6f) * (1 - Ease((For - 2.2f) / .6f))) + .55f * Ease((For - 2.4f) / 1.6f);
                return new(1 - Ease((For - 1.2f) / MathF.Max(rises - 1.2f, 1)), .95f * (1 - Ease((For - .3f) / MathF.Max(rises * .8f, 1))), 1 - open);
            }
        }
    }
}
