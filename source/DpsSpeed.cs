using System;
using System.Collections.Generic;
using System.Text.Json;
using FFXIVClientStructs.Havok.Animation.Playback.Control.Default;

namespace GrabbySlappy;

// The DPS window's Speed (0 to 200%): how fast you and whoever's in a DPS with you play it - the animation each of you
// plays (only the one that is the DPS: the face's and ears' own little ones left be), the two kept in step. Shared:
// your partner's plugin plays it at your speed too, unless they've set one of their own. The climax sequence starts
// from it - already going fast, it comes on fast.
public sealed partial class Plugin {
    private readonly Dictionary<nint, float> dpsSpeedOwn = new();   // (each animation's own speed, before ours)

    /// <summary>The speed the DPS goes at now: yours - or, left at 100%, a partner's who set one.</summary>
    private float DpsSpeedNow(List<nint> group) {
        var mine = Math.Clamp(config.DpsSpeed, 0f, 2f);
        if(MathF.Abs(mine - 1f) > 0.005f) return mine;
        foreach(var actor in group)
            if(RemoteFor(actor) is { } remote && MathF.Abs(remote.DpsSpeed - 1f) > 0.005f) return remote.DpsSpeed;
        return 1f;
    }

    /// <summary>You and whoever's in a DPS with you (your copy too, if it's in one with you).</summary>
    private List<nint> DpsSpeedGroup() {
        var group = new List<nint>();
        var me = SelfActor()?.Address ?? 0;
        if(me == 0) return group;
        foreach(var (from, on, _, _) in dpsNow) {
            if(from != me && on != me) continue;
            if(!group.Contains(from)) group.Add(from);
            if(!group.Contains(on)) group.Add(on);
        }
        return group;
    }

    /// <summary>(Every frame, UI - after the sequence) the DPS played at the speed set; back as it was when it's over.</summary>
    private unsafe void UpdateDpsSpeed() {
        if(SequenceOn) return;   // (the sequence has the speed - it starts from this one)
        var group = config.Enabled ? DpsSpeedGroup() : new List<nint>();
        var speed = group.Count > 0 ? DpsSpeedNow(group) : 1f;
        var controls = new HashSet<nint>();
        foreach(var actor in group) {
            var lead = TimelineBase(actor, out _, out var leadLength);
            if(lead == null) continue;
            foreach(var pointer in AnimationControls(actor)) {
                var c = (hkaDefaultAnimationControl*)pointer;
                if(MathF.Abs(c->hkaAnimationControl.Binding.ptr->Animation.ptr->Duration - leadLength) < 0.05f) controls.Add(pointer);
            }
        }
        // (the ones no longer playing - or the speed back to 100%: their own speed back)
        var live = new HashSet<nint>();
        foreach(var actor in group) live.UnionWith(AnimationControls(actor));
        foreach(var pointer in new List<nint>(dpsSpeedOwn.Keys)) {
            if(controls.Contains(pointer) && MathF.Abs(speed - 1f) > 0.005f) continue;
            if(live.Contains(pointer)) ((hkaDefaultAnimationControl*)pointer)->PlaybackSpeed = dpsSpeedOwn[pointer];
            dpsSpeedOwn.Remove(pointer);
        }
        if(MathF.Abs(speed - 1f) <= 0.005f) return;
        foreach(var pointer in controls) {
            var c = (hkaDefaultAnimationControl*)pointer;
            if(!dpsSpeedOwn.TryGetValue(pointer, out var own)) {
                own = float.IsFinite(c->PlaybackSpeed) && c->PlaybackSpeed > 0 ? c->PlaybackSpeed : 1f;
                dpsSpeedOwn[pointer] = own;
            }
            c->PlaybackSpeed = own * speed;
        }
    }

    /// <summary>An animation's own speed - not ours on top of it (the sequence goes from this).</summary>
    private float DpsOwnSpeed(nint pointer, float now) => dpsSpeedOwn.TryGetValue(pointer, out var own) ? own : now;

    /// <summary>The speed the sequence builds from: the DPS's, as it's going now.</summary>
    private float SequenceBase() {
        var group = DpsSpeedGroup();
        return group.Count > 0 ? DpsSpeedNow(group) : 1f;
    }

    private string DpsSpeedState() => !config.DpsOn || MathF.Abs(config.DpsSpeed - 1f) <= 0.005f ? string.Empty :
        FormattableString.Invariant($",\"dsp\":{Math.Clamp(config.DpsSpeed, 0f, 2f):0.##}");

    private static void ReceiveDpsSpeed(RemotePlayer remote, JsonElement d) {
        remote.DpsSpeed = d.TryGetProperty("dsp", out var s) && s.TryGetSingle(out var v) && float.IsFinite(v) ? Math.Clamp(v, 0f, 2f) : 1f;
    }
}
