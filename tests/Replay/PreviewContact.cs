using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Ape;
using FFXIVClientStructs.Havok.Animation.Rig;
using FFXIVClientStructs.Havok.Common.Base.Math.QsTransform;

namespace GrabbySlappy.Tests;

/// <summary>Drive hover and click against a known surface and measure the hand written to each pose.</summary>
internal sealed unsafe class PreviewContact : Replay {
    private static object Read(object on, string name) =>
        Headless.Field(on.GetType(), name)?.GetValue(on) ?? on.GetType().GetProperty(name, Headless.Any)?.GetValue(on)
        ?? throw new InvalidDataException($"Missing {on.GetType().Name}.{name}");

    protected override string Play(int fps) {
        var skin = Touch("Skin", fps, .33f);
        var cheek = Touch("Butt", fps, .33f);
        Touch("Skin", fps, .33f, paired: true);
        var far = Touch("Butt", fps, 1.8f, blocked: true);
        var rounded = Touch("Butt", fps, .33f, rounded: true);
        return $"preview to settled palm in mm, skin {skin}, cheek {cheek}, far cheek {far}, rounded cheek {rounded}";
    }

    // dotnet run --project tests/Replay -- drag. At 60 fps the old 80 ms limit admits every fifth pick.
    internal static void Drag() {
        foreach(var every in new[] { 5, 1 }) Console.WriteLine(Touch("Skin", 60, .33f, every: every));
    }

