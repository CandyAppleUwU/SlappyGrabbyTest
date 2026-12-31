using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Numerics;
using System.Runtime.InteropServices;
using Ape.Fixtures;
using Ape.Posing;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Graphics.Scene;
using FFXIVClientStructs.Havok.Animation.Rig;
using FFXIVClientStructs.Havok.Common.Base.Math.QsTransform;
using GameObject = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;

namespace GrabbySlappy.Tests;

internal static unsafe partial class Program {
    // Let the kiss set its own pace. The weight takes longer to come in on the knees.
    private static Action StartKiss(bool legs) {
        h.Going("Kisses", "", [new object?[] { Me.Address, Pal.Address, -2, Vector2.Zero, legs ? 0 : 16 }]);
        var sounds = h.Its("soundPlayer");
        return () => h.Call("kissing.PoseKisses", sounds);
    }

    private static T Meeting<T>(string field) {
        var meeting = ((IDictionary)h.Get("kissing.kissShares")!)[Me.Address]!;
        return (T)Headless.Field(meeting.GetType(), field)!.GetValue(meeting)!;
    }

    private static void AnimatedKiss(bool seated) {
        var two = new Two(apart: .22f);
        var me = (Character*)Me.Address;
        var mode = me->Mode;
        try {
            if(seated) me->Mode = CharacterModes.InPositionLoop;
            (h["animationSync.animHeld"], h["animationSync.animHeldAt"]) = (new[] { Me.Address, Pal.Address }, Environment.TickCount64 + 60000);
            var kiss = StartKiss(true);
            var body = from who in new[] { two.Mine, two.Theirs }
                       from bone in new[] { "n_hara", "j_sebo_a", "j_sebo_b", "j_sebo_c", "j_asi_d_l", "j_asi_d_r" }
                       select (who.At(bone), who.TurnOf(bone));
            var moved = false;
            two.Go(60, t => {
                t.Theirs.Go(At(0, .04f * MathF.Sin(t.Frame * .1f), .22f), 180);
                var before = body.ToArray();
                kiss();
                moved |= !before.SequenceEqual(body);
            });
            var after = Vector3.Distance(two.Mine.Lip(), two.Theirs.Lip());
            two.Mine.Stand();
            two.Theirs.Stand();
            var unposed = Vector3.Distance(two.Mine.Lip(), two.Theirs.Lip());
            Check($"a paired animation keeps both bodies as the mouths draw closer, seated {seated}", !moved && after < unposed * .5f,
                $"body moved {moved}, gap {unposed * 1000:F1} to {after * 1000:F1} mm");

            // Carry the lips through exact contact. Facing along the closing gap used to drop the kiss, then reverse it.
            two.Theirs.Go(At(0, 0, .22f), 180);
            var first = two.Frame;
            var contact = .22f;
            var landed = true;
            float jump = 0, gap = 0;
            Vector3 lastMine = default, lastTheirs = default;
            two.Go(21, t => {
                var frame = t.Frame - first;
                if(frame == 0) contact -= Mouth(Pal.Address)!.Value.Z - Mouth(Me.Address)!.Value.Z;
                t.Theirs.Go(At(0, 0, contact + (10 - frame) * .001f), 180);
                landed &= KissAt(t, 1, Vector2.Zero, true) != null;
                var mine = t.Mine.At("j_kao");
                var theirs = t.Theirs.At("j_kao");
                if(frame > 0) jump = MathF.Max(jump, MathF.Max(Vector3.Distance(mine, lastMine), Vector3.Distance(theirs, lastTheirs)));
                (lastMine, lastTheirs) = (mine, theirs);
                gap = MathF.Max(gap, Vector3.Distance(t.Mine.Lip(), t.Theirs.Lip()));
            });
            Check($"a held kiss as the animated lips cross, seated {seated}", landed && jump < .005f && gap < .02f,
                $"landed {landed}, worst head step {jump * 1000:F1} mm, lips {gap * 1000:F1} mm apart");

            two.Go(1, t => {
                var before = body.ToArray();
                var met = KissAt(t, 1, new Vector2(8, 3), true);
                Check($"manual tilt keeps the animated bodies still, seated {seated}", met != null && before.SequenceEqual(body), "missed or moved");
            });
            if(!seated) {
                h["animationSync.animHeld"] = new[] { Me.Address };
                two.Theirs.Go(At(0, 0, .42f), 180);
                two.Go(90, _ => kiss());
                Check("sharing resumes when the pair is released", Meeting<bool>("Ok"), "still held");
            }
        } finally { me->Mode = mode; }
    }

