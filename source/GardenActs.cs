using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;

namespace GrabbySlappy;

/// <summary>What somebody does to something that stands about, for everybody to see. (Sent as a number: only new ones at the end)</summary>
internal enum GardenAct { Log, Ladle }
/// <summary>What a pair did last, how many times something's been done.</summary>
internal readonly record struct ActSaid(string Key, int Count, GardenAct Act);

/// <summary>A log thrown on a fire, water poured on hot stones: done here at once, and on every pair's screen as they hear of it.</summary>
internal sealed class GardenActs(GameParts parts, GameHub games) : Game(parts, games) {
    private ActSaid mine = new(string.Empty, 0, default); private double at = -99, due = -1; private long dueOn;
    private readonly Dictionary<string, int> heard = new();

    internal void Do(RpItem item, GardenAct act) {
        if(SelfActor() is not { } me || RpClock - at < .5) return;
        // (from where they sit the ladle's out of reach: over to it first)
        if(act == GardenAct.Ladle && Saunas.LadleAt(item) is { } ladle) { if(Games.Around.Seats.Nearer(item, ladle)) { (due, dueOn, at) = (RpClock + 1.0, item.P.Id, RpClock); return; } if(!Games.Around.Seats.By(item, ladle, .62f)) { rpSaid = "Whoever sits by the bucket has to do that."; return; } }
        (mine, at) = (new(PoolKey(item), mine.Count % 900 + 1, act), RpClock); Does(item, me.Address, act);
    }
    private void Does(RpItem item, nint who, GardenAct act) {
        switch(act) { case GardenAct.Log when item.P.Rig.Kind == "campfire": Games.Around.Campfires.Log(item, who); break; case GardenAct.Ladle when item.P.Rig.Kind == "sauna": Games.Around.Saunas.Ladles(item, who); break; }
    }
    /// <summary>(The UI, every frame) what pairs have done since.</summary>
    internal void Step() {
        if(due > 0 && RpClock > due) { due = -1; if(props.Find(dueOn, out var on) && Games.Around.Seats.Mine == PoolKey(on)) Do(on, GardenAct.Ladle); }
        foreach(var pair in pairs.All) if(pair.Games.Around.Act is { } said) {
            var first = !heard.TryGetValue(pair.Uid, out var had); heard[pair.Uid] = said.Count; if(!first && had == said.Count || pair.Owner == 0) continue;   // (it's only said for a few seconds: whatever's heard is new)
            foreach(var item in props.All) if(!item.Going && PoolKey(item) == said.Key) { Does(item, pair.Owner, said.Act); break; }
        }
    }
    internal string Say() => RpClock - at < 8 && mine.Key.Length > 0 && mine.Key[0] != '#' ? string.Create(CultureInfo.InvariantCulture, $",\"gact\":[\"{mine.Key}\",{mine.Count},{(int)mine.Act}]") : string.Empty;
    internal static ActSaid? Hear(JsonElement d) =>
        d.TryGetProperty("gact", out var one) && one.ValueKind == JsonValueKind.Array && one.GetArrayLength() >= 3 && one[0].ValueKind == JsonValueKind.String && one[0].GetString() is { Length: > 0 and < 24 } key && one[1].NumInt32(out var count) && count is > 0 and < 1000 && one[2].NumInt32(out var act) && act is >= 0 and <= (int)GardenAct.Ladle ? new(key, count, (GardenAct)act) : null;
    internal void Off() { heard.Clear(); mine = new(string.Empty, 0, default); }
}
