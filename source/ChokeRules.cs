using System;
using System.Collections.Generic;

namespace GrabbySlappy;

/// <summary>Whose hand may squeeze your throat: those you've ticked, and whoever you've said yes to for this once.</summary>
internal sealed class ChokeRules(PairList pairList) {
    private const double NoFor = 20, OnceFor = 3;   // (seconds: a no lasts, a once outlasts the hand)

    private readonly Dictionary<string, double> once = new();   // (when they last squeezed)
    private readonly Dictionary<string, double> denied = new();
    private static double Now => clock.Elapsed.TotalSeconds;

    // (no default for everybody: a throat is given to one at a time. Nor does another yes cover it, DPS neither)
    private bool Ticked(string uid) => pairList.Chosen(uid, static p => p.ChokeOk, static a => a.ChokeOk, false);

    internal bool ToldNo(string uid) => denied.TryGetValue(uid, out var until) && until > Now;
    internal bool Accepted(string uid) => !PassedOut.Me && !ToldNo(uid) && (once.ContainsKey(uid) || Ticked(uid));

    internal void Once(string uid) => once[uid] = Now;
    internal void Deny(string uid) {
        once.Remove(uid);
        denied[uid] = Now + NoFor;
    }

    /// <summary>(Every frame) whether they squeeze: a once is over when they haven't for a moment.</summary>
    internal void Note(string uid, bool squeezes) {
        if(!once.TryGetValue(uid, out var at)) return;
        if(squeezes) once[uid] = Now;
        else if(Now - at > OnceFor) once.Remove(uid);
    }

    internal void Unticked(string uid) => once.Remove(uid);
    internal void EndOnce() => once.Clear();
    internal void Forget() { once.Clear(); denied.Clear(); }
}
