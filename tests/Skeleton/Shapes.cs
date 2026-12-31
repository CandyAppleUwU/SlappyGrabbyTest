using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using FFXIVClientStructs.Havok.Common.Base.Math.QsTransform;

namespace GrabbySlappy.Tests;

// One bone grown, and nothing that hangs off it (source/BoneShape.cs). A hand's fingers put in a shape (source/FingerShape.cs).
internal static unsafe partial class Program {
    private static readonly string[] FingerJoints = ["oya_a", "oya_b", "hito_a", "hito_b", "hito_c", "naka_a", "naka_b", "naka_c", "kusu_a", "kusu_b", "kusu_c", "ko_a", "ko_b", "ko_c"];

    /// <summary>An arm hanging down, its fingers straight, the thumb to the front: the left one, or the same mirrored.</summary>
    private static Place ArmAndHand(int side) {
        var s = side == 0 ? "l" : "r";
        var bones = new List<Bone>();
        void Add(string name, int parent, Vector3 at) => bones.Add(new(name, parent, at with { X = side == 0 ? at.X : -at.X }, Quaternion.Identity));
        Add("n_root", -1, default);
        Add($"j_ude_a_{s}", 0, new(.15f, 1.35f, 0));
        Add($"j_ude_b_{s}", 1, new(.05f, -.25f, 0));
        Add($"j_te_{s}", 2, new(.02f, -.22f, .03f));
        foreach(var (finger, z) in new[] { ("oya", .022f), ("hito", .017f), ("naka", 0), ("kusu", -.017f), ("ko", -.034f) }) {
            Add($"j_{finger}_a_{s}", 3, new(0, finger == "oya" ? -.02f : -.08f, z));
            Add($"j_{finger}_b_{s}", bones.Count - 1, new(0, -.035f, finger == "oya" ? .01f : 0));
            if(finger != "oya") Add($"iv_{finger}_c_{s}", bones.Count - 1, new(0, -.025f, 0));
        }
        var p = new Place(bones.Count).Make(bones.ToArray());
        // (at rest each is on its parent; posed as at rest)
        for(var i = 1; i < bones.Count; i++) p.Pose->ModelPose.Data[i] = At(SpotOf(p, bones[i].Parent) + bones[i].At, Quaternion.Identity);
        return p;
    }

    private static Vector3 SpotOf(Place p, int bone) { var t = p.Pose->ModelPose.Data[bone].Translation; return new(t.X, t.Y, t.Z); }
    private static int Numbered(Place p, string name) => Enumerable.Range(0, p.Skeleton->Bones.Length).First(i => p.Skeleton->Bones[i].Name.String == name);
    private static bool OthersAsWere(Place p, hkQsTransformf[] was, int but) {
        var now = Bones(p);
        was = (hkQsTransformf[])was.Clone();
        was[but] = now[but];
        return AsWas(p, was);
    }

    /// <summary>A shape for a right hand, its joints any way, each with an across that's square to it.</summary>
    private static float[] AnyShape(int seed) {
        var random = new Random(seed);
        float Some() => random.NextSingle() * 2 - 1;
        return FingerJoints.SelectMany(_ => {
            var way = Vector3.Normalize(new Vector3(1.2f + Some(), Some(), Some() * .5f));
            var across = Vector3.Normalize(Vector3.Cross(way, new Vector3(Some() * .2f, 1, Some() * .2f)));
            return new[] { way.X, way.Y, way.Z, across.X, across.Y, across.Z };
        }).ToArray();
    }

    private static HashSet<int> PutShape(Place p, int side, float[] shape, object body) {
        var touched = new HashSet<int>();
        Rig(p).GetType().GetMethod("PrepareArms", Headless.Any)!.Invoke(Rig(p), null);   // (APE knows the skeleton: in the game it does from the frame before)
        Call("handPoser.PoseSignFingers", body, Ptr(p), side, shape, touched);
        return touched;
    }

