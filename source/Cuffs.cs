using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Text.Json;
using Dalamud.Bindings.ImGui;
using SlappyProps;

using static GrabbySlappy.AroundSaid;

namespace GrabbySlappy;

/// <summary>Handcuffs, on your own wrists: before you or behind your back, where you've set them. They take both hands. Only ever yours, put on by you.</summary>
internal sealed class Cuffs(GameParts parts, GameHub games) : Game(parts, games) {
    private readonly Dictionary<nint, (Worn How, long Item, double Since, int From)> on = ByAddress.Map<(Worn, long, double, int)>();   // (From: the hand that had them)
    /// <summary>The ones you've got on. Empty: none.</summary>
    internal string Mine { get; private set; } = string.Empty;
    internal bool Any => Mine.Length + on.Count > 0;
    private bool back;
    internal bool Behind => back;
    internal void Turn() => back = !back;

    private RpItem? Find(string key) { foreach(var item in props.All) if(!item.Going && item.P.Rig.Kind == "cuffs" && PoolKey(item) == key) return item; return null; }
    internal bool Has(nint who) => on.ContainsKey(who);
    /// <summary>Whose arms are to be looked at as they're drawn.</summary>
    internal void Measured(List<nint> all) { foreach(var who in on.Keys) if(!all.Contains(who) && Presence.Has(who)) all.Add(who); }
    private readonly Dictionary<nint, (Vector3 Left, Vector3 Right)> offs = ByAddress.Map<(Vector3, Vector3)>();
    /// <summary>How far that hand's drawn from where it's put, found out bit by bit: put so much to the other side it's where it should be.</summary>
    private Vector3 Off(nint who, int side) {
        var had = offs.GetValueOrDefault(who); var now = Wrists.Off(who, side); var t = 1 - MathF.Exp(-Math.Clamp(lastDt, 0, .1f) * 6);
        if(side == 0) had.Left = Vector3.Lerp(had.Left, now, t); else had.Right = Vector3.Lerp(had.Right, now, t); offs[who] = had; return side == 0 ? had.Left : had.Right;
    }

    /// <summary>The ones you've on, as they are: for their handle.</summary>
    internal RpItem? Yours => Mine.Length > 0 ? Find(Mine) : null;

    internal void PutOn(RpItem item, bool behind) {
        if(SelfActor() is not { } me || props.Scene is not { } scene) return; var key = PoolKey(item);
        if(Mine == key) { back = behind; return; }
        if(DrawnLalafell(me.Address)) { rpSaid = "Not for you."; return; }
        if(item.From.Length > 0 || Mine.Length > 0) return;
        // (both hands: what else is in them is put away)
        for(var side = 0; side < 2; side++) if(props.Has(me.Address, side) is { } other && other != item) { rpSaid = "Empty your hands first."; return; }
        scene.Put(item.P.Id, me.Position, 0); (Mine, back) = (key, behind); PlaySound("rp_cuffs_on", me.Position + Vector3.UnitY, .30f, 9, me.Address);
    }
    internal void TakeOff() {
        if(Find(Mine) is { } item && SelfActor() is { } me) { PlaySound("rp_cuffs_off", me.Position + Vector3.UnitY, .26f, 9, me.Address); props.Remove(item.P.Id); }
        // (at once: with nothing of these about any more nobody steps them, and the arms stayed where they were)
        if(SelfActor() is { } own) { on.Remove(own.Address); offs.Remove(own.Address); }
        Mine = string.Empty;
    }

    internal void Step() {
        var now = RpClock; if(SelfActor() is not { } me) { on.Clear(); Mine = string.Empty; return; }
        if(Mine.Length > 0 && (!config.Enabled || Find(Mine) == null)) Mine = string.Empty;
        using var lent = Spare.Set(out HashSet<nint> there);
        if(Mine.Length > 0) Is(me.Address, new(Mine, back, config.RpCuffUp, config.RpCuffOut, config.RpCuffApart));
        foreach(var pair in pairs.All) if(pair.Owner != 0 && pair.Games.Around.Cuffs is { } said) Is(pair.Owner, said);
        List<nint>? gone = null; foreach(var who in on.Keys) if(!there.Contains(who)) (gone ??= new()).Add(who); if(gone != null) foreach(var who in gone) on.Remove(who);
        if(Mine.Length > 0 && Find(Mine) is { } mine && Vector3.Distance(mine.P.PutAt, me.Position) > 11) props.Scene?.Put(mine.P.Id, me.Position, 0);
        void Is(nint who, in Worn how) { if(!ObjectAlive(who) || DrawnLalafell(who) || Find(how.Key) is not { P.Placed: true } item) return; there.Add(who); on[who] = (how, item.P.Id, on.TryGetValue(who, out var had) ? had.Since : now, had.From); }
    }

