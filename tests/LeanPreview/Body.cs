using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using FFXIVClientStructs.FFXIV.Client.Graphics.Scene;
using FFXIVClientStructs.Havok.Animation.Rig;
using FFXIVClientStructs.Havok.Common.Base.Math.QsTransform;
using RenderSkeleton = FFXIVClientStructs.FFXIV.Client.Graphics.Render.Skeleton;
using PartialSkeleton = FFXIVClientStructs.FFXIV.Client.Graphics.Render.PartialSkeleton;

namespace GrabbySlappy.Tests;

/// <summary>Somebody drawn, as the plugin finds them in the game's memory: a rig read from the game (tests/ArmReach/rig.txt), fingers and the legs from the knee down added.</summary>
internal static unsafe class Body {
    internal static hkaPose* Pose;
    internal static RenderSkeleton* Skeleton;
    /// <summary>Their face, a skeleton of its own as the game has it, hung on the head: two bones, on the neck's end and a hand over it. (None till Headed.)</summary>
    internal static hkaPose* Face;
    private static hkQsTransformf[] stands = [];

    private static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    private static Vector3 V(string s) { var p = s.Split(','); return new(F(p[0]), F(p[1]), F(p[2])); }
    private static Quaternion Q(string s) { var p = s.Split(','); return Quaternion.Normalize(new Quaternion(F(p[0]), F(p[1]), F(p[2]), F(p[3]))); }
    // (never freed: the plugin may still look)
    private static T* Room<T>(int count) where T : unmanaged { var at = (T*)NativeMemory.AlignedAlloc((nuint)(sizeof(T) * count), 16); NativeMemory.Clear(at, (nuint)(sizeof(T) * count)); return at; }
    private static hkQsTransformf Bone(Vector3 at, Quaternion turn) {
        hkQsTransformf t = default;
        (t.Translation.X, t.Translation.Y, t.Translation.Z) = (at.X, at.Y, at.Z);
        (t.Rotation.X, t.Rotation.Y, t.Rotation.Z, t.Rotation.W) = (turn.X, turn.Y, turn.Z, turn.W);
        (t.Scale.X, t.Scale.Y, t.Scale.Z) = (1, 1, 1);
        return t;
    }