    // Two pieces in the same eight cells. The skin reader only numbers bones with some weight in the outfit.
    private static void BellyShape(string what, (string Name, float Skin, float Clothes)[] weights, string[] expected, bool fill = false) {
        Case(what, () => {
            var bones = new List<Bone> {
                new("j_kosi", -1, default, Quaternion.Identity),
                new("j_sebo_a", 0, Vector3.UnitY, Quaternion.Identity),
                new("j_sebo_b", 1, Vector3.UnitY, Quaternion.Identity),
                new("nf_bulge_a", 0, default, Quaternion.Identity),
                new("nf_shrt_nf_bulge_a", 3, default, Quaternion.Identity),
            };
            foreach(var (name, _, _) in weights)
                if(name.Contains("fukubu")) bones.Add(new(name, name.StartsWith("ya_") ? 0 : 1, default, Round(30)));
            var p = new Place(bones.Count).Make(bones.ToArray());
            var who = Drawn(p, new Place(1).Make(Chain(1, 0, "hat")), 0);
            Phase();
            var names = weights.Select(w => w.Name).Append("j_sebo_a").ToList();
            var skin = Headless.New("SkinCloud", ("Done", true), ("BoneNames", names));
            var rest = (IDictionary)Headless.Field(skin.GetType(), "Rest")!.GetValue(skin)!;
            foreach(var bone in bones) rest[bone.Name] = (bone.At, bone.Turn, Vector3.One);
            var found = Activator.CreateInstance(Of("Jiggles").GetMethod("BulgeBonesWorn", Headless.Any)!.GetParameters()[1].ParameterType)!;
            object Of1(string list) => Headless.Field(found.GetType(), list)!.GetValue(found)!;
            void Add(object to, params object[] what) => to.GetType().GetMethod("Add", Headless.Any)!.Invoke(to, what);
            foreach(var own in new[] { true, false }) {
                var shares = weights.Select(w => own ? w.Skin : w.Clothes).ToArray();
                for(var i = 0; i < 8; i++) {
                    var first = i * names.Count + (own ? 0 : 8 * names.Count);
                    Add(found, own ? "skin" : "shirt", Headless.New("SkinCandidate", ("Rest", new Vector3(.04f * i, 0, 0)), ("Model", own ? 1 : 2), ("OwnSkin", own),
                        ("Kind", Enum.Parse(Of("ZoneKind"), "Body")), ("First", first), ("Count", names.Count)));
                    for(var b = 0; b < names.Count; b++) Add(Of1("Bones"), b);
                    foreach(var share in shares.Append(1 - shares.Sum())) Add(Of1("Weights"), share);
                }
            }
            Headless.Set(skin, "BulgeBones", Call("jiggles.BulgeBonesWorn", skin, found, null));
            var skins = (IDictionary)h.Get("skins.there")!;
            skins[who] = skin;
            try {
                var run = Headless.New("Jiggles+JiggleRun", ("Taken", !fill), ("Depth", 1f), ("Swell", 1f), ("Fill", fill ? 1f : 0f));
                void PoseBelly() => Call("jiggles.JiggleBellyOne", who, run, 1f, 1f / 60);
                PoseBelly();
                var once = Bones(p);
                var grown = bones.Where((b, i) => once[i].Scale.Z > 1).Select(b => b.Name).ToArray();
                var forward = bones.Where((b, i) => once[i].Translation.Z > b.At.Z).Select(b => b.Name);
                PoseBelly();
                return (grown.SequenceEqual(expected) && forward.SequenceEqual(expected.Where(n => n != "j_sebo_a")) && AsWas(p, once), string.Join(", ", grown));
            } finally { skins.Remove(who); }
        });
    }

