using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Text.Json;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>What pairs are told of somebody at a card table or a board: how far they've moved their seat, whether nothing of them's held.</summary>
internal readonly record struct TableSaid(SeatNudge By, bool Free) {
    // (centimetres, degrees)
    internal string Say() => !By.Any && !Free ? string.Empty : string.Create(CultureInfo.InvariantCulture, $",\"tsit\":[{By.Left * 100:0},{By.Up * 100:0},{By.Ahead * 100:0},{By.Turn * 180 / MathF.PI:0},{(Free ? 1 : 0)}]");
    internal static TableSaid? Hear(JsonElement d) {
        if(!d.Says("tsit", out var one) || one.ValueKind != JsonValueKind.Array || one.GetArrayLength() < 5) return null;
        float At(int i, float per) => one[i].NumSingle(out var v) ? v / per : 0;
        return new(new SeatNudge(At(0, 100), At(1, 100), At(2, 100), At(3, 180 / MathF.PI)).Fair(), At(4, 1) == 1);
    }
}

// How they sit there is CardBodies': on a stool as high as they need it, over the table as far as their hands go. What's here is what any other seat of ours can do besides (Seats): every way the game has of sitting, on the ground too, an emote
// over that or with all of them, and the seat itself moved.
/// <summary>Whoever sits at a card table or a board: their way of sitting, their emotes, where they've moved their seat to.</summary>
internal sealed class TableSits(GameParts parts, GameHub games) : Game(parts, games) {
    private sealed class One {
        internal Seats.Sitter Sit { get; } = new(string.Empty, 0);
        internal SeatNudge By { get; set; }
        internal bool Emotes { get; set; }
        internal bool Floor { get; set; } internal float Over { get; set; } = 1;   // (sat as on the ground; how far over to that, or back)
        internal RaceBone[] Now = [], To = [], Last = [], Mid = []; internal bool Lasted { get; set; }
    }
    private const float Turns = 2.8f, Follows = 6;         // (a second: from a chair's way to the ground's; the seat after where it's told to be)
    private const float Far = .20f, Into = .30f, Aside = .32f, Round = .6f;   // (metres, radians: moved off that far, there's no reaching the table from there)
    private readonly Dictionary<nint, One> all = ByAddress.Map<One>();
    internal bool Any => all.Count > 0;
    private string at = string.Empty; private SeatNudge mine; private bool legs, looks;

    internal SeatPoseMenu Menu { get; } = new();
    /// <summary>How far you've moved your seat.</summary>
    internal SeatNudge Nudge { get => mine; set => mine = value.Fair(); }
    /// <summary>An emote, or whatever goes on, has all of you.</summary>
    internal bool Legs { get => legs; set => legs = value; }
    /// <summary>You're sat at one.</summary>
    internal bool You => Games.Cards.cardSat && Games.Cards.cardMine.Length > 0 || Games.Boards.boardSat && Games.Boards.boardMine.Length > 0;

    /// <summary>Where somebody's seat has got to.</summary>
    internal SeatNudge Of(nint who) => all.TryGetValue(who, out var one) ? one.By : default;
    /// <summary>Their hands are theirs: in an emote, held by nothing, or too far off.</summary>
    internal bool Busy(nint who) => all.TryGetValue(who, out var one) && (one.Emotes || one.Sit.Loose || one.By.Ahead is < -Far or > Into || MathF.Abs(one.By.Left) > Aside || MathF.Abs(one.By.Turn) > Round);
    /// <summary>They sit as on the ground, up on their stool.</summary>
    internal bool Ground(nint who) => all.TryGetValue(who, out var one) && one.Floor;

