using Dalamud.Bindings.ImGui;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>Whose lap there is to sit on, one after another: somebody on a place of their own, and no Lalafell in it.</summary>
internal sealed class SeatLaps(Seats seats) {
    /// <summary>Where there's room to: in a tub, in a sauna.</summary>
    internal static bool On(Prop p) => p.Rig.Wet > 0 || p.Rig.Kind == "sauna";
    /// <summary>(In the menu of what's sat on) each of them.</summary>
    internal void Menu(RpItem item) { if(On(item.P)) for(var i = 0; i < Seats.Places(item.P).Length; i++) if(Has(item, i, out var whose) && ImGui.Selectable($"Sit on {seats.NameOf(whose)}'s lap##{i}")) seats.Click(item, i); }
    /// <summary>There's one where you're sat.</summary>
    internal bool Any { get { if(seats.Find(seats.Mine) is { } item && On(item.P)) for(var i = 0; i < Seats.Places(item.P).Length; i++) if(Has(item, i, out _)) return true; return false; } }
    /// <summary>Over onto the next.</summary>
    internal void Next() { if(seats.Find(seats.Mine) is not { } item) return; var n = Seats.Places(item.P).Length; for(var i = 1; i <= n; i++) if(Has(item, (seats.Place + i) % n, out _)) { seats.OnLap((seats.Place + i) % n); return; } }
    private bool Has(RpItem item, int seat, out nint whose) => (whose = seats.At(Game.PoolKey(item), seat)) != 0 && SelfActor() is { } me && whose != me.Address && !LalaOnly(whose) && !LalaOnly(me.Address);
}