    private static string Touch(string kind, int fps, float distance, bool blocked = false, bool paired = false, bool rounded = false, int every = 0) {
        var offset = new Vector3(0, 0, distance);
        var who = Headless.Someone("Testa Hand", 0, default);
        var on = Headless.Someone("Testb Hand", 1, offset);
        var bones = Path.Combine(Headless.Meta("Here"), "..", "ArmReach", "rig.txt");
        var mine = new Figure(who, default, whole: true, rig: bones);
        var theirs = new Figure(on, offset, whole: true, rig: bones, cheeks: true);
        Headless.Around(who, on);
        var h = Headless.Start();
        h.Setting("Enabled", true);
        h.Setting("GrabCrouchOn", false);
        h.Setting("SurfaceSkin", true);
        h.Setting("SnapToSkin", true);
        if(blocked) h.Setting("WrapFingers", false);   // (its ghost is placed the plain way, which asks the game's camera whether fingers are seen)
        h.Errors.Clear();
        h.Call("armsAhead.PreparePlacedArms");
        h.Call("armsAhead.PrepareArmContact", on.Address);

        var surface = Patch(kind, rounded);
        var keeper = Headless.Field(Headless.Kind("SkinLibrary")!, "skins")!.GetValue(null)!;
        var clouds = (IDictionary)Read(keeper, "there");
        var arms = h.Get("arms")!;
        var ownBody = Body(mine);
        var scene = Headless.New("ArmScene", ("mine", ownBody), ("theirs", Body(theirs)), ("on", on.Address));
        ((IDictionary)Read(arms, "armScenes"))[on.Address] = scene;
        var rig = ((ArmRig[])Read(ownBody, "Rigs"))[0];
        var palm = (Vector3)Read(rig, "PalmPoint");
        var wrist = (int)Read(rig, "Hand");
        var rest = Palm(mine.Pose);
        var zones = (IEnumerable)Headless.Field(Headless.Kind("ZoneDef")!, "All")!.GetValue(null)!;
        var zone = Array.FindIndex(zones.Cast<object>().ToArray(), z => Read(z, "Kind").ToString() == kind);
        var hands = Array.CreateInstance(Headless.Kind("HandHold")!, 2);
        // Pick inside a triangle so a snap to the nearest retained skin vertex moves the hand.
        var bary = new Vector3(.4f, .3f, .3f);
        int tri = surface.Triangle;
        int vertex = surface.Mesh.Point[surface.Mesh.Tri[tri * 3]];
        var click = offset + surface.Mesh.RestAt(tri, bary);
        var hit = Activator.CreateInstance(Headless.Kind("SurfaceHit")!, surface.Mesh, tri, bary, 1)!;
        for(var i = 0; i < 4; i++) Frame();
        Quaternion[] previewFingers = [];
        var hover = Hold(true);
        var (preview, found) = Preview();
        if(blocked) {
            if(Vector3.Distance(preview, rest) < .01f) throw new InvalidDataException("A refused preview shows no hand reaching for it");
        } else CheckContact("preview", preview);

        var hold = Hold(false);
        for(var t = 0; t < fps; t++) {
            Frame();
            h["inBoneUpdate"] = true;
            h.Call("handPoser.ApplyHandSet", who.Address, hands, true, new List<nint>(), true, false, false);
            h["inBoneUpdate"] = false;
            var work = ((Array)Read(scene, "works")).GetValue(0) ?? throw new InvalidDataException($"No {kind} arm worker");
            if(!SpinWait.SpinUntil(() => (bool)Read(work, "Rests"), TimeSpan.FromSeconds(30))) throw new TimeoutException("Arm worker");
            if(Headless.Field(work.GetType(), "Fault")!.GetValue(work) is Exception error) throw error;
            if(t == 0 && !blocked) {
                // Reaching the same place from a fresh search can hide a broken handoff.
                var question = Read(Read(work, "asked"), "Item1");
                if(!paired && !ReferenceEquals(Headless.Field(question.GetType(), "Start")!.GetValue(question), found))
                    throw new InvalidDataException($"{kind} click did not start with the answer the preview showed");
            }
            if(!h.Errors.IsEmpty) throw new InvalidDataException(h.Errors.First());
            if(blocked && (float)Headless.HandValue(hold, "Weight")! > 0) throw new InvalidDataException("The impossible hold gained weight");
        }
        var actual = Palm(mine.Pose);
        if(Headless.HandValue(hold, "NewArm") is not true ||
            !ReferenceEquals(Headless.HandValue(hover, "SurfMesh"), surface.Mesh) || !ReferenceEquals(Headless.HandValue(hold, "SurfMesh"), surface.Mesh))
            throw new InvalidDataException($"{kind} bypassed the measured arm");
        if(blocked) {
            if(Read(hold, "Away") is not true || Vector3.Distance(actual, rest) > .0001f)
                throw new InvalidDataException("The far grip did not leave the arm as animated");
            return "declined";
        }
        if(Read(hold, "Away") is true || (float)Headless.HandValue(hold, "Weight")! < .99f)
            throw new InvalidDataException($"{kind} did not hold, {Headless.HandValue(hold, "AwayWhy")}");
        CheckContact("held", actual);
        float shift = Vector3.Distance(actual, preview) * 1000;
        if(!(shift <= 2)) throw new InvalidDataException($"{kind} palm moved {shift:F2} mm between preview and hold");
        if(every > 0) return DragFrames();
        if(rounded) {
            var held = FingerTurns(mine.Pose);
            float error = previewFingers.Zip(held, (a, b) => 2 * MathF.Acos(Math.Min(1, Math.Abs(Quaternion.Dot(a, b)))) * 180 / MathF.PI).Max();
            // These joints curl around local -Z. Measure the second joint, including on the thumb,
            // so turning a whole hand or bringing the thumb alongside the palm cannot pass as curl.
            var bends = held.Where((q, i) => i % 2 == 1).Select(q => MathF.IEEERemainder(2 * MathF.Atan2(-q.Z, q.W) * 180 / MathF.PI, 360)).ToArray();
            var detail = $"distal bends in degrees (index through thumb) {string.Join(", ", bends.Select(b => b.ToString("F1")))}, worst joint difference {error:F2}";
            if(!(error <= 1 && bends.Take(4).Count(b => b > 5) >= 3 && bends[4] > 2))
                throw new InvalidDataException($"Rounded cheek {detail}");
            return $"{shift:F2}, {detail}";
        }
        return shift.ToString("F2");

        string DragFrames() {
            var poser = h.Get("handPoser")!;
            var apply = poser.GetType().GetMethods(Headless.Any).Single(m => m.Name == "ApplyHandSet" && m.GetParameters().Length == 7);
            var followed = new List<nint>();
            object[] pose = [who.Address, Headless.Fit(hands, Headless.Kind("HandSlots")!)!, true, followed, true, false, false];
            var picker = h.Get("grabMesh")!;
            var slide = picker.GetType().GetMethod("SlideTouch", Headless.Any)!;
            var work = ((Array)Read(scene, "works")).GetValue(0)!;
            var done = work.GetType().GetProperty("Rests")!.GetMethod!.CreateDelegate<Func<bool>>(work);
            var foreground = new double[60 * fps];
            var complete = new double[foreground.Length];
            float low = actual.X, high = actual.X;
            // Repeat an 8 cm sweep across triangle boundaries. Build the pick outside the timed section.
            for(int i = -10 * fps; i < foreground.Length; i++) {
                Frame();
                var x = 2 * MathF.Sin(MathF.Tau * i / fps);
                var column = (int)MathF.Floor(x);
                var u = x - column;
                var index = tri + 2 * column + (u > .6f ? 1 : 0);
                var weights = u > .6f ? new Vector3(1 - u, .6f, u - .6f) : new Vector3(.4f, .6f - u, u);
                int corner = surface.Mesh.Point[surface.Mesh.Tri[index * 3]];
                object[] pick = [hold, surface.Cloud, corner, Activator.CreateInstance(hit.GetType(), surface.Mesh, index, weights, 1)!];
                followed.Clear();
                h["inBoneUpdate"] = true;
                long start = Stopwatch.GetTimestamp();
                if(i % every == 0) slide.Invoke(picker, pick);
                apply.Invoke(poser, pose);
                double front = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                // The game never waits. Here each sample includes one complete worker reply.
                while(!done()) {
                    if(Stopwatch.GetElapsedTime(start).TotalSeconds > 30) throw new TimeoutException("Drag worker");
                    Thread.Yield();
                }
                double total = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                h["inBoneUpdate"] = false;
                if(Headless.Field(work.GetType(), "Fault")!.GetValue(work) is Exception error) throw error;
                if(!h.Errors.IsEmpty) throw new InvalidDataException(h.Errors.First());
                if(i < 0) continue;
                foreground[i] = front;
                complete[i] = total;
                var at = Palm(mine.Pose).X;
                low = MathF.Min(low, at);
                high = MathF.Max(high, at);
            }
            if(!(high - low > .04f) || Read(hold, "Away") is true) throw new InvalidDataException($"Hand didn't follow the drag ({low} to {high})");
            static string Times(double[] ms) {
                Array.Sort(ms);
                return $"median {ms[ms.Length / 2]:F3}, p95 {ms[ms.Length * 95 / 100]:F3}, p99 {ms[ms.Length * 99 / 100]:F3}, max {ms[^1]:F3} ms";
            }
            return $"{foreground.Length} frames at {fps} fps, every {every}, palm span {(high - low) * 1000:F1} mm, foreground {Times(foreground)}, including worker {Times(complete)}";
        }

        Quaternion[] FingerTurns(hkaPose* pose) {
            static Quaternion Turn(hkQsTransformf t) => new(t.Rotation.X, t.Rotation.Y, t.Rotation.Z, t.Rotation.W);
            var names = (string[])Read(mine, "names");
            var result = new Quaternion[10];
            int i = 0;
            foreach(var digit in new[] { "hito", "naka", "kusu", "ko", "oya" })
                foreach(var joint in "ab") {
                    int bone = Array.IndexOf(names, $"j_{digit}_{joint}_l");
                    if(bone < 0) throw new InvalidDataException($"Missing finger joint {digit} {joint}");
                    int parent = pose->Skeleton->ParentIndices[bone];
                    var local = Quaternion.Inverse(Turn(pose->ModelPose.Data[parent])) * Turn(pose->ModelPose.Data[bone]);
                    var turn = Quaternion.Normalize(Quaternion.Inverse(Turn(pose->Skeleton->ReferencePose[bone])) * local);
                    if(!float.IsFinite(turn.LengthSquared())) throw new InvalidDataException($"Invalid finger joint {digit} {joint}");
                    result[i++] = turn;
                }
            return result;
        }

        void CheckContact(string when, Vector3 pad) {
            float gap = Vector3.Distance(pad, click);
            if(!(gap <= .020f && pad.Z <= click.Z + .005f))
                throw new InvalidDataException($"{kind} {when} missed by {gap * 1000:F1} mm, pad {pad}, click {click}");
        }

        Vector3 Palm(hkaPose* pose) {
            var bone = pose->ModelPose.Data[wrist];
            var (q, p) = (bone.Rotation, bone.Translation);
            return new Vector3(p.X, p.Y, p.Z) + Vector3.Transform(palm, new Quaternion(q.X, q.Y, q.Z, q.W));
        }

        object Hold(bool ghost) {
            var hand = Headless.New("HandHold", ("Side", 0), ("Actor", on.Address), ("Zone", zone), ("HasTarget", true),
                ("SurfaceWorld", click), ("OutwardWorld", -Vector3.UnitZ), ("UpWorld", Vector3.UnitY), ("Size", .1f),
                ("ClickedCloud", surface.Cloud), ("ClickedVertex", vertex), ("ClickedHit", hit), ("Weight", ghost ? 1f : 0f),
                ("PreviewFrom", click), ("PreviewStep", .1f), ("PreviewWrapNow", true));
            hands.SetValue(hand, 0);
            if(paired) {
                int other = tri - 18;
                var point = offset + surface.Mesh.RestAt(other, bary);
                var otherHit = Activator.CreateInstance(Headless.Kind("SurfaceHit")!, surface.Mesh, other, bary, 1)!;
                hands.SetValue(Headless.New("HandHold", ("Side", 1), ("Actor", on.Address), ("Zone", zone), ("HasTarget", true),
                    ("SurfaceWorld", point), ("OutwardWorld", -Vector3.UnitZ), ("UpWorld", Vector3.UnitY), ("Size", .1f),
                    ("ClickedCloud", surface.Cloud), ("ClickedVertex", surface.Mesh.Point[surface.Mesh.Tri[other * 3]]),
                    ("ClickedHit", otherHit), ("Weight", ghost ? 1f : 0f), ("PreviewFrom", point), ("PreviewStep", .1f)), 1);
            }
            return hand;
        }

        (Vector3 Palm, object? Answer) Preview() {
            var data = new hkQsTransformf[mine.Pose->ModelPose.Length];
            for(int i = 0; i < 8; i++) {
                Frame();
                var copy = *mine.Pose;
                new ReadOnlySpan<hkQsTransformf>(copy.ModelPose.Data, data.Length).CopyTo(data);
                fixed(hkQsTransformf* storage = data) {
                    copy.ModelPose.Data = storage;
                    var view = Headless.View(Pointer.Box(&copy, typeof(hkaPose*)), copy: true);
                    h.Call("arms.BeginArmGhost");
                    var mesh = Headless.New("GhostMesh");
                    h.Call("ghostPoser.PoseGhost", view, who.Address, hands, new List<nint>(), mesh, .1f);
                    if(!((Task)Read(arms, "armSearching")).Wait(TimeSpan.FromSeconds(30))) throw new TimeoutException("Arm preview");
                    var status = Read(arms, "GhostNow");
                    if((bool)Read(status, "Waits")) continue;
                    var search = ((Array)Read(arms, "armAsked")).GetValue(0)!;
                    var answer = Read(search, "Answer");
                    if((bool)Read(answer, "Held") == blocked || (bool)Read(status, "Far") != blocked || (int)Read(mesh, "Count") == 0)
                        throw new InvalidDataException($"Unexpected preview for {kind} at {distance} m, {status}");
                    if(rounded) previewFingers = FingerTurns(&copy);
                    return (Palm(&copy), answer);
                }
            }
            throw new InvalidDataException("No preview answer");
        }

        void Frame() {
            mine.Stand();
            theirs.Stand();
            Headless.Kind("Presence")!.GetMethod("Begin", Headless.Any)!.Invoke(null, ["replay"]);
            h.Call("BoneUpdate");
            h["lastDt"] = h["lastDtReal"] = 1f / fps;
        }

        object Body(Figure figure) {
            clouds[figure.Address] = surface.Cloud;
            var names = ((string[])Read(figure, "names")).ToList();
            var view = Headless.View(Pointer.Box(figure.Pose, typeof(hkaPose*)));
            var rig = Headless.Kind("Skeletons")!.GetMethod("Of", Headless.Any, [view.GetType()])!.Invoke(null, [view]);
            var parents = new ReadOnlySpan<short>(figure.Pose->Skeleton->ParentIndices.Data, names.Count).ToArray().Select(p => (int)p).ToList();
            var rest = names.Select(n => Matrix4x4.CreateFromQuaternion(figure.TurnOf(n)) * Matrix4x4.CreateTranslation(figure.At(n) - figure.World(default))).ToArray();
            var made = Headless.Kind("Arms")!.GetMethod("MakeArmBody", Headless.Any)!.Invoke(null,
                [surface.Mesh, rig, names.Count, Array.Empty<(int, int)>(), names, parents, rest, new[] { 0 }])!;
            ((IDictionary)Read(arms, "armBodies"))[figure.Address] = made;
            return made;
        }
    }