    // ---- the arms
    internal bool Holds(nint who) => on.ContainsKey(who);
    /// <summary>Somebody has these on: round their wrists, its parts where those are (Carried).</summary>
    internal bool Worn(RpItem item) { foreach(var o in on.Values) if(o.Item == item.P.Id) return true; return false; }
    internal LaidHand? Aim(nint who, int side, in RpArmView arm) {
        if(!on.TryGetValue(who, out var o) || LeanArm(who, side, arm) is not { } b) return null; var h = o.How; var way = side == 0 ? 1f : -1; var reach = arm.Length * arm.WorldScale; var k = reach / .47f;
        Vector3 W(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), b.Frame); var middle = b.Shoulder - W(way * .125f * k, 0, 0);
        // (the wrists: a hand's breadth apart, at the hips' height; behind, against the small of the back. The hands side by side, not through each other)
        var apart = (.064f + .050f * h.Apart) * k; var wrist = h.Back ? middle + W(way * apart, -.385f * k + .16f * h.Up * k, (-.135f - .10f * h.Out) * k) : middle + W(way * apart, -.360f * k + .22f * h.Up * k, (.185f + .14f * h.Out) * k);
        var fingers = Vector3.Normalize(h.Back ? W(-way * .22f, -.93f, -.22f) : W(-way * .06f, -.45f, .88f)); var palm = Vector3.Normalize(h.Back ? W(way * .10f, -.20f, -.97f) : W(-way * .93f, -.30f, -.16f)); palm = Vector3.Normalize(palm - fingers * Vector3.Dot(palm, fingers));
        // (behind them: round their hips, one side each. Straight there went through them)
        if(h.Back) {
            var goes = SmoothStep(Math.Clamp(((float)(RpClock - o.Since) - .30f) / .50f, 0, 1));
            if(goes < 1) { wrist = Vector3.Lerp(middle + W(way * .36f * k, -.33f * k, -.03f * k), wrist, goes); fingers = Vector3.Normalize(Vector3.Lerp(W(way * .10f, -.98f, .15f), fingers, goes)); palm = Vector3.Lerp(W(-way, 0, -.10f), palm, goes); palm = Vector3.Normalize(palm - fingers * Vector3.Dot(palm, fingers)); }
        }
        wrist -= Off(who, side);
        return Games.Cards.Bodies.CardAim(who, side, arm, new(wrist + fingers * (.075f * k), fingers, palm, Vector3.Normalize(h.Back ? W(way * .80f, -.30f, -.52f) : W(way * .74f, -.60f, -.30f)), CardBodies.CardShape.Rest, CardBodies.CardTouch.Palm, .35f, false));
    }

    /// <summary>A pair's, only just out of their hand: that they've put them on is told a moment later. Till then they stay where they were.</summary>
    private bool Waits(RpItem item) {
        if(item.From.Length == 0 || !item.P.Placed) { waits.Remove(item.P.Id); return false; } if(!item.Shown) return false;
        if(!waits.TryGetValue(item.P.Id, out var since)) waits[item.P.Id] = since = RpClock; if(RpClock - since > .4) return false;
        item.P.Grip = new(item.DrawnAt, item.DrawnTurn); item.Way.Finish(); return true;
    }
    private readonly Dictionary<long, double> waits = new();

    /// <summary>(The bone update, once the arms are where they are) round both wrists. False: nobody has these on.</summary>
    internal bool Carried(RpItem item) {
        if(item.P.Rig.Kind != "cuffs") return false; nint who = 0; foreach(var (one, o) in on) if(o.Item == item.P.Id) who = one; if(who == 0) return Waits(item);
        Span<Vector3> wrist = stackalloc Vector3[2], along = stackalloc Vector3[2]; if(!Wrists.Of(who, wrist, along, out var big)) return false;
        // (from the hand that has them round both, as that comes to the other)
        var mine = on[who]; if(mine.From == 0) on[who] = mine = mine with { From = Vector3.Distance(item.DrawnAt, wrist[0]) < Vector3.Distance(item.DrawnAt, wrist[1]) ? 1 : 2 };
        var round = SmoothStep(Math.Clamp((float)(RpClock - mine.Since - (mine.How.Back ? .58 : .12)) / .42f, 0, 1)); var had = wrist[mine.From - 1] + along[mine.From - 1] * (.085f * big); item.Way.Finish();
        var p = item.P; p.Size = MathF.Max(.3f, big); var middle = (wrist[0] + wrist[1]) / 2; p.Grip = new(middle, Quaternion.Identity);
        var parts = item.DrinkParts?.Length == 16 ? item.DrinkParts : item.DrinkParts = new Part[16]; for(var i = 0; i < 16; i++) parts[i] = Part.Identity; var r = p.Rig; var anchor = r.Anchor; Vector3 In(Vector3 world) => anchor + (world - middle) / p.Size;
        Span<Vector3> locks = stackalloc Vector3[2];
        for(var s = 0; s < 2; s++) {
            // (as they're made the first is at -x with its lock toward +x, the second the other way round)
            var other = wrist[1 - s] - wrist[s]; var to = SafeNormal(other - along[s] * Vector3.Dot(other, along[s]), Vector3.UnitX); var rest = new Vector3(r.Hoops[s][0], r.Hoops[s][1], r.Hoops[s][2]); var faces = s == 0 ? 1f : -1;
            var z = along[s]; var x = to * faces; var y = Vector3.Cross(z, x); var q = Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1)));
            // (it hangs a little to the lower side of the wrist)
            var centre = Vector3.Lerp(had - Vector3.UnitY * ((.03f + .05f * s) * p.Size), wrist[s] - Vector3.UnitY * (.004f * p.Size), round); var part = Part.Map(rest, In(centre), q, Vector3.One); parts[1 + 2 * s] = parts[2 + 2 * s] = part; locks[s] = centre + to * ((r.Ring[0] + .012f) * p.Size);
        }
        // the chain: from lock to lock, down in the middle by as much as it's too long
        int first = (int)r.Links[2], links = (int)r.Links[1]; var long_ = r.Links[0] * p.Size; var span = Vector3.Distance(locks[0], locks[1]); var sag = MathF.Sqrt(MathF.Max(0, long_ * long_ - span * span)) * .42f;
        for(var i = 0; i < links; i++) {
            var u = (i + .5f) / links; var at = Vector3.Lerp(locks[0], locks[1], u) - Vector3.UnitY * (sag * 4 * u * (1 - u)); var d = locks[1] - locks[0] - Vector3.UnitY * (sag * 4 * (1 - 2 * u)); var rest = new Vector3(-r.Links[0] / 2 + r.Links[0] * u, 0, 0);
            // (arms that are held further apart than it's long: its links drawn out a little, not each by itself in the air)
            parts[first + i] = Part.Map(rest, In(at), FromTo(Vector3.UnitX, SafeNormal(d, Vector3.UnitX)), new(Math.Clamp(span / MathF.Max(long_, .001f), 1, 1.8f), 1, 1));
        }
        return true;
    }

    internal void Menu(RpItem item) {
        if(Mine != PoolKey(item)) { if(item.From.Length == 0) { if(ImGui.Selectable("Hands in front")) PutOn(item, false); if(ImGui.Selectable("Hands behind")) PutOn(item, true); } return; }
        if(ImGui.Selectable("Take them off")) { TakeOff(); return; }
        if(ImGui.Selectable(back ? "Hands in front" : "Hands behind")) back = !back;
        ImGui.SetNextItemWidth(150); var changed = false; float up = config.RpCuffUp, out_ = config.RpCuffOut, apart = config.RpCuffApart;
        changed |= ImGui.SliderFloat("Higher", ref up, -1, 1, "%.2f"); ImGui.SetNextItemWidth(150); changed |= ImGui.SliderFloat("Further out", ref out_, -1, 1, "%.2f"); ImGui.SetNextItemWidth(150); changed |= ImGui.SliderFloat("Apart", ref apart, 0, 1, "%.2f");
        if(changed) (config.RpCuffUp, config.RpCuffOut, config.RpCuffApart) = (Math.Clamp(up, -1, 1), Math.Clamp(out_, -1, 1), Math.Clamp(apart, 0, 1)); if(ImGui.IsItemDeactivatedAfterEdit() || changed && !ImGui.IsMouseDown(ImGuiMouseButton.Left)) Save();
    }

    internal string Say() => Mine.Length > 0 && Mine[0] != '#' ? string.Create(CultureInfo.InvariantCulture, $",\"cuff\":[\"{Mine}\",{(back ? 1 : 0)},{config.RpCuffUp:0.00},{config.RpCuffOut:0.00},{config.RpCuffApart:0.00}]") : string.Empty;
    internal static Worn? Hear(JsonElement d) {
        if(!d.TryGetProperty("cuff", out var one) || one.ValueKind != JsonValueKind.Array || one.GetArrayLength() < 5 || one[0].ValueKind != JsonValueKind.String || one[0].GetString() is not { Length: > 0 and < 24 } key || !one[1].NumInt32(out var behind) || !one[2].NumSingle(out var up) || !one[3].NumSingle(out var out_) || !one[4].NumSingle(out var apart)) return null;
        return float.IsFinite(up + out_ + apart) ? new(key, behind == 1, Math.Clamp(up, -1, 1), Math.Clamp(out_, -1, 1), Math.Clamp(apart, 0, 1)) : null;
    }
    internal void Off() { on.Clear(); waits.Clear(); Mine = string.Empty; }
}
/// <summary>What the props ask of handcuffs.</summary>
internal sealed class CuffProps(GameHub Games) : TableGame {
    private Cuffs Cuffs => Games.Around.Cuffs;
    internal override bool Has(string kind) => kind == "cuffs";
    internal override bool Stirs(RpItem item) => Cuffs.Mine.Length > 0 || Games.Around.AnyCuffs;
    internal override bool Played(RpItem item) => false;
    internal override bool MineIs(RpItem item) => Cuffs.Mine.Length > 0 && Cuffs.Mine == Game.PoolKey(item);
    internal override SlappyProps.Part[]? Parts(RpItem item) => Cuffs.Worn(item) ? item.DrinkParts : null;
    internal override (string Name, Action Does)? First(RpItem item, int free) => Cuffs.Mine == Game.PoolKey(item) ? ("Take them off", Cuffs.TakeOff) : null;
    internal override void Menu(RpItem item, nint me) => Cuffs.Menu(item);
    internal override bool Holds(nint who, int side) => Cuffs.Holds(who);
    internal override bool Aim(nint who, int side, in RpArmView arm, out LaidHand? to) { to = Cuffs.Aim(who, side, arm); return true; }
}

