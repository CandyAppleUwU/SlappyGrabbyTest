using System;
using Dalamud.Bindings.ImGui;

namespace GrabbySlappy;

/// <summary>How a pool's set (Prop.Pose; its lights: Prop.Lit): its lights go slowly from one colour to the next, how deep it looks.</summary>
internal readonly record struct PoolLook(bool Changing, int Deep) {
    private static readonly string[] Names = ["As it is", "2 m", "3 m", "5 m"];
    private static readonly float[] Metres = [0, 2, 3, 5];

    internal static PoolLook Of(int pose) => new((pose & 1) != 0, Math.Clamp(pose >> 1, 0, 3));
    internal int Pose => (Changing ? 1 : 0) | Deep << 1;
    /// <summary>How far down its floor seems to be (metres). 0: where it is.</summary>
    internal float Looks => Metres[Deep];

    internal static void Menu(GameParts its, RpItem item, nint me) {
        var now = Of(item.P.Pose); var set = now;
        var on = item.P.Lit; if(ImGui.Checkbox("Lights in the water", ref on) && its.Owners.RpAdopt(item)) its.Props.Scene?.SetLit(me, item.P.Id, on);
        ImGui.BeginDisabled(!item.P.Lit); var changing = now.Changing; if(ImGui.Checkbox("They change colour", ref changing)) set = set with { Changing = changing }; ImGui.EndDisabled();
        ImGui.SetNextItemWidth(110 * UiScale); var deep = now.Deep; if(ImGui.Combo("Depth", ref deep, Names, Names.Length)) set = set with { Deep = deep };
        if(set != now) TubLook.Set(its, item, me, set.Pose);
    }
}
