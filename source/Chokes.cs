using System;
using System.Text;

namespace GrabbySlappy;

/// <summary>Hands that squeeze the throat they rest on: yours on others, pairs' on you, and what's told about it.</summary>
/// <param name="localOne">Only on your screen (an actor of yours, the test copy): nobody to ask.</param>
internal sealed class Chokes(Holds holds, Pairs pairs, PairRoster roster, Consents consents, Breath breath, Func<nint, bool> localOne) {
    private const float Eases = 7;                               // (a second: how quickly the fingers follow)
    private string asking = string.Empty;

    /// <summary>What you have by the throat, for the dial. Null: nobody, or only a hand resting there that has never squeezed.</summary>
    internal readonly record struct Held(HandHold Hand, float Breath, bool Waits, bool Refused);

    /// <summary>Somebody squeezes your throat now, and you've said yes.</summary>
    internal bool OnYou { get; private set; }
    internal float Left => breath.Left;

    /// <summary>(The UI, every frame, after the hands' consent.)</summary>
    internal void Update() {
        var me = Objects.LocalPlayer?.Address ?? 0;
        var dt = Math.Clamp(lastDt, 0, .1f);
        foreach(var hand in holds.Own) {
            if(hand == null) continue;
            // (out, or they've said no: over, and not on again by itself as they wake or the no runs out)
            // (the 18+ options out of sight: none is begun. One that they've said yes to goes on)
            if(consents.DeclinesChoke && hand.Wrap.SqueezeShown <= 0 || !hand.OnThroat || !Has(hand.Actor) || PassedOut.Is(hand.Actor) || pairs.For(hand.Actor)?.Consent.Choke.Refuses(roster.Uid) == true) hand.Wrap.Squeeze = 0;
            Ease(hand, hand.Wrap.Squeeze > 0 && Takes(hand.Actor, roster.Uid) ? hand.Wrap.Squeeze : 0, dt);
        }
        var hardest = 0f;
        var wants = string.Empty;
        foreach(var remote in pairs.All) {
            var squeezes = false;
            for(var side = 0; side < 2; side++) {
                if(remote.Hands[side] is not { } hand) continue;
                var hard = remote.Grabs.Wanted[side] is { } said && hand.OnThroat && !LalaOnly(hand.Actor) && !DrawnLalafell(remote.Owner) ? said.Squeeze : 0;
                var taken = hard > 0 && (hand.Actor == me ? consents.Choke.Accepted(remote.Uid) : Takes(hand.Actor, remote.Uid));
                Ease(hand, taken ? hard : 0, dt);
                if(hard <= 0 || hand.Actor != me) continue;
                squeezes = true;
                if(taken) hardest = MathF.Max(hardest, hard);
            }
            consents.Choke.Note(remote.Uid, squeezes);
            if(squeezes && !consents.Choke.Accepted(remote.Uid) && !consents.Choke.ToldNo(remote.Uid) && (wants.Length == 0 || remote.Uid == asking)) wants = remote.Uid;
            remote.Consent.Choke.Step(dt);
        }
        if(Client.IsGPosing) hardest = 0;   // (a picture's being made: time stands still for it)
        OnYou = hardest > 0;
        breath.Step(dt, hardest);
        Ask(wants);
    }

    private static void Ease(HandHold hand, float to, float dt) => hand.Wrap.SqueezeShown += Math.Clamp(to - hand.Wrap.SqueezeShown, -dt * Eases, dt * Eases);

    /// <summary>Somebody whose throat a hand of yours may ask for: a pair, or only on your screen. Not your own.</summary>
    private bool Has(nint who) => who != (Objects.LocalPlayer?.Address ?? 0) && !LalaOnly(who) && (localOne(who) || pairs.For(who) != null);

    /// <summary>Whether they've said yes to that one's hand. Of a stranger nothing's known: no.</summary>
    private bool Takes(nint who, string by) => localOne(who) || pairs.For(who) is { } remote && remote.Consent.Choke.Takes(by);

    private void Ask(string uid) {
        asking = uid;
        if(uid.Length == 0 || PassedOut.Me || !pairs.ByCode.TryGetValue(uid, out var remote) || remote.Owner == 0) return;
        if(consents.DeclinesChoke) { consents.DenyConsent(Consents.ConsentKind.Choke, uid); return; }
        var name = pairs.NameOf(remote.Owner);
        var answer = consents.ConsentPrompt("choke", remote, name, "wants to choke you (18+).");
        if(answer != Consents.ConsentChoice.Pending) consents.RecordConsent(Consents.ConsentKind.Choke, answer, uid, name);
    }

    /// <summary>Enough, says whoever's held: a no to every hand that squeezes now, ticked or not. The hands may stay where they are.</summary>
    internal void GetFree() {
        var me = Objects.LocalPlayer?.Address ?? 0;
        foreach(var remote in pairs.All)
            for(var side = 0; side < 2; side++)
                if(remote.Hands[side] is { } hand && hand.Actor == me && remote.Grabs.Wanted[side] is { Squeeze: > 0 }) consents.DenyConsent(Consents.ConsentKind.Choke, remote.Uid);
    }

    /// <summary>The hand of yours that's on a throat, squeezing first.</summary>
    internal Held? Yours() {
        HandHold? best = null;
        foreach(var hand in holds.Own) if(hand is { OnThroat: true } && Has(hand.Actor) && !PassedOut.Is(hand.Actor) && hand.Wrap.Squeeze >= (best?.Wrap.Squeeze ?? 0)) best = hand;
        if(best == null || consents.DeclinesChoke && best.Wrap.Squeeze <= 0) return null;
        var theirs = pairs.For(best.Actor);
        return new(best, theirs?.Consent.Choke.Breath ?? 1, best.Wrap.Squeeze > 0 && !Takes(best.Actor, roster.Uid), theirs?.Consent.Choke.Refuses(roster.Uid) == true);
    }

    /// <summary>(Off, logged out, unloading)</summary>
    internal void Clear() {
        breath.Clear();
        (OnYou, asking) = (false, string.Empty);
        consents.Choke.Forget();
    }

    // ---------------------------------------------------------------- pairs

    // ("chk": whose squeezing hand you take, "chn": whose you've just refused, "brt": how much breath you've left. Read in ChokeSaid.cs. How hard a hand squeezes
    // is said with the hand: "sq", HandsSync.cs. Not there: nobody's taken, nobody's refused, all of it)
    internal void State(StringBuilder text) {
        var yes = new StateList(text, "chk");
        var count = 0;
        foreach(var remote in pairs.All) if(count < ChokeSaid.Most && Asked(remote) && consents.Choke.Accepted(remote.Uid)) { yes.Name(remote.Uid); count++; }
        yes.End();
        var no = new StateList(text, "chn");
        count = 0;
        foreach(var remote in pairs.All) if(count < ChokeSaid.Most && consents.Choke.ToldNo(remote.Uid)) { no.Name(remote.Uid); count++; }
        no.End();
        if(breath.Left < .99f) text.Append(",\"brt\":").Number(MathF.Round(breath.Left * 20) / 20);
    }

    private static bool Asked(RemotePlayer remote) {
        var mine = Presence.MyIdent();
        foreach(var said in remote.Grabs.Wanted) if(said is { Squeeze: > 0 } && said.To == mine) return true;
        return false;
    }
}