/// <summary>What the props ask of a candle, a plate, a tray: what a click on one that stands there does.</summary>
internal sealed class WareProps(GameParts its, GameHub Games) : TableGame {
    internal override bool Has(string kind) => kind is "candle" or "tray" or "dish" or "backdrop";
    internal override bool Several => true;
    /// <summary>(What's put up, not held: its colours are in its menu)</summary>
    internal override (string[] Poses, string[] Tips, string[] Dyes, (string Name, string Dyes)[] Sets)? Words(string type) => type == "rp_greenscreen" && PartyDyes.Words(type) is { } w ? ([], [], w.Parts, w.Sets) : null;
    internal override (string Name, Action Does)? First(RpItem item, int free) {
        var p = item.P; var doings = its.Doings;
        if(p.Rig.Kind == "candle") return p.Lit ? ("Blow it out", () => Out(item)) : SelfActor() is { } me && doings.RpHeldAs(me.Address, q => q.Rig.Kind == "lighter", out var flame) ? ("Light it", () => doings.RpDo(flame, Use.Kindle, p.Id)) : free >= 0 ? ("Light it", () => doings.RpKindle(item, free)) : null;
        if(p.Rig.Kind == "dish") return SceneDishes.Eaten(p) && free >= 0 ? ("Eat it", () => doings.Dining.Dine(item)) : null;
        return null;
    }
    internal override void Menu(RpItem item, nint me) { if(item.P.Rig.Kind == "candle" && ImGui.Selectable(item.P.Lit ? "Blow it out" : "Light it by itself")) { if(item.P.Lit) Out(item); else if(its.Owners.RpAdopt(item)) its.Props.Scene?.SetLit(me, item.P.Id, true); } if(item.P.Rig.Kind == "dish" && item.P.Fill < 1 && ImGui.Selectable("Another one") && its.Owners.RpAdopt(item)) its.Props.Scene?.Refill(item.P.Id); }
    private void Out(RpItem item) { if(SelfActor() is not { } me || !its.Owners.RpAdopt(item)) return; its.Props.Scene?.SetLit(me.Address, item.P.Id, false); its.Sounds.Play("rp_candle_out", item.DrawnAt, .22f, far: 7, source: me.Address); _ = Games; }
}
