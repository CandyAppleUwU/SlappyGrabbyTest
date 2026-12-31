using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>How a tub's set (Prop.Pose): a table in the middle, or none.</summary>
internal readonly record struct TubLook(bool Table) {
    internal static TubLook Of(int pose) => new((pose & 1) != 0);
    internal int Pose => Table ? 1 : 0;

    /// <summary>In the menu of yours.</summary>
    internal static void Menu(GameParts its, RpItem item, nint me) {
        var now = Of(item.P.Pose); var set = now;
        if(TubShape.Of(item.P.Rig).Bench > .1f) {
            var table = now.Table; if(ImGui.Checkbox("Table in the middle", ref table)) set = set with { Table = table };
        }
        if(set != now) Set(its, item, me, set.Pose);
    }
    /// <summary>Set so, and the next one's the same.</summary>
    internal static void Set(GameParts its, RpItem item, nint me, int pose) { if(!its.Owners.RpAdopt(item)) return; its.Props.Scene?.SetPose(me, item.P.Id, pose); (its.Config.RpPoses ??= new())[item.P.Type] = pose; its.Save(); }
}