    private static void BoneAndFingerShapes() {
        BellyShape("NF wins over YAS and carries its clothing copy", [("nf_bulge_a", .2f, 0), ("nf_shrt_nf_bulge_a", 0, .2f), ("ya_fukubu_phys", .08f, .08f)],
            ["nf_bulge_a", "nf_shrt_nf_bulge_a"]);
        BellyShape("clothes follow only YAS, with the weight split across all four bones", [("nf_bulge_a", .2f, 0),
            ("iv_fukubu_phys", .03f, .03f), ("iv_fukubu_phys_l", .01f, .01f), ("iv_fukubu_phys_r", .01f, .01f), ("ya_fukubu_phys", .03f, .03f)],
            ["iv_fukubu_phys", "iv_fukubu_phys_l", "iv_fukubu_phys_r", "ya_fukubu_phys"]);
        BellyShape("fill works with just the lower YAS bone and no NF weights", [("ya_fukubu_phys", .08f, .08f)], ["ya_fukubu_phys"], fill: true);
        BellyShape("a stiff shirt over YAS leaves the bulge to the lower spine", [("iv_fukubu_phys", .08f, 0)], ["j_sebo_a"]);
        BellyShape("bones on the skeleton without any belly weights leave the bulge to the spine", [], ["j_sebo_a"]);

        Case("a bone grown: round by all of it, along by a tenth, and all that hangs on it as it was", () => {
            var p = ArmAndHand(0);
            Phase();
            var was = Bones(p);
            var touched = new HashSet<int>();
            Call("BulgeBone", Ptr(p), 1, 2, .5f, touched);
            var scale = p.Pose->ModelPose.Data[1].Scale;   // (the arm hangs down: its length is Y)
            return (MathF.Abs(scale.X - 1.5f) + MathF.Abs(scale.Y - 1.05f) + MathF.Abs(scale.Z - 1.5f) < 1e-5f && OthersAsWere(p, was, 1) && touched.SetEquals([1]), $"{scale.X} {scale.Y} {scale.Z}, {touched.Count} touched");
        });

        for(var hand = 0; hand < 2; hand++) {
            var side = hand;
            var s = side == 0 ? "l" : "r";
            Case($"fingers put in a shape ({s}): each joint points the way the shape has it, the arm and the wrist stay", () => {
                var p = ArmAndHand(side);
                Phase();
                var was = Bones(p);
                var shape = AnyShape(5);
                var touched = PutShape(p, side, shape, BodyOf());
                // (the hand hangs: its fingers' way is down, its palm in to the body, and across is to the little finger)
                Vector3 f = -Vector3.UnitY, n = new(side == 0 ? -1 : 1, 0, 0), across = -Vector3.UnitZ;
                var most = 0f;
                for(var j = 0; j + 1 < FingerJoints.Length; j++) {
                    if(FingerJoints[j][..^2] != FingerJoints[j + 1][..^2]) continue;
                    string Of(string joint) => $"{(joint.EndsWith('c') ? "iv" : "j")}_{joint}_{s}";
                    var now = Vector3.Normalize(SpotOf(p, Numbered(p, Of(FingerJoints[j + 1]))) - SpotOf(p, Numbered(p, Of(FingerJoints[j]))));
                    var want = f * shape[6 * j] + n * shape[6 * j + 1] + across * shape[6 * j + 2];
                    most = MathF.Max(most, Vector3.Distance(now, want));
                }
                var stays = Bones(p).Take(4).Select(b => b.Translation.Y).SequenceEqual(was.Take(4).Select(b => b.Translation.Y));
                return (most < 1e-4f && stays && !touched.Any(i => i < 4) && touched.Count == FingerJoints.Length, $"{most} off, {touched.Count} touched");
            });
            Case($"...put on twice ({s}): the same as once", () => {
                var p = ArmAndHand(side);
                Phase();
                var body = BodyOf();
                var shape = AnyShape(9);
                PutShape(p, side, shape, body);
                var once = Bones(p);
                PutShape(p, side, shape, body);
                var most = Bones(p).Zip(once).Max(b => MathF.Max(Vector3.Distance(new(b.First.Translation.X, b.First.Translation.Y, b.First.Translation.Z), new(b.Second.Translation.X, b.Second.Translation.Y, b.Second.Translation.Z)),
                    SameTurn(b.First, b.Second) ? 0 : 1));
                return (most < 1e-5f, most);
            });
        }
        Case("the same shape on both hands: one's the other's mirrored", () => {
            Place left = ArmAndHand(0), right = ArmAndHand(1);
            Phase();
            PutShape(left, 0, AnyShape(5), BodyOf());
            PutShape(right, 1, AnyShape(5), BodyOf());
            var most = Enumerable.Range(0, Bones(left).Length).Max(i => Vector3.Distance(SpotOf(left, i), SpotOf(right, i) * new Vector3(-1, 1, 1)));
            return (most < 1e-5f, most);
        });
        Case("a shape that's too short: nothing done", () => {
            var p = ArmAndHand(0);
            Phase();
            var was = Bones(p);
            var touched = PutShape(p, 0, AnyShape(5)[..^1], BodyOf());
            return (AsWas(p, was) && touched.Count == 0, touched.Count);
        });
    }
}
