using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace GrabbySlappy;

// Sounds: short clips built into the plugin (Sounds/*.wav, embedded in the dll), mixed and played by the plugin
// itself (NAudio) - quieter with distance, panned left / right as seen from the camera, and as loud as the game's own
// sound effects are set (master x sound effects volume). Asked for from anywhere (the bone update too); played from the
// UI thread.
public sealed partial class Plugin {
    private readonly Dictionary<string, float[]> soundClips = new();
    private readonly ConcurrentQueue<(string Name, Vector3? At, float Volume, float Offset, bool Fx, bool Voice)> soundQueue = new();
    private IWavePlayer? soundOut;
    private volatile bool soundOutStopped;     // (the device changed or went away: opened again on the next sound)
    private string soundDeviceId = string.Empty;          // (the device our sounds go to now - none: the plain output)
    private volatile string soundDeviceWanted = string.Empty;   // (the device the game's sound is on, as last found)
    private double soundDeviceCheckedAt = -10;
    private volatile bool soundDeviceChecking;
    private volatile bool soundDeviceWatchOff;   // (looking for the game's device: off - Wine, or it failed once)

    private static bool? onWine;
    /// <summary>Running under Wine / Proton (Linux, the Steam Deck): its ntdll has wine_get_version.</summary>
    private static bool RunningOnWine {
        get {
            if(onWine is { } known) return known;
            try {
                var ntdll = GetModuleHandleW("ntdll.dll");
                onWine = ntdll != 0 && GetProcAddress(ntdll, "wine_get_version") != 0;
            } catch(Exception) { onWine = false; }
            return onWine.Value;
        }
    }
    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern nint GetModuleHandleW(string name);
    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Ansi, ExactSpelling = true)]
    private static extern nint GetProcAddress(nint module, string name);
    private MixingSampleProvider? soundMixer;
    private bool soundBroken;
    private const int SoundRate = 44100;

    /// <summary>Play a sound (by file name, no extension) - at a spot in the world (null: as if in your ears), from
    /// <paramref name="offset"/> seconds into it.
    /// <paramref name="voice"/>: as loud as the game's voices are set (the moans) - anything else, its sound effects.</summary>
    private void PlaySound(string name, Vector3? at = null, float volume = 1, float offset = 0, bool fx = false, bool voice = false) {
        if(soundBroken || !SoundKindOn(name)) return;
        soundQueue.Enqueue((name, at, volume, offset, fx, voice));
    }

    /// <summary>Its kind turned on (Settings, Sound): by the sound's name - slaps, the leash's chains / clips / plugs,
    /// kisses; everything else is the DPS's (moans, impacts, sucks, gags).</summary>
    private bool SoundKindOn(string name) {
        if(name.StartsWith("slap_", StringComparison.Ordinal)) return config.SoundSlaps;
        if(name.StartsWith("chain_", StringComparison.Ordinal) || name.StartsWith("clip_", StringComparison.Ordinal) || name.StartsWith("plug_", StringComparison.Ordinal)) return config.SoundLeash;
        if(name.StartsWith("kiss_", StringComparison.Ordinal)) return config.SoundKiss;
        return config.SoundDps;
    }

    /// <summary>One of several takes, at random (e.g. "chain_soft" -> chain_soft_1 .. _5).</summary>
    private void PlaySoundOf(string family, int takes, Vector3? at = null, float volume = 1) =>
        PlaySound($"{family}_{random.Next(1, takes + 1)}", at, volume);

    /// <summary>Every frame (UI): what was asked for, started.</summary>
    private void UpdateSounds() {
        UpdateSoundReverb();
        SoundDeviceWatch();
        while(soundQueue.TryDequeue(out var s)) {
            try { StartSound(s.Name, s.At, s.Volume, s.Offset, s.Fx, s.Voice); }
            catch(Exception ex) { soundBroken = true; Log.Error(ex, "Sound playback failed - sounds are off till the plugin's reloaded."); }
        }
    }

    private void StartSound(string name, Vector3? at, float volume, float offset, bool fx, bool voice) {
        if(config.SoundsMutedTabbedOut && !GameInFront()) return;   // (tabbed out: not played at all - see WalkWithPair.cs)
        var clip = SoundClip(name);
        if(clip == null) return;
        EnsureSoundOut();
        var gain = volume * config.SoundVolume * GameSoundVolume(voice);
        var pan = 0f;
        float? heard = null;
        if(at is { } spot && CameraPosition(out var camera)) {
            // (quieter with distance: full within a tenth of the set distance, nothing past it - 1.5 m and 15 m by default)
            var distance = Vector3.Distance(camera, spot);
            heard = distance;
            var far = Math.Clamp(config.SoundDistance, 5f, 35f);
            var near = far * 0.1f;
            gain *= Math.Clamp(1 - (distance - near) / (far - near), 0, 1);
            if(GameGui.WorldToScreen(spot, out var onScreen)) {
                var width = Dalamud.Bindings.ImGui.ImGui.GetMainViewport().Size.X;
                if(width > 0) pan = Math.Clamp((onScreen.X / width) * 2 - 1, -1, 1) * Math.Clamp(config.SfxPan, 0f, 1f);
            }
        }
        if(gain <= 0.001f) return;
        // (the room: duller and more reverb further off - the DPS impacts, or every sound)
        var (smooth, send) = fx || (config.SfxAll && config.RoomEcho) ? SoundRoom(heard) : (1f, 0f);
        soundMixer!.AddMixerInput(new SoundVoice(clip, (int)(offset * SoundRate), gain, pan, smooth));
        if(send > 0f && soundReverb is { } reverb && reverb.Wet > 0f) reverb.Input.AddMixerInput(new SoundSend(clip, (int)(offset * SoundRate), gain * send, smooth));
    }

    /// <summary>The game's own loudness (master x sound effects - or x voice, for the moans; 0..1, and nothing if either's
    /// muted in the game) - 1 if it can't be read.</summary>
    private float GameSoundVolume(bool voice = false) {
        try {
            float v = 1;
            if(GameConfig.System.TryGet("SoundMaster", out uint master)) v *= master / 100f;
            if(GameConfig.System.TryGet("IsSndMaster", out bool masterOff) && masterOff) return 0;
            if(GameConfig.System.TryGet(voice ? "SoundVoice" : "SoundSe", out uint part)) v *= part / 100f;
            if(GameConfig.System.TryGet(voice ? "IsSndVoice" : "IsSndSe", out bool partOff) && partOff) return 0;
            return Math.Clamp(v, 0, 1);
        } catch(Exception) { return 1; }
    }

    /// <summary>Every few seconds (off the game's thread): which output the game's own sound is on - our sounds go there
    /// too. Moved since (the Windows default switched, or the game set to another device in Windows' per-app settings):
    /// opened again there on the next sound.</summary>
    private void SoundDeviceWatch() {
        if(soundDeviceWatchOff) return;
        // (Wine / Proton: its audio lacks what's needed to look - and Linux's own sound moves us with the game anyway)
        if(RunningOnWine) { soundDeviceWatchOff = true; return; }
        var now = clock.Elapsed.TotalSeconds;
        if(now - soundDeviceCheckedAt < 3 || soundDeviceChecking) return;
        soundDeviceCheckedAt = now;
        soundDeviceChecking = true;
        var current = soundDeviceId;
        System.Threading.Tasks.Task.Run(() => {
            try {
                var wanted = FindGameSoundDevice(current);
                soundDeviceWanted = wanted;
                if(soundOut != null && current.Length > 0 && wanted.Length > 0 && wanted != current) {
                    if(LoggingOn) Log.Debug($"[sound] the game's sound moved to another device - following it");
                    soundOutStopped = true;
                }
            } catch(Exception ex) {
                // (once is enough: not looked for again this session - the default device it is)
                soundDeviceWatchOff = true;
                soundDeviceWanted = string.Empty;
                Log.Warning($"[sound] couldn't look for the game's output ({ex.Message}) - using the default device from now on");
            } finally { soundDeviceChecking = false; }
        });
    }

    /// <summary>The output device the game is playing on: one where this process (the game - we're in it) has sound going.
    /// Ours counts too, on the device we play on - so another device with sound of this process going is where the game
    /// went; none: where we are already (or, nothing open yet, the Windows default). Its id, or empty: the default.</summary>
    private static string FindGameSoundDevice(string ours) {
        var pid = (uint)Environment.ProcessId;
        using var devices = new NAudio.CoreAudioApi.MMDeviceEnumerator();
        string? found = null;
        var oursActive = false;
        var failed = false;
        foreach(var device in devices.EnumerateAudioEndPoints(NAudio.CoreAudioApi.DataFlow.Render, NAudio.CoreAudioApi.DeviceState.Active)) {
            // (none of these objects is ever left to the garbage collector's clean-up: where the audio lacks a piece -
            // Wine - that clean-up throws, on its own thread, and that takes the whole game down. Let go of here, caught)
            GC.SuppressFinalize(device);
            NAudio.CoreAudioApi.AudioSessionManager? manager = null;
            try {
                manager = device.AudioSessionManager;
                GC.SuppressFinalize(manager);
                manager.RefreshSessions();
                var sessions = manager.Sessions;
                var playing = false;
                for(var i = 0; i < sessions.Count && !playing; i++) {
                    var session = sessions[i];
                    GC.SuppressFinalize(session);
                    try { playing = session.GetProcessID == pid && session.State == NAudio.CoreAudioApi.Interfaces.AudioSessionState.AudioSessionStateActive; }
                    finally { try { session.Dispose(); } catch(Exception) { } }
                }
                if(!playing) continue;
                if(device.ID == ours) oursActive = true;
                else found ??= device.ID;
            } catch(Exception) { failed = true; }
            finally {
                try { manager?.Dispose(); } catch(Exception) { }
                try { device.Dispose(); } catch(Exception) { }
            }
        }
        if(failed && found == null && !oursActive) throw new InvalidOperationException("the audio sessions couldn't be read");
        return found ?? (oursActive ? ours : string.Empty);
    }

    private void EnsureSoundOut() {
        if(soundOut != null && !soundOutStopped) return;
        if(soundOut != null) StopSounds();
        soundOutStopped = false;
        soundMixer = new MixingSampleProvider(WaveFormat.CreateIeeeFloatWaveFormat(SoundRate, 2)) { ReadFully = true };
        soundReverb = new SoundReverb();
        UpdateSoundReverb();
        soundMixer.AddMixerInput(soundReverb);
        // (the low-delay way: one shared stream on the default device, ~30 ms - the old output lagged a tenth of a second
        // behind the hit. Mixed at the device's own rate, so Windows needn't convert it. Can't be opened: the old way)
        // (on the device the game's sound is on - found every few seconds; not found yet: the Windows default)
        try {
            using var devices = new NAudio.CoreAudioApi.MMDeviceEnumerator();
            NAudio.CoreAudioApi.MMDevice? device = null;
            var wanted = soundDeviceWanted;
            if(wanted.Length > 0) {
                try { device = devices.GetDevice(wanted); if(device.State != NAudio.CoreAudioApi.DeviceState.Active) device = null; } catch(Exception) { device = null; }
            }
            device ??= devices.GetDefaultAudioEndpoint(NAudio.CoreAudioApi.DataFlow.Render, NAudio.CoreAudioApi.Role.Multimedia);
            soundDeviceId = device.ID;
            var rate = device.AudioClient.MixFormat.SampleRate;
            ISampleProvider feed = soundMixer;
            if(rate > 0 && rate != SoundRate) feed = new WdlResamplingSampleProvider(feed, rate);
            var wasapi = new WasapiOut(device, NAudio.CoreAudioApi.AudioClientShareMode.Shared, true, 30);
            wasapi.PlaybackStopped += (_, _) => { if(ReferenceEquals(soundOut, wasapi)) soundOutStopped = true; };
            wasapi.Init(feed);
            wasapi.Play();
            soundOut = wasapi;
            return;
        } catch(Exception ex) {
            if(LoggingOn) Log.Warning($"[sound] low-delay output couldn't open ({ex.Message}) - the plain one used");
        }
        soundDeviceId = string.Empty;
        var plain = new WaveOutEvent { DesiredLatency = 90, NumberOfBuffers = 3 };
        plain.Init(soundMixer);
        plain.Play();
        soundOut = plain;
    }

    private void StopSounds() {
        try { soundOut?.Stop(); soundOut?.Dispose(); } catch(Exception) { }
        soundOut = null;
        soundMixer = null;
        soundReverb = null;
    }

    /// <summary>A clip's samples (mono, 44.1 kHz), read from the dll once.</summary>
    private int slapTakes = -1;

    /// <summary>How many slap takes the plugin carries (slap_1 .. slap_N).</summary>
    private int SlapTakes() {
        if(slapTakes >= 0) return slapTakes;
        var names = new HashSet<string>(typeof(Plugin).Assembly.GetManifestResourceNames());
        slapTakes = 0;
        while(names.Contains($"GrabbySlappy.Sounds.slap_{slapTakes + 1}.wav")) slapTakes++;
        return slapTakes;
    }

    private float[]? SoundClip(string name) {
        if(soundClips.TryGetValue(name, out var known)) return known;
        float[]? samples = null;
        using(var stream = typeof(Plugin).Assembly.GetManifestResourceStream($"GrabbySlappy.Sounds.{name}.wav")) {
            if(stream != null) {
                using var reader = new WaveFileReader(stream);
                var provider = reader.ToSampleProvider();
                if(provider.WaveFormat.Channels == 2) provider = new StereoToMonoSampleProvider(provider);
                if(provider.WaveFormat.SampleRate != SoundRate) provider = new WdlResamplingSampleProvider(provider, SoundRate);
                var list = new List<float>();
                var buffer = new float[4096];
                int read;
                while((read = provider.Read(buffer, 0, buffer.Length)) > 0) for(var i = 0; i < read; i++) list.Add(buffer[i]);
                samples = list.ToArray();
            } else samples = OggClip(name) ?? MoanSlice(name);
            if(samples == null) Log.Warning($"[sound] no sound called {name}");
        }
        soundClips[name] = samples!;
        return samples;
    }

    /// <summary>A clip kept as .ogg in the dll (the longer ones - the moans): mono, 44.1 kHz.</summary>
    private static float[]? OggClip(string name) {
        using var stream = typeof(Plugin).Assembly.GetManifestResourceStream($"GrabbySlappy.Sounds.{name}.ogg");
        if(stream == null) return null;
        using var vorbis = new NVorbis.VorbisReader(stream, false);
        var channels = Math.Max(vorbis.Channels, 1);
        var list = new List<float>();
        var buffer = new float[4096 * channels];
        int read;
        while((read = vorbis.ReadSamples(buffer, 0, buffer.Length)) > 0)
            for(var i = 0; i + channels <= read; i += channels) {
                var sum = 0f;
                for(var c = 0; c < channels; c++) sum += buffer[i + c];
                list.Add(sum / channels);
            }
        var samples = list.ToArray();
        if(vorbis.SampleRate == SoundRate || vorbis.SampleRate <= 0 || samples.Length < 2) return samples;
        // (another rate: stretched to ours, straight between samples)
        var outLength = (int)((long)samples.Length * SoundRate / vorbis.SampleRate);
        var resampled = new float[outLength];
        for(var i = 0; i < outLength; i++) {
            var at = i * (double)vorbis.SampleRate / SoundRate;
            var j = Math.Min((int)at, samples.Length - 2);
            var t = (float)(at - j);
            resampled[i] = samples[j] + (samples[j + 1] - samples[j]) * t;
        }
        return resampled;
    }

    /// <summary>One clip playing: mono into stereo, with its loudness and pan.</summary>
    private sealed class SoundVoice : ISampleProvider {
        private readonly float[] clip;
        private int at;
        private readonly float left, right, smooth;
        private float low;
        public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(SoundRate, 2);

        public SoundVoice(float[] clip, int start, float gain, float pan, float smooth = 1f) {
            this.clip = clip;
            this.smooth = smooth;
            at = Math.Clamp(start, 0, clip.Length);
            // (equal power pan)
            var angle = (pan + 1) * MathF.PI / 4;
            left = gain * MathF.Cos(angle) * 1.414f * 0.7071f;
            right = gain * MathF.Sin(angle) * 1.414f * 0.7071f;
        }

        public int Read(float[] buffer, int offset, int count) {
            var frames = Math.Min(count / 2, clip.Length - at);
            for(var i = 0; i < frames; i++) {
                var s = smooth >= 1f ? clip[at + i] : (low += (clip[at + i] - low) * smooth);
                buffer[offset + i * 2] = s * left;
                buffer[offset + i * 2 + 1] = s * right;
            }
            at += frames;
            return frames * 2;   // (0 once done: the mixer drops it)
        }
    }
}