    /// <summary>(The UI, every frame, for each of them) The game's own way of sitting, on their own body: here only.</summary>
    /// <param name="usual">That, if the game has none by the names we know.</param>
    /// <returns>What they're held in. 0: nothing.</returns>
    internal ushort Step(nint who, bool sits, bool cushion, float w, float dt, Func<bool, ushort> usual) {
        if(!all.TryGetValue(who, out var one)) { if(!sits) return 0; all[who] = one = new(); }
        var you = SelfActor()?.Address == who; if(you) Anew(); var said = you ? new(mine, legs) : Said(who); var s = one.Sit;
        var (plays, ground) = cushion ? (Games.Around.Poses.For(who, true), true) : Games.Around.Poses.On(who); if(plays == 0) plays = usual(ground);
        // (sat already, by themselves)
        if(s.Anim == 0 && SeatedByGame(who)) plays = 0;
        (s.Wants, s.W, s.Ground, s.Free) = (sits, w, ground, said.Free && sits); Games.Around.Seats.Moves(who, s, sits ? plays : (ushort)0); one.Emotes = s.Emotes && sits;
        var k = 1 - MathF.Exp(-Math.Clamp(dt, 0, .1f) * Follows); var by = one.By; var to = said.By;
        one.By = !sits || Near(by, to) ? sits ? to : by : new(by.Left + (to.Left - by.Left) * k, by.Up + (to.Up - by.Up) * k, by.Ahead + (to.Ahead - by.Ahead) * k, by.Turn + MathF.IEEERemainder(to.Turn - by.Turn, MathF.Tau) * k);
        var has = s.Anim; if(!sits && has == 0 && w <= 0) { all.Remove(who); Games.Around.Seats.Emotes.Forget(who); }
        return has;
    }
    private static bool Near(SeatNudge a, SeatNudge b) => MathF.Abs(a.Left - b.Left) + MathF.Abs(a.Up - b.Up) + MathF.Abs(a.Ahead - b.Ahead) + MathF.Abs(a.Turn - b.Turn) < .002f;
    /// <summary>(Once they've all been asked about) emotes are looked for as long as anybody sits.</summary>
    internal void Done() { if(all.Count > 0 || looks) Games.Around.Seats.Emotes.Step(); looks = all.Count > 0; }
    private TableSaid Said(nint who) { foreach(var pair in pairs.All) if(pair.Owner == who) return pair.Games.Around.Table ?? default; return default; }
    // (another seat: as it comes)
    private void Anew() { var now = Games.Cards.cardMine + Games.Boards.boardMine; if(now == at) return; (at, mine) = (now, default); }

    // ---- (the bone update)
    /// <summary>As the game has them: an emote over the way they sit. at, turn: their bones. Gives how they sit: as on the ground.</summary>
    internal bool Begins(nint who, Vector3[] at, Quaternion[] turn, int count, float dt) {
        if(!all.TryGetValue(who, out var one) || WholeBody.RestOf(who) is not { } rest || WholeBody.SitOf(who, rest) is not { Good: true } sit || rest.Rest.Length is var n && n > count) return false;
        if(one.Now.Length < n) (one.Now, one.To, one.Last, one.Mid, one.Lasted) = (new RaceBone[n], new RaceBone[n], new RaceBone[n], new RaceBone[n], false);
        for(var i = 0; i < n; i++) one.Now[i] = new(at[i], turn[i]);
        var s = one.Sit; s.Moves.Free.Sees(sit, one.Now, n, who, s.Loose, s.Stands, dt); s.Moves.Take(sit, one.Now, n, one.Emotes && !s.Loose, dt);
        for(var i = 0; i < n; i++) (at[i], turn[i]) = (one.Now[i].At, one.Now[i].Turn);
        if(one.Floor != s.Ground) { one.Floor = s.Ground; if(one.Lasted) { Array.Copy(one.Last, one.Mid, n); one.Over = 0; } }
        return one.Floor;
    }
    /// <summary>...and once they're on their seat: over from the way they sat before, or nothing of them held. seat: what's under them; faces: which way they look (their own room).</summary>
    internal void Ends(nint who, Vector3[] at, Quaternion[] turn, int count, Vector3 seat, float faces, float w, float dt) {
        if(!all.TryGetValue(who, out var one) || WholeBody.RestOf(who) is not { } rest || WholeBody.SitOf(who, rest) is not { Good: true } sit || rest.Rest.Length is var n && (n > count || one.To.Length < n)) return;
        for(var i = 0; i < n; i++) one.To[i] = new(at[i], turn[i]);
        if(one.Over < 1) {
            one.Over = MathF.Min(1, one.Over + dt * Turns); var k = one.Over * one.Over * (3 - 2 * one.Over);
            for(var i = 0; i < n; i++) if(sit.Own[i]) one.To[i] = new(Vector3.Lerp(one.Mid[i].At, one.To[i].At, k), RaceSeat.Mid(one.Mid[i].Turn, one.To[i].Turn, k));
        }
        var free = one.Sit.Moves.Free; if(free.Goes) {
            if(w < 1) Array.Copy(one.To, one.Now, n); free.Lays(sit, rest.Parents, sit.Own, one.To, seat, seat, faces);
            if(w < 1) for(var i = 0; i < n; i++) one.To[i] = new(Vector3.Lerp(one.Now[i].At, one.To[i].At, w), RaceSeat.Mid(one.Now[i].Turn, one.To[i].Turn, w));
        }
        Array.Copy(one.To, one.Last, n); one.Lasted = true;
        for(var i = 0; i < n; i++) if(sit.Own[i]) (at[i], turn[i]) = (one.To[i].At, one.To[i].Turn);
    }

    internal string Say() => You ? new TableSaid(mine, legs).Say() : string.Empty;
    internal void Off() { foreach(var (who, one) in all) { HeldLoop.Up(who, one.Sit.Anim); Games.Around.Seats.Emotes.Forget(who); } all.Clear(); (at, mine) = (string.Empty, default); }
}