    private static void SharedKisses() {
        AnimatedKiss(true);
        AnimatedKiss(false);
        foreach(var (mine, theirs, seated) in new[] {
            (false, false, false), (true, false, false), (false, true, false), (true, true, false), (true, true, true)
        }) {
            var two = new Two(1f, .9f);
            h["KissCrouch"] = mine;
            h.Put("remotes", "pair", Headless.New("RemotePlayer", ("Owner", Pal.Address), ("KissCrouch", theirs)));
            var kiss = StartKiss(mine);
            var other = (Character*)Pal.Address;
            var mode = other->Mode;
            try {
                if(seated) other->Mode = CharacterModes.InPositionLoop;
                var moved = false;
                void Pose(Two t) {
                    kiss();
                    foreach(var ((who, bone), at) in t.Standing)
                        if(!(who == t.Mine ? mine : theirs && !seated) && who.At(bone) != at) moved = true;
                }
                two.Go(100, Pose);
                var a = GlideOf(two.Mine);
                var b = GlideOf(two.Theirs);
                var what = $"a kiss, legs {mine} / {theirs}, seated {seated}";
                Check(what, !moved && (a.Progress > 0) == mine && (b.Progress > 0) == (theirs && !seated),
                    $"moved {moved}, glides {a.Progress} / {b.Progress}");
                Check($"{what}, shared only on their feet", Meeting<bool>("Ok") == !seated, $"shared {Meeting<bool>("Ok")}");
                if(seated) continue;

                var found = Meeting<object>("Found");
                ReachPosture? Chosen(string side) => ((ReachState)Headless.Field(found.GetType(), side)!.GetValue(found)!).Posture;
                // (the distance between the knees comes with the legs, not with the choice)
                Check($"{what}, both as chosen", Chosen("First") == a.Posture with { KneeWidth = null } && Chosen("Second") == b.Posture with { KneeWidth = null },
                    $"chose {Chosen("First")} / {Chosen("Second")}, drew {a.Posture} / {b.Posture}");
                var first = Meeting<int>("Made");
                var steady = true;
                var gap = 0f;
                two.Go(200, t => {
                    Pose(t);
                    gap = MathF.Max(gap, Vector3.Distance(t.Mine.Lip(), t.Theirs.Lip()));
                    steady &= GlideOf(t.Mine) is { Releasing: false } left && left.Posture == a.Posture &&
                        GlideOf(t.Theirs) is { Releasing: false } right && right.Posture == b.Posture;
                });
                Check($"{what}, 200 frames still", !moved && steady && Meeting<int>("Made") == first,
                    $"moved {moved}, same posture {steady}, chosen at {first} then {Meeting<int>("Made")}");
                Check($"{what}, both mouths stay together", gap <= .02f, $"{gap * 1000:F1} mm apart");
                other->Mode = CharacterModes.InPositionLoop;
                two.Go(1, _ => kiss());
                Check($"{what}, the other sits down in place", !Meeting<bool>("Ok"), "still sharing");
            } finally { other->Mode = mode; }
        }
    }

    // kiss-before <old dll> <recording> <new file>
    // kiss                  <recording> <same file>
    private static int RecordedKisses(string folder, string file, bool before) {
        using var recording = Fixture.Load(folder);
        using var write = before ? new BinaryWriter(File.Open(file, FileMode.CreateNew)) : null;
        using var read = before ? null : new BinaryReader(File.OpenRead(file));
        if(recording.Bodies.Count == 0) throw new InvalidDataException("no bodies");
        foreach(var actor in recording.Bodies)
            foreach(var (mine, theirs) in new[] { (1f, 1f), (1.12f, .88f), (.6f, 1.6f), (1.6f, .6f) }) {
                var key = FormattableString.Invariant($"{recording.Header.StartedUtc} {actor.Gen} {actor.Entry.RigHash} {actor.Loaded} {mine} {theirs}");
                write?.Write(key);
                if(read != null && read.ReadString() != key) throw new InvalidDataException("different recording or heights");
                Console.WriteLine($"{recording.Header.Label}, body {actor.Gen}, scales {mine} / {theirs}");
                ReplayKiss(actor, mine, theirs, read, write);
            }
        if(read != null && read.BaseStream.Position != read.BaseStream.Length) throw new InvalidDataException("unused kiss frames");
        return failed == 0 ? 0 : 1;
    }

    // Keep the game's main bones and the four lip joints on the separate face that follows the head.
    private sealed class KissReplay {
        private readonly hkaPose* pose, face;
        private readonly FixtureTransform root;
        private readonly int[] lips, watch;
        private readonly Vector3[] last = new Vector3[4], idle = new Vector3[4], animated = new Vector3[4];
        private readonly List<float> hips = [], knees = [], head = [];
        private float jump;