    // Keep the plane for depth checks. The rounded variant places a sphere under the same click.
    private static (object Cloud, SurfaceMesh Mesh, int Triangle) Patch(string kind, bool rounded) {
        var cloud = Headless.New("SkinCloud", ("Done", true));
        var names = (List<string>)Read(cloud, "BoneNames");
        names.Add("n_root");
        ((IDictionary)Read(cloud, "Rest"))["n_root"] = (Vector3.Zero, Quaternion.Identity, Vector3.One);
        var points = (IList)Read(cloud, "Vertices");
        var source = new SurfaceSource();
        var zone = Convert.ToByte(Enum.Parse(Headless.Kind("ZoneKind")!, kind));
        const int columns = 21;
        for(int y = 0; y < 21; y++) for(int x = 0; x < columns; x++) {
            var p = new Vector3((x - 10) * .02f, .72f + y * .02f, -.08f);
            var normal = -Vector3.UnitZ;
            if(rounded) {
                var centre = new Vector3(.086f, .932f, .02f);
                normal = Vector3.Normalize(p - centre);
                p = centre + .10f * normal;
            }
            int i = source.AddVertex(p, [0], [255], zone, 4, 255, true, 0, points.Count);
            points.Add(Headless.New("SkinVertex", ("Rest", p), ("RestNormal", normal), ("Weights", new[] { 1f }),
                ("Bones", new[] { 0 }), ("PartBone", "n_root"), ("Index", i), ("Kind", kind), ("Area", "Hips"), ("OwnSkin", true)));
            if(x == 0 || y == 0) continue;
            source.AddTri(i - columns - 1, i - 1, i);
            source.AddTri(i - columns - 1, i, i - columns);
        }
        var mesh = SurfaceMesh.Build(source, _ => null);
        var pick = Headless.New("SurfacePick", ("mesh", mesh), ("boneNames", names));
        var landing = Headless.New("SurfaceLanding", ("mesh", mesh), ("cloud", cloud));
        Headless.Set(cloud, "Built", Headless.New("BuiltSurface", ("Mesh", mesh), ("Pick", pick), ("Landing", landing),
            ("PointToSurface", Enumerable.Range(0, points.Count).ToArray()), ("Outside", new OuterSurface(mesh))));
        return (cloud, mesh, (10 * (columns - 1) + 14) * 2);
    }
}
