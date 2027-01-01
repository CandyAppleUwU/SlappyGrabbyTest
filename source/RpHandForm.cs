using System;
using System.Linq;
using System.Numerics;
using Ape.Posing;

namespace GrabbySlappy;

/// <summary>A hand at rest: each finger's knuckle (thumb, index, middle, ring, little) and how long its three parts are.</summary>
internal sealed class RpHandForm {
    public readonly Vector3[] Root = new Vector3[5];
    public readonly float[,] Part = new float[5, 3];
    public Vector3 ThumbWay = new(.6f, .2f, .75f);
    public bool Three;                                  // (the fingers' last joints are bones of their own)
    public bool Like(RpHandForm other) {
        if(Three != other.Three) return false;
        for(var f = 0; f < 5; f++) {
            if(Vector3.DistanceSquared(Root[f], other.Root[f]) > 1e-4f) return false;
            for(var p = 0; p < 3; p++) if(MathF.Abs(Part[f, p] - other.Part[f, p]) > .01f) return false;
        }
        return true;
    }
    public RpHandForm Copy() {
        var copy = new RpHandForm { ThumbWay = ThumbWay, Three = Three };
        Root.CopyTo(copy.Root, 0);
        Array.Copy(Part, copy.Part, Part.Length);
        return copy;
    }
    /// <summary>A finger as APE measures it.</summary>
    public FingerMeasure this[int finger] => new(Root[finger], new(Part[finger, 0], Part[finger, 1], Part[finger, 2]), ThumbWay, Three);
    public FingerMeasure[] Measured() => [this[0], this[1], this[2], this[3], this[4]];
    public const float Skin = .085f;                    // (from a finger's middle to its skin)

    // ---- a real hand's

    private static readonly string[] Fingers = ["oya", "hito", "naka", "kusu", "ko"];
    /// <summary>The bones it's told by: three for each finger, the thumb first (that has two).</summary>
    internal static readonly string[] Bones = Enumerable.Range(0, 15).Select(i => Fingers[i / 3] is var name && i == 2 ? string.Empty : i % 3 == 2 ? $"iv_{name}_c" : $"j_{name}_{"ab"[i % 3]}").ToArray();
    private const int MiddleTip = 8;
    private static readonly Vector3 None = new(float.NaN);

    /// <summary>By where those are, in the hand's frame. Null: one that has to be there isn't, or it's no hand.</summary>
    internal static RpHandForm? From(Func<string, Vector3?> at) {
        Span<Vector3> joints = stackalloc Vector3[Bones.Length];
        for(var i = 0; i < joints.Length; i++) joints[i] = Bones[i].Length == 0 ? None : at(Bones[i]) ?? None;
        var form = new RpHandForm();
        return form.Takes(joints) ? form : null;
    }

    /// <summary>This one is that hand's from here on: nothing made for it. False, and it's nobody's: as above. One that isn't there is no number.</summary>
    internal bool Takes(ReadOnlySpan<Vector3> at) {
        Three = !float.IsNaN(at[MiddleTip].X);
        for(var f = 0; f < 5; f++) {
            Vector3 a = at[f * 3], b = at[f * 3 + 1], c = at[f * 3 + 2];
            if(float.IsNaN(a.X) || float.IsNaN(b.X)) return false;
            var finger = FingerMeasure.From((HandFinger)f, a, b, Three && f > 0 && !float.IsNaN(c.X) ? c : null);   // (past the last bone: as long as fingers go on)
            if(finger.Lengths.X is not (>= .02f and <= 2)) return false;
            Root[f] = a;
            for(var part = 0; part < 3; part++) Part[f, part] = finger.Lengths[part];
            if(f == 0) ThumbWay = finger.Rest;
        }
        return true;
    }
}

internal sealed partial class Rig {
    internal readonly RpHandForm?[] HandForms = new RpHandForm?[2];
    private readonly int[]?[] handFormBones = new int[2][];

    /// <summary>Each hand's bones its form is told by (RpHandForm.Bones), by number. -1: it hasn't got that one.</summary>
    internal int[] HandFormBones(int side) => handFormBones[side] ??= Array.ConvertAll(RpHandForm.Bones, name => name.Length > 0 && Names.TryGetValue($"{name}_{SideName[side]}", out var index) ? index : -1);
}
