using System;
using CharacterBase = FFXIVClientStructs.FFXIV.Client.Graphics.Scene.CharacterBase;
using GameObjectStruct = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;
using Skeleton = FFXIVClientStructs.FFXIV.Client.Graphics.Render.Skeleton;

namespace GrabbySlappy;

// The game goes through every skeleton there is each frame - everyone's body, clothes, weapons, mounts, and each loose model of ours - and has a
// list for them with 2048 places. One more, and it crashes (seen at 2051, 25 December 2026). So they're counted, and none of ours is made once
// there's hardly any room left: what the zone itself brings comes first.
public sealed partial class Plugin {
    internal const int SkeletonPlaces = 2048;
    private const int SkeletonsFull = 1900, SkeletonsShed = 1985;   // (no more of ours from here on; from here on some of the test props go)
    private int skeletonsNow, skeletonsOurs; private long skeletonsAt;

    /// <summary>(The game's tick) how many there are: gone along the list they're in, from your own. Stopped a little past what fits.</summary>
    private unsafe void CountSkeletons() {
        var now = Environment.TickCount64;
        if(now - skeletonsAt < (skeletonsNow > 1200 || rpTestN > 0 ? 0 : 500)) return;
        skeletonsAt = now;
        // (ours are known in any case, each has one: never fewer than those and a few people)
        var ours = 0; lock(looseLock) foreach(var one in loose.Values) { if(one.Now != null) ours++; if(one.Before != null) ours++; }
        (skeletonsNow, skeletonsOurs) = (Math.Max(ours + 60, SkeletonsListed()), ours);
    }
    private unsafe int SkeletonsListed() {
        if(Objects.LocalPlayer is not { } me || ((GameObjectStruct*)me.Address)->DrawObject is var draw && (draw == null || draw->Object.GetObjectType() != FFXIVClientStructs.FFXIV.Client.Graphics.Scene.ObjectType.CharacterBase)) return 0;
        var mine = ((CharacterBase*)draw)->Skeleton; if(mine == null) return 0;
        // (what's in it is told by its kind: anything else is the list's end)
        var kind = (nint)mine->VirtualTable; var n = 1; const int most = SkeletonPlaces + 64;
        for(var s = mine->LinkedListNext; s != null && s != mine && (nint)s->VirtualTable == kind && n < most; s = s->LinkedListNext) n++;
        var last = n;
        for(var s = mine->LinkedListPrevious; s != null && s != mine && (nint)s->VirtualTable == kind && n < most; s = s->LinkedListPrevious) n++;
        return mine->LinkedListPrevious != null && Ring(mine, kind, most) ? last : n;
        static bool Ring(Skeleton* mine, nint kind, int most) { var k = 0; for(var s = mine->LinkedListNext; s != null && (nint)s->VirtualTable == kind && k < most; s = s->LinkedListNext, k++) if(s == mine) return true; return false; }
    }
    /// <summary>As the game had it last (minus: not just now), to compare.</summary>
    private static unsafe int SkeletonsSorted() { try { var n = Skeleton.SortedSkeletonCount(); return n == null ? -2 : *n; } catch(Exception) { return -3; } }

    /// <summary>Whether there's room for that many more, those still loading counted in.</summary>
    internal static bool SkeletonRoom(int there, int coming) => there + coming < SkeletonsFull;
}