        internal KissReplay(FixtureBody actor, Figure figure, float size) {
            var skeleton = ((CharacterBase*)((GameObject*)figure.Address)->DrawObject)->Skeleton;
            skeleton->Transform.Scale = Vector3.One * size;
            root = new((Vector3)skeleton->Transform.Position, skeleton->Transform.Rotation, (Vector3)skeleton->Transform.Scale);
            var bones = actor.Bones.Take(actor.MainBones).ToArray();
            pose = (hkaPose*)Figure.Make(bones.Select(b => (b.Name, b.Parent, Vector3.Zero, Quaternion.Identity)).ToArray()).Pose;
            for(var i = 0; i < bones.Length; i++) pose->Skeleton->ReferencePose.Data[i] = Recorded(bones[i].Local!.Value);
            watch = new[] { "n_hara", "j_asi_b_l", "j_asi_b_r", "j_kao" }.Select(name => Array.FindIndex(bones, b => b.Name == name)).ToArray();
            if(watch.Contains(-1)) throw new InvalidDataException("incomplete body");
            skeleton->PartialSkeletons[0].HavokPoses[0] = (ulong)pose;
            skeleton->PartialSkeletons[1].ConnectedParentBoneIndex = (short)watch[3];
            face = skeleton->PartialSkeletons[1].GetHavokPose(0);
            lips = new int[face->Skeleton->Bones.Length];
            for(var i = 1; i < lips.Length; i++) {
                var name = face->Skeleton->Bones[i].Name.String;
                lips[i] = Enumerable.Range(actor.MainBones, actor.Bones.Count - actor.MainBones).First(j => actor.Bones[j].Name == name);
            }
        }

        internal void Load(FixtureRecord record, int slot) {
            if(!record.Has("in") || !record.InSync("in")) throw new InvalidDataException($"unreadable pose at {record.Index}");
            for(var i = 0; i < pose->ModelPose.Length; i++) pose->ModelPose.Data[i] = Recorded(record.Bone(slot, i));
            face->ModelPose.Data[0] = pose->ModelPose[watch[3]];
            for(var i = 1; i < lips.Length; i++) face->ModelPose.Data[i] = Recorded(record.Bone(slot, lips[i]));
            for(var i = 0; i < watch.Length; i++) animated[i] = At(i);
        }

        private Vector3 At(int i) => root.Apply(Position(pose->ModelPose[watch[i]]));

        internal Vector3 Mouth() {
            var sum = Vector3.Zero;
            for(var i = 1; i < lips.Length; i++) sum += Position(face->ModelPose[i]);
            return root.Apply(sum / (lips.Length - 1));
        }

        internal byte[] Snapshot() {
            static ReadOnlySpan<byte> Bytes(hkaPose* p) => MemoryMarshal.AsBytes(new ReadOnlySpan<hkQsTransformf>(p->ModelPose.Data, p->ModelPose.Length));
            return [.. Bytes(pose), .. Bytes(face)];
        }

        internal void Compare(int tick, BinaryReader? read, BinaryWriter? write) {
            for(var i = 0; i < watch.Length; i++) {
                var at = At(i);
                if(!float.IsFinite(at.LengthSquared())) throw new InvalidDataException($"kiss frame {tick}, bone {watch[i]}");
                if(write != null) { write.Write(at.X); write.Write(at.Y); write.Write(at.Z); }
                if(read != null) {
                    var was = new Vector3(read.ReadSingle(), read.ReadSingle(), read.ReadSingle());
                    (i == 0 ? hips : i == 3 ? head : knees).Add(1000 * Vector3.Distance(was, at));
                }
                if(tick > 0) jump = MathF.Max(jump, 1000 * (Vector3.Distance(at, last[i]) - Vector3.Distance(animated[i], idle[i])));
                (last[i], idle[i]) = (at, animated[i]);
            }
        }

        internal void Report(string who) {
            Console.WriteLine($"    {who}, worst step beyond the idle {jump:F2} mm");
            if(hips.Count == 0) return;
            Console.WriteLine($"    median / worst mm, hips {LegErrors.MiddleAndWorst(hips)}, knees {LegErrors.MiddleAndWorst(knees)}, head {LegErrors.MiddleAndWorst(head)}");
            Check($"{who} eases into the kiss", jump <= 35, $"{jump:F2} mm beyond the idle");
        }
    }

