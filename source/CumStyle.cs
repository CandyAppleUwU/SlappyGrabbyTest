using System;
using System.Text.Json;

namespace GrabbySlappy;

// Each one comes their own way: how thick, how much, how far, how thick the ropes, drops or ropes only, how scattered -
// your Cum settings for yours, sent along so the others' plugins shoot yours the same; theirs, as they sent them, for
// theirs (your copy - no plugin of its own - comes as you've set it).
public sealed partial class Plugin {
    private sealed record CumStyle(float Thickness, float Amount, float DistanceMin, float DistanceMax, float RopeMin, float RopeMax, bool Droplets, float Spread);

    private CumStyle MyCumStyle() => new(
        Math.Clamp(config.CumThickness, 0.4f, 2.5f), Math.Clamp(config.CumAmount, 0.25f, 3f),
        Math.Clamp(MathF.Min(config.CumDistanceMin, config.CumDistanceMax), 0.1f, 1.5f), Math.Clamp(MathF.Max(config.CumDistanceMin, config.CumDistanceMax), 0.1f, 1.5f),
        Math.Clamp(MathF.Min(config.CumRopeThickMin, config.CumRopeThickMax), 0.3f, 2f), Math.Clamp(MathF.Max(config.CumRopeThickMin, config.CumRopeThickMax), 0.3f, 2f),
        config.CumDroplets, Math.Clamp(config.CumSpread, 0f, 1f));

    /// <summary>How this one comes: yours as you set it - a pair's as they sent it (not sent: as you set yours).</summary>
    private CumStyle CumStyleOf(nint from) {
        if(from != 0 && from != (SelfActor()?.Address ?? 0) && RemoteFor(from)?.CumStyle is { } theirs) return theirs;
        return MyCumStyle();
    }

    /// <summary>The most anyone coming now wants (how many of the stand-ins' pieces may be used).</summary>
    private float CumAmountMost() {
        var most = Math.Clamp(config.CumAmount, 0.25f, 3f);
        foreach(var o in otherClimaxes) most = MathF.Max(most, CumStyleOf(o.Actor).Amount);
        return most;
    }

    private string CumStyleState() {
        if(!config.DpsOn || SelfLalafell) return string.Empty;
        var s = MyCumStyle();
        return FormattableString.Invariant($",\"cs\":[{s.Thickness:0.##},{s.Amount:0.##},{s.DistanceMin:0.##},{s.DistanceMax:0.##},{s.RopeMin:0.##},{s.RopeMax:0.##},{(s.Droplets ? 1 : 0)},{s.Spread:0.##}]");
    }

    private static void ReceiveCumStyle(RemotePlayer remote, JsonElement d) {
        if(!d.TryGetProperty("cs", out var c) || c.ValueKind != JsonValueKind.Array || c.GetArrayLength() != 8) { remote.CumStyle = null; return; }
        var v = new float[8];
        for(var i = 0; i < 8; i++) if(!c[i].TryGetSingle(out v[i]) || !float.IsFinite(v[i])) { remote.CumStyle = null; return; }
        remote.CumStyle = new CumStyle(Math.Clamp(v[0], 0.4f, 2.5f), Math.Clamp(v[1], 0.25f, 3f), Math.Clamp(MathF.Min(v[2], v[3]), 0.1f, 1.5f), Math.Clamp(MathF.Max(v[2], v[3]), 0.1f, 1.5f),
            Math.Clamp(MathF.Min(v[4], v[5]), 0.3f, 2f), Math.Clamp(MathF.Max(v[4], v[5]), 0.3f, 2f), v[6] != 0, Math.Clamp(v[7], 0f, 1f));
    }
}
