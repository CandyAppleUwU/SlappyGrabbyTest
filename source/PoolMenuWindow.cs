using Dalamud.Interface;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>A pool table's settings: two or four, by the rules or not, how hard; and how you play yourself.</summary>
internal sealed class PoolMenuWindow(GameParts parts, PoolTables pool) : FitWindow(parts, "Pool###GrabbySlappyPool") {
    protected override void Body(float width) {
        if(pool.PoolItem(pool.Hud.poolSets) is not { } item || SelfActor() is not { } me || PoolTables.PoolOff(item.P, me.Position) > PoolTables.PoolJoins * 3) { pool.Hud.PoolSetsNoMore(); return; }
        pool.PoolMenu(item, width); Dalamud.Bindings.ImGui.ImGui.Spacing();
        if(Button("Done", FontAwesomeIcon.Check, width, Look.Teal)) pool.Hud.PoolSetsNoMore();
    }
}