    private static void ReplayKiss(FixtureBody actor, float mine, float theirs, BinaryReader? read, BinaryWriter? write) {
        var two = new Two();
        h["lastDt"] = Dt;
        h.Put("stances.legStandDrop", Me.Address, 0f, Pal.Address, 0f);
        var a = new KissReplay(actor, two.Mine, mine);
        var b = new KissReplay(actor, two.Theirs, theirs);
        var slot = actor.SlotOf("in");
        var end = actor.Loaded - 1;
        if(end < 1) throw new InvalidDataException("no idle to compare");
        Headless.Kind("Presence")!.GetMethod("Begin", Headless.Any)!.Invoke(null, ["test"]);
        var frame = Headless.Kind("Skeletons")!.GetMethod("BoneUpdate", Headless.Any)!.CreateDelegate<Action>();
        var kiss = StartKiss(true);
        var gaps = new List<float>();
        const int settled = 120;
        (ReachPosture, ReachPosture) firstPose = default;
        var changed = -1;
        // Two copies facing one another, at different times in the idle. Turn back at either end without a seam.
        for(var tick = 0; tick < Math.Max(settled + 200, actor.Loaded); tick++) {
            int i = end - Math.Abs(end - tick % (2 * end));
            a.Load(actor.Record(i), slot);
            b.Load(actor.Record(end - i), slot);
            if(tick == 0) {
                var first = a.Snapshot();
                var second = b.Snapshot();
                TimeMeeting(h.Its("kissing"), frame);
                Check("neither pose changed by the search", first.SequenceEqual(a.Snapshot()) && second.SequenceEqual(b.Snapshot()), "a body or face changed");
            }
            frame();
            kiss();
            a.Compare(tick, read, write);
            b.Compare(tick, read, write);
            if(tick < settled) continue;
            gaps.Add(1000 * Vector3.Distance(a.Mouth(), b.Mouth()));
            var posture = (GlideOf(two.Mine).Posture, GlideOf(two.Theirs).Posture);
            if(tick == settled) firstPose = posture;
            else if(changed < 0 && posture != firstPose) changed = tick;
        }
        a.Report("kisser");
        b.Report("partner");
        gaps.Sort();
        var median = (gaps[(gaps.Count - 1) / 2] + gaps[gaps.Count / 2]) / 2;
        Console.WriteLine($"    settled lips, median / worst mm {median:F2} / {gaps[^1]:F2}");
        if(read != null) {
            Check("the idle keeps both postures", changed < 0, $"changed at frame {changed}");
            Check("the median lip gap is within 1 cm", median <= 10, $"{median:F2} mm apart");
            Check("the lips stay within 2 cm", gaps.All(mm => mm <= 20), $"{gaps[^1]:F2} mm apart");
        }
    }

    // Bind once so the timer includes neither reflection nor boxing the answer. Count the whole search
    // even if it takes more than one frame, and keep the worst frame separately.
    private static void TimeMeeting(object kissing, Action frame) {
        frame();
        var find = kissing.GetType().GetMethod("KissShare", Headless.Any)!;
        var call = Expression.Call(Expression.Constant(kissing), find, Expression.Constant(Me.Address), Expression.Constant(Pal.Address),
            Expression.Constant(Mouth(Me.Address)!.Value), Expression.Constant(Mouth(Pal.Address)!.Value), Expression.Constant(true));
        var share = Expression.Lambda<Func<bool>>(Expression.Property(call, "Ok")).Compile();
        var times = new List<long>();
        long worst = 0, bytes = 0;
        int longest = 0;
        for(var run = -10; run < 31; run++) {
            // Let the answer expire. Keep the two pose buffers warm as in the game.
            for(var i = 0; i < 30; i++) frame();
            long total = 0;
            int frames = 0;
            bool done;
            do {
                if(++frames > 30) throw new InvalidDataException("no shared meeting after 30 frames");
                frame();
                var before = GC.GetAllocatedBytesForCurrentThread();
                var start = Stopwatch.GetTimestamp();
                done = share();
                var elapsed = Stopwatch.GetTimestamp() - start;
                if(run < 0) continue;
                total += elapsed;
                worst = Math.Max(worst, elapsed);
                bytes = Math.Max(bytes, GC.GetAllocatedBytesForCurrentThread() - before);
            } while(!done);
            if(run >= 0) {
                times.Add(total);
                longest = Math.Max(longest, frames);
            }
        }
        ((IDictionary)h.Get("kissing.kissShares")!).Clear();
        times.Sort();
        static double Ms(long ticks) => 1000d * ticks / Stopwatch.Frequency;
        Console.WriteLine($"    search, median {Ms(times[times.Count / 2]):F3} ms, at most {longest} frames, worst frame {Ms(worst):F3} ms, at most {bytes} B/frame");
    }
}
