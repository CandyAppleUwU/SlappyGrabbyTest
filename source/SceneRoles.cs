using System;
using System.Collections.Generic;

namespace GrabbySlappy;

/// <summary>Who gives and who receives in the actors' table: what each had last, else guessed off their body.</summary>
internal sealed class SceneRoles(Settings config, ActorSettings actorSettings, PresetKeys keys, PenisModes penisModes,
    IReadOnlyList<ActorOne> ownActors, Action save) {
    internal enum Part { None, Giver, Receiver, Both }

    // (how a part was come by: a guess makes way for what someone had last, and both for what's picked by hand)
    private enum By { Guess, Memory, Hand }
    private (nint Who, By By) giver, receiver;
    private readonly HashSet<nint> settled = ByAddress.Set();   // (had their turn: not dealt again while they're in the table)
    private int gpose;   // (which GPose these were dealt in)

    internal nint Giver => giver.Who;
    internal nint Receiver => receiver.Who;

    internal Part Of(nint actor) => giver.Who == actor ? receiver.Who == actor ? Part.Both : Part.Giver : receiver.Who == actor ? Part.Receiver : Part.None;

    /// <summary>(Every time the table's drawn) those gone let go of, and those new to it given their part.</summary>
    internal void Update(List<(nint Address, string Name)> rows) {
        // (a new GPose's actors are new ones, at whatever addresses: all dealt afresh)
        if(gpose != actorSettings.Gposes) {
            (gpose, giver, receiver) = (actorSettings.Gposes, default, default);
            settled.Clear();
        }
        bool Here(nint actor) => rows.Exists(row => row.Address == actor);
        if(!Here(giver.Who)) giver = default;
        if(!Here(receiver.Who)) receiver = default;
        settled.RemoveWhere(actor => !Here(actor));
        foreach(var (actor, _) in rows) {
            if(settled.Contains(actor)) continue;
            if(Remembered(actor) is { } had) Deal(actor, had, By.Memory);
            else if(Dressed(actor) && penisModes.HasPenisOnceRead(actor) is { } has) Deal(actor, has ? Part.Giver : Part.Receiver, By.Guess);
        }
        if(rows.Count < 2 && receiver.Who == giver.Who) receiver = default;   // (alone, no one's both)
    }

    /// <summary>A part picked by hand: theirs now, whoever had it, and remembered.</summary>
    internal void Pick(nint actor, Part part) {
        var (gave, received) = (giver.Who, receiver.Who);
        if(giver.Who == actor) giver = default;
        if(receiver.Who == actor) receiver = default;
        if(part is Part.Giver or Part.Both) giver = (actor, By.Hand);
        if(part is Part.Receiver or Part.Both) receiver = (actor, By.Hand);
        settled.Add(actor);
        Remember(actor);
        if(gave != actor && gave != giver.Who) Lost(gave);
        if(received != actor && received != receiver.Who) Lost(received);
        save();
    }

    // (taken off them: what they had last is what's left to them. Nothing: forgotten, not kept as "had it" - they'd be
    // given it back over whoever was picked for it since)
    private void Lost(nint actor) {
        if(actor == 0) return;
        if(Of(actor) == Part.None) config.SceneRoleByActor.Remove(KeyOf(actor)); else Remember(actor);
    }

    /// <summary>A scene's been made with the two: what they have now is what they had last, guessed or not.</summary>
    internal void Used() {
        Remember(giver.Who);
        Remember(receiver.Who);
        save();
    }

    // (a part that's taken stays with its holder, unless this one comes by it more surely)
    private void Deal(nint actor, Part part, By by) {
        settled.Add(actor);
        if(part is Part.Giver or Part.Both && (giver.Who == 0 || giver.By < by)) giver = (actor, by);
        if(part is Part.Receiver or Part.Both && (receiver.Who == 0 || receiver.By < by)) receiver = (actor, by);
    }

    // (by who they are, as presets are - yours by your character's name, in GPose too)
    private string KeyOf(nint actor) => actor == actorSettings.You ? keys.Self() : keys.Of(actor);

    private Part? Remembered(nint actor) =>
        config.SceneRoleByActor.TryGetValue(KeyOf(actor), out var word) && Enum.TryParse<Part>(word, out var part) ? part : null;

    private void Remember(nint actor) {
        var key = KeyOf(actor);
        if(key.Length > 0 && !PresetKeys.Passing(key)) config.SceneRoleByActor[key] = Of(actor).ToString();
    }

    // (one of yours just made is still a copy of you: its body's looked at once its own look has been on a moment)
    private bool Dressed(nint actor) {
        foreach(var own in ownActors)
            if(own.Address == actor) return own.Look is not { } look || look.Stage >= 3 && look.Checks > 0;
        return true;
    }
}