    /// <summary>Given to that character: stood at a place, facing the world's +Z.</summary>
    internal static void Give(nint actor, Vector3 at) {
        var bones = new List<(string Name, int Parent, Vector3 At, Quaternion Turn)>();
        var number = new Dictionary<int, int>();
        using(var reader = new StreamReader(typeof(Body).Assembly.GetManifestResourceStream("rig.txt")!))
            while(reader.ReadLine() is { } line) {
                var p = line.Split('|');
                if(p[0] != "bone") continue;
                number[int.Parse(p[1])] = bones.Count;
                bones.Add((p[2], number.TryGetValue(int.Parse(p[3]), out var up) ? up : -1, V(p[4]), Q(p[5])));
            }
        int Of(string name) => bones.FindIndex(b => b.Name == name);
        // (the next joint of each finger on from its knuckle, a ring finger and a thumb: the rig leaves them out)
        foreach(var s in new[] { "l", "r" }) {
            var (index, middle, little) = (bones[Of($"j_hito_a_{s}")], bones[Of($"j_naka_a_{s}")], bones[Of($"j_ko_a_{s}")]);
            bones.Add(($"j_kusu_a_{s}", Of($"j_te_{s}"), (middle.At + little.At) / 2, middle.Turn));
            foreach(var f in new[] { "hito", "naka", "kusu", "ko" }) bones.Add(($"j_{f}_b_{s}", Of($"j_{f}_a_{s}"), Vector3.Transform(Vector3.Normalize(middle.At), Quaternion.Inverse(bones[Of($"j_{f}_a_{s}")].Turn)) * .034f, Quaternion.Identity));
            bones.Add(($"j_oya_a_{s}", Of($"j_te_{s}"), index.At * .3f + (index.At - little.At) * .35f, Quaternion.Identity));
            bones.Add(($"j_oya_b_{s}", Of($"j_oya_a_{s}"), index.At * .35f + (index.At - little.At) * .25f, Quaternion.Identity));
            // (the rest of the leg, as that rig has it in the game: without one nobody bends to anything)
            foreach(var (bone, above, along, bend) in new[] { ("b", "a", .356139f, .02166f), ("c", "b", .061938f, .042748f), ("d", "c", .393851f, -.497227f), ("e", "d", .117556f, -.309016f) })
                bones.Add(($"j_asi_{bone}_{s}", Of($"j_asi_{above}_{s}"), new(along, 0, 0), new Quaternion(0, 0, bend, MathF.Sqrt(1 - bend * bend))));
        }
        var n = bones.Count;
        var rig = Room<hkaSkeleton>(1);
        Pose = Room<hkaPose>(1);
        var named = Room<hkaBone>(n);
        var parents = Room<short>(n);
        hkQsTransformf* rest = Room<hkQsTransformf>(n), model = Room<hkQsTransformf>(n), local = Room<hkQsTransformf>(n);
        stands = new hkQsTransformf[n];
        var there = new (Vector3 At, Quaternion Turn)[n];
        for(var i = 0; i < n; i++) {
            var name = Encoding.UTF8.GetBytes(bones[i].Name + "\0");
            var text = Room<byte>(name.Length);
            name.CopyTo(new Span<byte>(text, name.Length));
            *(nint*)&named[i].Name = (nint)text;
            var up = bones[i].Parent;
            parents[i] = (short)up;
            rest[i] = local[i] = Bone(bones[i].At, bones[i].Turn);
            there[i] = up < 0 ? (bones[i].At, bones[i].Turn) : (there[up].At + Vector3.Transform(bones[i].At, there[up].Turn), Quaternion.Normalize(there[up].Turn * bones[i].Turn));
            stands[i] = Bone(there[i].At, there[i].Turn);
        }
        rig->Bones.Data = named; rig->Bones.Length = n;
        rig->ReferencePose.Data = rest; rig->ReferencePose.Length = n;
        rig->ParentIndices.Data = parents; rig->ParentIndices.Length = n;
        Pose->ModelPose.Data = model; Pose->ModelPose.Length = n;
        Pose->LocalPose.Data = local; Pose->LocalPose.Length = n;
        Pose->Skeleton = rig;
        Pose->ModelInSync = 1;
        Stand();
        Skeleton = Room<RenderSkeleton>(1);
        var partial = Room<PartialSkeleton>(1);
        Skeleton->PartialSkeletons = partial;
        Skeleton->PartialSkeletonCount = 1;
        partial->HavokPoses[0] = (ulong)Pose;
        Skeleton->Transform.Position = at;
        Skeleton->Transform.Rotation = Quaternion.Identity;
        Skeleton->Transform.Scale = Vector3.One;
        var drawn = (CharacterBase*)Room<Human>(1);   // (a person's is asked for its race, that's past the end of the other)
        var calls = Room<nint>(256);
        for(var i = 0; i < 256; i++) calls[i] = (nint)(delegate* unmanaged<nint, nint>)&Zero;
        var table = (CharacterBase.CharacterBaseVirtualTable*)calls;
        *(nint*)&table->GetObjectType = (nint)(delegate* unmanaged<nint, ObjectType>)&IsCharacter;
        *(nint*)&table->GetModelType = (nint)(delegate* unmanaged<nint, CharacterBase.ModelType>)&IsHuman;
        *(nint**)drawn = calls;
        Headless.Asked(typeof(hkaPose), "GetSyncedPoseModelSpace", (nint)(delegate* unmanaged<hkaPose*, nint>)&All);
        Headless.Asked(typeof(hkaPose), "AccessBoneModelSpace", (nint)(delegate* unmanaged<hkaPose*, int, int, hkQsTransformf*>)&Bone);
        drawn->Skeleton = Skeleton;
        ((FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)actor)->DrawObject = (DrawObject*)drawn;
    }

