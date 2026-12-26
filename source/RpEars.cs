using System;
using FFXIVClientStructs.SQEX.Sd.Driver;
using FFXIVClientStructs.SQEX.Sd.Driver.Core;
using NAudio.Wave;

namespace GrabbySlappy;

// Your own ears after a few drinks, or a joint: how it all sounds (RpHearing.cs), the plugin's sounds and, if you want, the game's
// (RpGameSound.cs). As the drunk screen: only yours, off by itself where that is, nothing's sent to anyone.
public sealed partial class Plugin {
    private RpHearing? earsOwn;
    private RpGameSound? earsGame;
    private float earsDrunk, earsHigh, earsOut;
    private bool earsBroken, earsSaid;

    /// <summary>(The UI, every frame, after UpdateMood)</summary>
    private void UpdateEars(float dt) {
        // (through the phone's camera too: that has eyes of its own, but no ears)
        var off = !config.Enabled || tipsyOffNow || Conditions[Dalamud.Game.ClientState.Conditions.ConditionFlag.BetweenAreas] || !config.RpEarsOn || config.RpEars <= 0;
        var much = off ? 0 : Math.Clamp(config.RpEars, 0, 1);
        var k = 1 - MathF.Exp(-MathF.Min(dt, .1f) / (off ? .25f : 1.4f));
        earsDrunk = Go(earsDrunk, MathF.Min(tipsy.Drunk, 1) * much);
        earsHigh = Go(earsHigh, tipsy.High * much);
        // (passed out: with how dark it gets)
        earsOut = MathF.Max(sleepy.Shown.Dark, sleepy.Shown.Shut) * Math.Clamp(config.RpScreenOut, 0, 1) * much;
        // (what's hardly there isn't worth anything: then nothing's touched. Off: faded out in a third of a second, not slid back)
        var on = !off && !earsBroken && earsDrunk + earsHigh + earsOut > .02f;
        if(on && !RpHearing.Loaded) {
            var why = RpHearing.Load(System.IO.Path.Combine(Interface.AssemblyLocation.DirectoryName ?? ".", "SlappyEars.dll"));
            if(why != null) { earsBroken = true; Log.Warning($"[sound] drunk and high sound is off: {why}"); return; }
        }
        if(!RpHearing.Loaded) return;
        double now = clock.Elapsed.TotalSeconds, time = now - moodFrom;      // (the second: the picture's)
        (earsOwn ??= new RpHearing(SoundRate)).Want(on, earsDrunk, earsHigh, earsOut, config.RpScreenCalm, time, now);
        var game = on && config.RpEarsGame;
        if(game) earsGame ??= new RpGameSound(GameMixes);
        earsGame?.Step(game, earsDrunk, earsHigh, earsOut, config.RpScreenCalm, time, now);
        if(!earsSaid && (earsGame?.Why ?? (earsGame?.Missed == true ? "its last mix isn't where it's looked for" : null)) is { } what) { earsSaid = true; Log.Warning($"[sound] the game's own sound is left as it is: {what}"); }
        float Go(float x, float to) { x += (to - x) * k; return to <= 0 && x < .004f ? 0 : x; }
    }

    /// <summary>(Unloading, after the plugin's own sounds have stopped) the game's sound as it was, and its thread not in ours any more.</summary>
    private void EarsDispose() {
        earsBroken = true;
        var out_ = earsGame?.Dispose() != false;
        earsGame = null;
        lock(earsGate) { earsOwn?.Free(); earsOwn = null; }
        if(out_) RpHearing.Unload();
    }
    private readonly object earsGate = new();                                 // (the plugin's own sounds have a thread too)

    /// <summary>The last thing the plugin's own sounds go through.</summary>
    private sealed class SoundEars : ISampleProvider {
        private readonly ISampleProvider from; private readonly Plugin plugin;
        public WaveFormat WaveFormat => from.WaveFormat;
        public SoundEars(ISampleProvider from, Plugin plugin) { this.from = from; this.plugin = plugin; }
        public unsafe int Read(float[] buffer, int offset, int count) {
            var n = from.Read(buffer, offset, count);
            if(plugin.earsOwn == null || n < 2) return n;
            lock(plugin.earsGate) if(plugin.earsOwn is { Rests: false } ears) fixed(float* sound = &buffer[offset]) ears.Process(sound, n / 2, 2);
            return n;
        }
    }

    /// <summary>The game's last mixes: the one your headphones get, and the one that's all round (added to it). In each the equalizer, second in the row.
    /// Read the careful way: the game makes them anew when the device changes, and it doesn't ask us.</summary>
    private static unsafe int GameMixes(Span<RpGameSound.Mix> into) {
        var all = CoreMasterVoice.Instances();
        var known = (nint)Equalizer4Band.StaticVirtualTablePointer;
        var n = 0;
        if(all == null) return 0;
        for(var i = 0; i < 5 && n < into.Length; i++) {
            CoreMasterVoice mix; nint what;
            var at = (nint)all[i];
            if(at == 0 || !ReadCarefully(at, &mix, sizeof(CoreMasterVoice)) || mix.BusId is not (MasterBusId.Bed or MasterBusId.Ambisonics) || mix.EffectCount is < 2 or > 4) continue;
            var effect = (nint)mix.Effects[1].Value;
            // (what's kept there is the part of it that works on sound, 8 bytes in: what it is stands at its start)
            if(effect == 0 || !ReadCarefully(effect - 8, &what, 8)) continue;
            into[n++] = new() { Effect = effect, Known = known != 0 && what == known };
        }
        return n;
    }
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern unsafe int ReadProcessMemory(nint process, nint at, void* into, nint size, nint* read);
    /// <summary>Memory that may be gone by now: no, then, not a crash.</summary>
    private static unsafe bool ReadCarefully(nint at, void* into, int size) { nint read; return ReadProcessMemory(-1, at, into, size, &read) != 0 && read == size; }
}
