using System;
using System.Collections.Generic;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Client.Graphics.Scene;
using FFXIVClientStructs.Havok.Animation.Rig;
using FFXIVClientStructs.Havok.Common.Base.Math.QsTransform;
using GameCharacter = FFXIVClientStructs.FFXIV.Client.Game.Character.Character;

namespace GrabbySlappy;

// A weapon goes with the limb it's on: the game puts it on its bone (in the hand, on the back, at the hip) before we
// move that bone - a dangling arm would leave the sword hanging in the air. So after the dangle, each weapon's moved by
// the same turn and shift as the bone it sits nearest to (of the arms' and back's bones that moved - hips, legs and
// the penis left out: a weapon's held in the hands or carried on the back).
public sealed partial class Plugin {
    private readonly Dictionary<nint, (Vector3 At, Quaternion Turn, Vector3 BaseAt, Quaternion BaseTurn)> weaponWritten = new();

    // (NPCs being carried: their weapons out of sight - put back once they're down)
    private readonly HashSet<nint> weaponsHidden = new();

    private unsafe void HideCarriedWeapons() {
        var now = new HashSet<nint>();
        foreach(var c in carryNow) {
            var who = c.Carried;
            if(who == 0 || !ObjectAlive(who)) continue;
            if(((FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)who)->ObjectKind == FFXIVClientStructs.FFXIV.Client.Game.Object.ObjectKind.Pc) continue;
            now.Add(who);
            SetWeaponsShown(who, false);
        }
        foreach(var who in weaponsHidden) if(!now.Contains(who) && ObjectAlive(who)) SetWeaponsShown(who, true);
        weaponsHidden.Clear();
        weaponsHidden.UnionWith(now);
    }

    private static unsafe void SetWeaponsShown(nint actor, bool shown) {
        var character = (GameCharacter*)actor;
        foreach(var slot in character->DrawData.WeaponData)
            if(slot.Weapon != null) slot.Weapon->CharacterBase.DrawObject.IsVisible = shown;
    }

    private static unsafe bool WeaponBone(hkaPose* pose, int index) {
        if(index < 0 || index >= pose->Skeleton->Bones.Length) return false;
        var name = pose->Skeleton->Bones[index].Name.String ?? string.Empty;
        return name.StartsWith("j_te", StringComparison.Ordinal) || name.StartsWith("j_ude", StringComparison.Ordinal) ||
               name.StartsWith("j_sebo", StringComparison.Ordinal) || (name.Contains("buki", StringComparison.Ordinal) && !name.Contains("kosi", StringComparison.Ordinal)) ||
               name.StartsWith("j_sako", StringComparison.Ordinal) || name.StartsWith("j_kubi", StringComparison.Ordinal);
    }

    private unsafe void WeaponsFollow(nint actor, hkaPose* pose, Dictionary<int, hkQsTransformf> before, Vector3 rootAt, Quaternion rootTurn, Vector3 rootScale) {
        if(before.Count == 0) return;
        var character = (GameCharacter*)actor;
        // (the weapons: in their slots - and whatever else is hung on the character's model, the same way)
        var models = new List<nint>();
        foreach(var slot in character->DrawData.WeaponData) if(slot.Weapon != null) models.Add((nint)(&slot.Weapon->CharacterBase));
        if(character->GameObject.DrawObject != null) {
            var owner = &character->GameObject.DrawObject->Object;
            var seen = 0;
            foreach(var child in owner->ChildObjects) {
                if(++seen > 32) break;
                if(child->ParentObject == owner && child->GetObjectType() == ObjectType.CharacterBase && !models.Contains((nint)child)) models.Add((nint)child);
            }
        }
        foreach(var pointer in models) {
            var model = (CharacterBase*)pointer;
            var skeleton = model->Skeleton;
            if(skeleton == null) continue;
            var key = (nint)model;
            Vector3 at = skeleton->Transform.Position;
            Quaternion turn = skeleton->Transform.Rotation;
            // (still as we left it last frame - not put back by the game: from where it was)
            if(weaponWritten.TryGetValue(key, out var w) && Vector3.DistanceSquared(at, w.At) < 1e-10f && MathF.Abs(Quaternion.Dot(turn, w.Turn)) > 0.999999f) { at = w.BaseAt; turn = w.BaseTurn; }
            // (the moved bone it sits nearest to, where that bone was)
            var best = -1;
            var bestFar = 0.35f;
            foreach(var (index, was) in before) {
                // (held in the hands, or carried on the back: only the arms' and the back's bones - not the hips, legs, penis)
                if(!WeaponBone(pose, index)) continue;
                var wasWorld = rootAt + Vector3.Transform(new Vector3(was.Translation.X, was.Translation.Y, was.Translation.Z) * rootScale, rootTurn);
                var far = Vector3.Distance(wasWorld, at);
                if(far < bestFar) { bestFar = far; best = index; }
            }
            if(LoggingOn && renderFrame % 120 == 0) {
                var nearest = float.MaxValue;
                foreach(var (index, was) in before) nearest = MathF.Min(nearest, Vector3.Distance(rootAt + Vector3.Transform(new Vector3(was.Translation.X, was.Translation.Y, was.Translation.Z) * rootScale, rootTurn), at));
                Log.Debug($"[weapon] model {pointer:X} type {model->GetModelType()} at {at} - follows {(best >= 0 ? pose->Skeleton->Bones[best].Name.String : "nothing")} ({bestFar:0.000} m; nearest moved bone {nearest:0.000} m)");
            }
            if(best < 0) continue;
            var then = before[best];
            var now = BoneAt(pose, best, hkaPose.PropagateOrNot.DontPropagate);
            if(now == null) continue;
            var thenAt = rootAt + Vector3.Transform(new Vector3(then.Translation.X, then.Translation.Y, then.Translation.Z) * rootScale, rootTurn);
            var nowAt = rootAt + Vector3.Transform(new Vector3(now->Translation.X, now->Translation.Y, now->Translation.Z) * rootScale, rootTurn);
            var thenTurn = Quaternion.Normalize(rootTurn * new Quaternion(then.Rotation.X, then.Rotation.Y, then.Rotation.Z, then.Rotation.W));
            var nowTurn = Quaternion.Normalize(rootTurn * new Quaternion(now->Rotation.X, now->Rotation.Y, now->Rotation.Z, now->Rotation.W));
            var delta = Quaternion.Normalize(nowTurn * Quaternion.Inverse(thenTurn));
            if(!float.IsFinite(delta.W) || !float.IsFinite(nowAt.X)) continue;
            var newAt = nowAt + Vector3.Transform(at - thenAt, delta);
            var newTurn = Quaternion.Normalize(delta * turn);
            skeleton->Transform.Position = newAt;
            skeleton->Transform.Rotation = newTurn;
            model->DrawObject.Object.Position = newAt;
            model->DrawObject.Object.Rotation = newTurn;
            weaponWritten[key] = (newAt, newTurn, at, turn);
        }
        if(weaponWritten.Count > 256) weaponWritten.Clear();
    }
}
