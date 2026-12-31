using Dalamud.Bindings.ImGui;

namespace GrabbySlappy;

/// <summary>What there's to set on a pool: its lights (Prop.Lit).</summary>
internal static class PoolLook {
    internal static void Menu(GameParts its, RpItem item, nint me) { var on = item.P.Lit; if(ImGui.Checkbox("Lights in the water", ref on) && its.Owners.RpAdopt(item)) its.Props.Scene?.SetLit(me, item.P.Id, on); }
}
