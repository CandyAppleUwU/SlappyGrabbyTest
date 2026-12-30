using System;

namespace GrabbySlappy;

/// <summary>What you've picked before its files were here: taken once they are, if you still want it.</summary>
/// <param name="held">What that hand of yours has: its number, 0 nothing.</param>
internal sealed class PropWishes(PropPack pack, PropDoings doings, Func<int, long> held) {
    /// <summary>In no hand: put up where it's to stand.</summary>
    internal const int Ground = 2;
    private const double Patience = 180;                           // (s: longer, and it'd come out of nowhere)
    private sealed record Wish(string Type, long Had, Action Take, double Till);
    private readonly Wish?[] wishes = new Wish?[Ground + 1];

    internal PropPack Pack => pack;
    /// <summary>The one you've been waiting for longest. Null: none.</summary>
    internal string? First { get; private set; }

    /// <summary>You have something in a hand already.</summary>
    internal bool Holding => held(0) != 0 || held(1) != 0;

    /// <summary>It's been picked, and is on its way.</summary>
    internal bool Wants(string type) { foreach(var wish in wishes) if(wish?.Type == type) return true; return false; }

    /// <summary>True: its files aren't here. They come before all others now, and it's taken then. (Whatever that hand was to have before: not any more.)</summary>
    /// <param name="hand">0 left, 1 right, or Ground.</param>
    internal bool Later(int hand, string type, Action take) {
        wishes[hand] = null;
        if(pack.Here(type)) return false;
        pack.Want(type, PropFetch.For.You);
        wishes[hand] = new(type, Held(hand), take, clock.Elapsed.TotalSeconds + Patience);
        doings.Say("Downloading it. One moment.");
        return true;
    }

    /// <summary>(The UI, every frame.)</summary>
    internal void Step() {
        First = null;
        if(BetweenAreas) return;
        var now = clock.Elapsed.TotalSeconds;
        for(var hand = 0; hand < wishes.Length; hand++) {
            if(wishes[hand] is not { } wish) continue;
            // (something else in that hand by now: that's what's wanted)
            if(now > wish.Till || Held(hand) != wish.Had) { wishes[hand] = null; continue; }
            if(!pack.Here(wish.Type)) { First ??= wish.Type; continue; }
            wishes[hand] = null;
            doings.Say(string.Empty);
            wish.Take();
        }
    }

    private long Held(int hand) => hand == Ground ? 0 : held(hand);
}
