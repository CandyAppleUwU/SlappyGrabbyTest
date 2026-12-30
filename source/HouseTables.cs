using System;
using System.Collections.Generic;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.LayoutEngine;
using FFXIVClientStructs.FFXIV.Client.LayoutEngine.Group;
using FFXIVClientStructs.FFXIV.Client.LayoutEngine.Layer;

namespace GrabbySlappy;

/// <summary>The billiard tables among a house's furniture, by their place in the house's own list: where they stand, and whether they're drawn.</summary>
// (looked up in that list each time, nothing of the game's is kept: somebody may move their furniture about, or take it away)
internal static unsafe class HouseTables {
    /// <summary>One of them. Yaw: which way its length lies.</summary>
    internal readonly record struct Table(int Place, Vector3 At, float Yaw);

    private static Span<FFXIVClientStructs.Interop.Pointer<GameObject>> Furniture() {
        Presence.OnThread("the house's furniture");
        // (not known in this version of the game: none are found)
        if(HousingManager.Addresses.Instance.Value == 0) return default;
        var house = HousingManager.Instance();
        return house == null || house->IndoorTerritory == null || (nint)house->CurrentTerritory != (nint)house->IndoorTerritory ? default : house->IndoorTerritory->FurnitureManager.ObjectManager.ObjectArray.Objects;
    }

    /// <summary>Its model, if that one's a billiard table and it's there.</summary>
    private static FFXIVClientStructs.FFXIV.Client.Graphics.Scene.BgObject* Model(GameObject* one) {
        if(one == null || one->SharedGroupLayoutInstance == null) return null;
        var group = one->SharedGroupLayoutInstance;
        if(!group->GetPrimaryPath().AsSpan().StartsWith("bgcommon/hou/indoor/general/1426/"u8)) return null;
        foreach(var node in group->Instances.Instances) {
            if(node.Value == null || node.Value->Instance == null || node.Value->Instance->Id.Type != InstanceType.BgPart) continue;
            if(((BgPartsLayoutInstance*)node.Value->Instance)->GraphicsObject is var model && model != null) return model;
        }
        return null;
    }

    internal static void Look(List<Table> into) {
        into.Clear();
        var all = Furniture();
        for(var i = 0; i < all.Length; i++) {
            var model = Model(all[i].Value);
            if(model == null) continue;
            var along = Vector3.Transform(Vector3.UnitX, model->Rotation);
            var at = (Vector3)model->Position;
            if(float.IsFinite(at.LengthSquared() + along.LengthSquared())) into.Add(new(i, at, MathF.Atan2(-along.Z, along.X)));
        }
    }

    internal static void Show(int place, bool on) {
        var all = Furniture();
        var model = place < all.Length ? Model(all[place].Value) : null;
        if(model != null && model->IsVisible != on) model->IsVisible = on;
    }
}
