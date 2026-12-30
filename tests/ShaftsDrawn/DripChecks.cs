using System;
using System.Collections;
using System.Numerics;
using System.Runtime.InteropServices;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.Graphics.Render;
using FFXIVClientStructs.FFXIV.Client.Graphics.Scene;
using SceneObject = FFXIVClientStructs.FFXIV.Client.Graphics.Scene.Object;
using SceneObjectType = FFXIVClientStructs.FFXIV.Client.Graphics.Scene.ObjectType;

namespace GrabbySlappy.Tests;

// Use the same mock model as the hand tests, with Built's six shaft bones.
internal static unsafe class DripChecks {
    [UnmanagedCallersOnly] private static uint Character(nint _) => (uint)SceneObjectType.CharacterBase;
    [UnmanagedCallersOnly] private static uint Person(nint _) => (uint)CharacterBase.ModelType.Human;
    private static T* Room<T>() where T : unmanaged => (T*)NativeMemory.AllocZeroed((nuint)sizeof(T));

    private static void Draw(nint actor) {
        var draw = (CharacterBase*)Room<Human>();
        var table = (SceneObject.ObjectVirtualTable*)Room<CharacterBase.CharacterBaseVirtualTable>();
        *(nint*)&table->GetObjectType = (nint)(delegate* unmanaged<nint, uint>)&Character;
        *(nint*)&((CharacterBase.CharacterBaseVirtualTable*)table)->GetModelType = (nint)(delegate* unmanaged<nint, uint>)&Person;
        ((SceneObject*)draw)->VirtualTable = table;
        var part = Room<PartialSkeleton>();
        part->HavokPoses[0] = (ulong)Built.Its;
        var skel = draw->Skeleton = Room<Skeleton>();
        skel->PartialSkeletons = part;
        skel->PartialSkeletonCount = 1;
        skel->Transform.Position = new Vector3(3, 5, 6);
        skel->Transform.Rotation = Quaternion.CreateFromYawPitchRoll(.4f, -.3f, .1f);
        skel->Transform.Scale = new Vector3(1.1f, 1.2f, .9f);
        ((GameObject*)actor)->DrawObject = (DrawObject*)draw;
    }

    internal static (bool, object?) Run(Headless h) {
        var person = Headless.Someone("Tip Test", 0, default);
        Headless.Around(person);
        var actor = person.Address;
        Draw(actor);
        Built.Pose();
        h["PenisTipSet"] = true;
        h["PenisTip"] = new Vector3(.04f, -.01f, .005f);
        h["MeasuredSpots"] = false;
        h["IHavePenis"] = true;
        h["IHavePussy"] = false;
        h["DripTipAlong"] = .4f;
        h["DripTipUp"] = 0f;
        h["DripTipSide"] = 0f;
        void Frame() {
            Headless.Kind("Presence")!.GetMethod("Begin", Headless.Any)!.Invoke(null, ["test"]);
            h.Call("BoneUpdate");
        }
        Frame();
        h.Call("strings.TipDripAfter", (nint)0, 0d);
        h.Call("strings.UpdateRuns", actor, 1d);
        var run = ((IDictionary)h.Get("strings.runs")!)[(nint)0]!;
        Headless.Set(run, "Floor", 0f);
        Headless.Set(run, "FloorAt", 1d);
        var first = ((Array)Headless.Field(run.GetType(), "Rope")!.GetValue(run)!).GetValue(0)!;
        Vector3 Tip(bool posing) {
            object?[] args = [actor, true, null, null, false, true, null];
            if(posing) h.Call("BeginBoneUpdate");
            try {
                if(!(bool)h.Call("shaftOpening.PenisTipWorld", args)!) throw new Exception("no tip");
                return (Vector3)args[2]! + (Vector3)args[3]! * .004f;
            } finally { if(posing) h.Call("EndBoneUpdate"); }
        }
        void Bone(Vector3 size, Quaternion rotation) {
            var last = Built.Its->ModelPose.Data + Built.First + Built.Joints - 1;
            (last->Scale.X, last->Scale.Y, last->Scale.Z) = (size.X, size.Y, size.Z);
            (last->Rotation.X, last->Rotation.Y, last->Rotation.Z, last->Rotation.W) = (rotation.X, rotation.Y, rotation.Z, rotation.W);
        }
        var change = new Vector3(.55f, .68f, .8f);
        var extra = Quaternion.CreateFromYawPitchRoll(.16f, -.21f, .09f);
        // Miss a draw, then simulate a hidden bone. Both must discard the previous correction.
        for(var i = 0; i < 8; i++) {
            Frame();
            var turn = Quaternion.CreateFromYawPitchRoll(.28f * i, .06f, -.11f);
            var size = new Vector3(1f - .04f * i);
            Bone(size, turn);
            var stock = Tip(true);
            h.Call("BeginBoneUpdate");
            try { h.Call("strings.Step", run, actor, 1d, .016f); }
            finally { h.Call("EndBoneUpdate"); }
            var corrected = (Vector3)Headless.Field(first.GetType(), "At")!.GetValue(first)!;
            Bone(size * change, turn * extra);
            if(i == 5) Bone(Vector3.Zero, turn);
            if(i != 2) h.Call("strings.DripsDrawn");
            if(i == 5) Bone(size * change, turn * extra);
            var marker = Tip(false);
            var expected = i is 0 or 3 or 6 ? stock : marker;
            Program.Check($"drip frame {i} follows the {(expected == marker ? "drawn marker" : "current pose")}", Vector3.Distance(corrected, expected) < 2e-6f
                && Vector3.Distance(stock, marker) > .01f, (stock, corrected, marker));
        }
        h.Call("strings.CleanString");
        return (((IDictionary)h.Get("strings.runs")!).Count == 0, "drip cleanup");
    }
}