    /// <summary>Given a face to whoever was given a body last.</summary>
    internal static void Headed() {
        var head = -1; for(var i = 0; i < Pose->Skeleton->Bones.Length; i++) if(Pose->Skeleton->Bones[i].Name.String == "j_kao") head = i;
        var rig = Room<hkaSkeleton>(1); Face = Room<hkaPose>(1); var parents = Room<short>(2); (parents[0], parents[1]) = (-1, 0); var named = Room<hkaBone>(2);
        for(var i = 0; i < 2; i++) { var text = Room<byte>(8); Encoding.UTF8.GetBytes("j_f_" + i).CopyTo(new Span<byte>(text, 8)); *(nint*)&named[i].Name = (nint)text; }
        rig->Bones.Data = named; rig->ReferencePose.Data = Room<hkQsTransformf>(2); rig->ParentIndices.Data = parents; rig->Bones.Length = rig->ReferencePose.Length = rig->ParentIndices.Length = 2;
        Face->ModelPose.Data = Room<hkQsTransformf>(2); Face->LocalPose.Data = Room<hkQsTransformf>(2); Face->ModelPose.Length = Face->LocalPose.Length = 2; Face->Skeleton = rig; Face->ModelInSync = 1;
        var both = Room<PartialSkeleton>(2); both[0] = Skeleton->PartialSkeletons[0]; both[1].HavokPoses[0] = (ulong)Face; both[1].ConnectedParentBoneIndex = (short)head; Skeleton->PartialSkeletons = both; Skeleton->PartialSkeletonCount = 2; HeadStands(Pose, Face);
    }
    /// <summary>The game's: the face where the head is.</summary>
    internal static void HeadStands(hkaPose* body, hkaPose* face) {
        var on = body->ModelPose.Data[HeadOf(body)]; var turn = new Quaternion(on.Rotation.X, on.Rotation.Y, on.Rotation.Z, on.Rotation.W); var at = new Vector3(on.Translation.X, on.Translation.Y, on.Translation.Z);
        var still = Quaternion.Identity; if(stands is { Length: > 0 } && HeadOf(body) is >= 0 and var h && h < stands.Length) still = new(stands[h].Rotation.X, stands[h].Rotation.Y, stands[h].Rotation.Z, stands[h].Rotation.W);   // (over with the head, if the game has turned that)
        face->ModelPose.Data[0] = Bone(at, turn); face->ModelPose.Data[1] = Bone(at + Vector3.Transform(Vector3.UnitY * .12f, Quaternion.Normalize(turn * Quaternion.Inverse(still))), turn);
    }
    internal static int HeadOf(hkaPose* body) { for(var i = 0; i < body->Skeleton->Bones.Length; i++) if(body->Skeleton->Bones[i].Name.String == "j_kao") return i; return -1; }
    /// <summary>How far the face is off the head it hangs on, metres; how far it's turned off it.</summary>
    internal static float FaceOff(hkaPose* body, hkaPose* face, hkQsTransformf stood) {
        var on = body->ModelPose.Data[HeadOf(body)]; var a = face->ModelPose.Data[0]; var b = face->ModelPose.Data[1]; static Vector3 At(hkQsTransformf t) => new(t.Translation.X, t.Translation.Y, t.Translation.Z); static Quaternion Q(hkQsTransformf t) => new(t.Rotation.X, t.Rotation.Y, t.Rotation.Z, t.Rotation.W);
        var by = Quaternion.Normalize(Q(on) * Quaternion.Inverse(Q(stood))); return MathF.Max(Vector3.Distance(At(on), At(a)), Vector3.Distance(At(on) + Vector3.Transform(Vector3.UnitY * .12f, by), At(b)));
    }

    /// <summary>As the game poses it, anew each frame.</summary>
    internal static void Stand() => stands.CopyTo(new Span<hkQsTransformf>(Pose->ModelPose.Data, stands.Length));
    /// <summary>Is it still just as that has it.</summary>
    internal static bool Stands() => MemoryMarshal.AsBytes(new Span<hkQsTransformf>(Pose->ModelPose.Data, stands.Length)).SequenceEqual(MemoryMarshal.AsBytes(stands.AsSpan()));

    [UnmanagedCallersOnly] private static hkQsTransformf* Bone(hkaPose* pose, int index, int propagate) => pose->ModelPose.Data + index;
    [UnmanagedCallersOnly] private static nint All(hkaPose* pose) => (nint)(&pose->ModelPose);
    [UnmanagedCallersOnly] private static nint Zero(nint _) => 0;
    [UnmanagedCallersOnly] private static ObjectType IsCharacter(nint _) => ObjectType.CharacterBase;
    [UnmanagedCallersOnly] private static CharacterBase.ModelType IsHuman(nint _) => CharacterBase.ModelType.Human;
}
