using System;
using Ape;

namespace GrabbySlappy;

/// <summary>An upper body on its way from one lean to another, softly and no faster than somebody would.</summary>
internal class TrunkWay {
    private const float Speed = 60f;   // degrees a second
    private TrunkLean from, pace, began;   // where it set out; degrees a second it goes at, and set out at
    private bool look;   // once there, the arms not found before are looked for again

    public TrunkLean To { get; private set; }
    public TrunkLean Now { get; private set; }
    /// <summary>How much of the way it has gone, 1 once it's there.</summary>
    public float Share { get; private set; } = 1;
    public bool Returning => To == default && Now != default;

    public void Go(TrunkLean to, bool look) {
        if(!look && To == to) return;
        (began, from, To, Share, this.look) = (Share < 1 ? pace : default, Now, to, 0, look);
    }

    /// <summary>Upright at once, for a body that wasn't seen for a while.</summary>
    public void Upright() => (To, Now, Share, look) = (default, default, 1, false);

    /// <summary>On toward where it's going.</summary>
    public TrunkLean Step(float dt) {
        if(Share >= 1 || dt <= 0) return Now;
        dt = MathF.Min(dt, 0.1f);
        var takes = MathF.Max((To - from).Size, 10) / Speed;
        Share = MathF.Min(1, Share + dt / takes);
        // (sent elsewhere on its way: on from the speed it has)
        var next = Share >= 1 ? To : from + (To - from) * PlainMath.SmoothStep(Share) + began * (takes * Share * (1 - Share) * (1 - Share));
        pace = (next - Now) * (1 / dt);
        return Now = next;
    }

    /// <summary>It has got there, and arms are to be looked for again from there: once.</summary>
    public bool LooksAgain() {
        if(Share < 1 || !look) return false;
        look = false;
        return true;
    }
}
