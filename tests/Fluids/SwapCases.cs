using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using Dalamud.Game.ClientState.Objects.SubKinds;
using FFXIVClientStructs.FFXIV.Client.Graphics.Scene;
using FFXIVClientStructs.Havok.Animation.Rig;
using FFXIVClientStructs.Havok.Common.Base.Math.QsTransform;
using GameObjectStruct = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;
using Skeleton = FFXIVClientStructs.FFXIV.Client.Graphics.Render.Skeleton;
using static GrabbySlappy.Tests.Program;

namespace GrabbySlappy.Tests;

/// <summary>What lands on a pair here, and their own set of it coming a while later: what's drawn on them, frame by frame.</summary>
internal static unsafe class SwapCases {
    private const float Step = 1 / 60f;
    private const int Across = 50;   // (their skin's a flat sheet: points a row, a centimetre apart. What's sent goes by a spot 15 cm off - KeptAnchor.WireRest)
    private const uint Owner = 0x10000003;
    private static readonly nint[] Slots = [20, 21, 22, 23, 24, 25];
    private static readonly IPlayerCharacter me = Headless.Someone("Testa Probe", 0, default), pal = Headless.Someone("Proba Secunda", 2, default);
    private static readonly IPlayerCharacter[] stands = [.. Enumerable.Range(0, 6).Select(i => Headless.Someone("", 20 + i * 2, default))];
    private static readonly hkaPose*[] bones = new hkaPose*[6];
    private static readonly Skeleton*[] roots = new Skeleton*[6];
    private static Skeleton* palRoot, mine;

    private static Headless h = null!;
    private static object skin = null!;
    private static string look = "";
    private static double now;
    private static int version;
    private static Vector3 walk;
    private static List<(Vector3[] Blobs, Vector3[][] Strands)> seen = [];

    private static void Run() {
        Headless.Asked(typeof(hkaPose), "AccessBoneModelSpace", StandInBonesCases.ModelBoneAt);
        Headless.Asked(typeof(hkaPose), "GetSyncedPoseModelSpace", (nint)(delegate* unmanaged<hkaPose*, nint>)&KeptDrawCases.Synced);
        var place = (nint*)NativeMemory.AllocZeroed(16);
        *place = (nint)NativeMemory.AllocZeroed(0x1000);
        Headless.Asked(typeof(CameraManager), "Instance", (nint)place);
        var camera = (Camera*)NativeMemory.AllocZeroed((nuint)sizeof(Camera));
        CameraManager.Instance()->Cameras[0] = camera;
        ((FFXIVClientStructs.FFXIV.Client.Graphics.Scene.Object*)camera)->Position = new Vector3(100, 6, 83);
        mine = GroupCases.Drawn(me.Address, new(99, 5, 80));
        StandInBonesCases.Make(pal.Address, out var pose, out _);
        palRoot = GroupCases.Drawn(pal.Address, default);
        palRoot->PartialSkeletons->HavokPoses[0] = (ulong)pose;
        for(var i = 0; i < pose->ModelPose.Length; i++) { ref var b = ref pose->ModelPose.Data[i]; b.Rotation.W = b.Scale.X = b.Scale.Y = b.Scale.Z = 1; }
        ((GameObjectStruct*)me.Address)->EntityId = 0x10000001;
        ((GameObjectStruct*)pal.Address)->EntityId = Owner;
        for(var i = 0; i < 6; i++) {
            StandInBonesCases.Make(stands[i].Address, out bones[i], out roots[i]);
            for(var k = 0; k < bones[i]->Skeleton->ReferencePose.Length; k++) { ref var rest = ref bones[i]->Skeleton->ReferencePose.Data[k]; rest = default; rest.Rotation.W = 1; }
        }
        try {
            foreach(var late in new[] { 1.5, 6 }) foreach(var pace in new[] { 0f, 1.6f }) {
                Fresh(pace);
                Lands(Blob(20, 20));
                Frames(late);
                Sent(Blob(24, 20));
                Frames(9);
                Says($"a drop, theirs 4 cm off {late} s later{(pace > 0 ? ", walking" : "")}", s => s.Blobs, Spot(24, 20));

                Fresh(pace);
                Lands(Strand(20, 20));
                Frames(late);
                Sent(Strand(23, 21));
                Frames(9);
                Says($"a strand, theirs 3 cm off {late} s later{(pace > 0 ? ", walking" : "")}", s => s.Strands.Select(x => x[2]), Spot(27, 21));
            }

            Fresh();
            Lands(Strand(20, 20));
            Frames(5);
            Sent(Blob(40, 40));
            Frames(3);
            Sent(Blob(40, 40), Strand(23, 21));
            Frames(5);
            Says("a strand that hasn't settled there yet as their set goes out", s => s.Strands.Select(x => x[2]), Spot(27, 21));

            Fresh();
            Sent(Blob(40, 40));
            Frames(1);
            var usual = Garbage();
            var flying = ((Array)h.Get("shots.cumStrands")!).GetValue(0)!;
            Headless.Set(flying, "On", true);
            Headless.Set(((Array)flying.GetType().GetField("P")!.GetValue(flying)!).GetValue(0)!, "State", 2);
            Headless.Set(((Array)flying.GetType().GetField("P")!.GetValue(flying)!).GetValue(0)!, "Actor", pal.Address);
            Sent(Blob(40, 40), Strand(23, 21));
            Frames(3);
            Check("a set that waits is asked about every frame: nothing made for that", Garbage() <= usual, (usual, Garbage()));
            seen.Clear();
            Headless.Set(flying, "On", false);
            Lands(Strand(20, 20));
            Frames(9);
            Says("a strand still swinging here as their set of it comes", s => s.Strands.Select(x => x[2]), Spot(27, 21));

            Fresh();
            Lands(Strand(5, 5));
            Frames(5);
            Sent(Strand(35, 45));
            Frames(5);
            Check("a strand of a pair on an older version, somewhere else there: theirs in its place, never both", seen.All(s => s.Strands.Length == 1) && Near(seen[^1].Strands[0][2], Spot(39, 45)), string.Join(" ", seen.Select(s => s.Strands.Length).Distinct()));

            // (three in a row: the first drop's time is up while the last strand's still coming)
            Fresh();
            Sent(Blob(40, 40));
            Frames(1);
            Lands(Blob(20, 20));
            Frames(28.5);
            Lands(Strand(5, 5));
            Frames(.5);
            Sent(Blob(40, 40), Blob(22, 20), Strand(6, 5));
            Frames(9);
            seen.RemoveRange(0, 60);
            Check("what landed here stays till the set that has it is on, however long that waits", seen.All(s => s.Blobs.Length == 2), string.Join(" ", seen.Select(s => s.Blobs.Length).Distinct()));

            Fresh();
            Lands(Blob(20, 20));
            Lands(Strand(5, 5));
            Frames(6);
            Sent(look[..^1] + (look[^1] == '0' ? '1' : (char)(look[^1] - 1)), Blob(22, 20), Strand(6, 5));
            Frames(3);
            Check("a colour a shade off, as it's rounded on its way: not gone till it's made anew", seen.All(s => s.Blobs.Length == 1 && s.Strands.Length == 1), string.Join(" ", seen.Select(s => (s.Blobs.Length, s.Strands.Length)).Distinct()));

            foreach(var (what, ago, streak, all) in new[] { ("shot before that came: taken for theirs", .7, 1.4f, 2), ("shot after: stays beside it", .3, 1.4f, 3), ("shot after, nearly as long: stays too", .3, 1.2015f, 3), ("shot after, a hair off as long: stays too", .3, 1.2009f, 3), ("shot after, a hitch here, and the same shot: one of it", .3, 1.2f, 2) }) {
                Fresh();
                Lands(Blob(5, 5));
                Sent(Blob(20, 20));
                Frames(.5);
                Lands(Blob(24, 20, now - ago, streak));
                Frames(4);
                Check($"a drop lands close by theirs while their set waits, {what}", seen[^1].Blobs.Length == all, seen[^1].Blobs.Length);
            }
            foreach(var (what, late) in new[] { ("while their set of it waits", 1.5), ("when theirs is on them already", 4) }) {
                Fresh();
                Lands(Blob(5, 5));
                Sent(Blob(20, 20), Strand(20, 40));
                Frames(late);
                Lands(Blob(24, 20, now - .3));
                Lands(Strand(23, 41));
                Frames(1);
                if(late > 3) Sent(Blob(20, 20), Strand(20, 40), Blob(40, 5, 0, 1.4f));
                Frames(3.5);
                Check($"the same shots only {late} s later here, {what}: one of each", seen[^1].Blobs.Length == 2 && seen[^1].Strands.Length == 1, (seen[^1].Blobs.Length, seen[^1].Strands.Length));
            }
            foreach(var (what, ago, all) in new (string, double, int)[] { ("the same shot", 3, 1), ("a minute old", 60, 2), ("of another colour", 3, 2), ("not to be seen here, under something worn", 3, 2),
                                                                         ("another body's", 3, 2), ("its own shot landed here already", 3, 2) }) {
                Fresh();
                Sent(Blob(20, 20));
                Frames(ago);
                var theirs = On()[0];
                if(all == 2 && what[0] == 'n') { Headless.Set(theirs, "Vertex", -1); Headless.Set(theirs, "Read", Read); }
                if(what.EndsWith("colour")) Headless.Set(theirs, "Look", "cumshot/silver|20ff20");
                if(what.EndsWith("body's")) Headless.Set(theirs, "Race", (ushort)201);
                if(what.StartsWith("its own")) { Lands(Blob(22, 20, now - .3)); Frames(.1); }
                Lands(Blob(24, 20, now - .3));
                Check($"theirs on them, {what}, and one just like it lands: {(all == 1 ? "one of it" : "both")}", On().Length == all, On().Length);
            }
            foreach(var (many, frames) in new[] { (10, 1), (90, 1), (90, 2), (200, 3) }) {
                Fresh();
                Sent([.. Enumerable.Range(0, many - 1).Select(i => Blob(30 + i % 10 * 2, i / 10 * 5, 0, 1.4f)), Blob(20, 20)]);
                Frames(Step * frames);
                Lands(Blob(24, 20, now - .3));
                Frames(1);
                Check($"{many} of theirs just on them, not all put on their places yet, and the last of them lands late, {frames} frames on: once", On().Length == many, On().Length);
            }
            foreach(var many in new[] { 1, 90 }) {
                Fresh();
                Sent([.. Enumerable.Range(0, many - 1).Select(i => Blob(30 + i % 10 * 2, i / 10 * 5, 0, 1.4f)), Blob(20, 20)]);
                var points = ((IEnumerable)Headless.Field(skin.GetType(), "Vertices")!.GetValue(skin)!).Cast<object>().Where((_, i) => i % Across < 24).ToArray();
                foreach(var p in points) Headless.Set(p, "OwnSkin", false);
                Frames(Step);
                Lands(Blob(24, 20, now - .3));
                Frames(1);
                Check($"{many} of theirs just on them, the last under something worn here, and that one lands late beside it: to be seen", On().Count(b => (int)Headless.Field(b.GetType(), "Vertex")!.GetValue(b)! >= 0) == many,
                    On().Count(b => (int)Headless.Field(b.GetType(), "Vertex")!.GetValue(b)! >= 0));
                foreach(var p in points) Headless.Set(p, "OwnSkin", true);
            }
            Fresh();
            Lands(Blob(21, 20, 0, 1.3f));
            Sent(Blob(17, 20, 0, 1.3f), Blob(20, 20));
            Frames(.5);
            Lands(Blob(23, 20, now - .3));
            Frames(4);
            Check("two close by each other, the wrong one nearer: each its own", seen[^1].Blobs.Length == 2, seen[^1].Blobs.Length);

            foreach(var (what, wide, all) in new[] { ("the same shot", 1f, 1), ("another", 1.2f, 2) }) {
                Fresh();
                var strand = Strand(20, 20);
                Headless.Set(strand, "ShotAt", now + .1);
                Headless.Set(((Array)strand.GetType().GetField("P")!.GetValue(strand)!).GetValue(1)!, "Width", wide);
                Lands(Blob(45, 45));
                Sent(Strand(23, 21));
                Frames(.5);
                Lands(strand);
                Frames(4);
                Check($"a strand that came out here after theirs came, {what}: {all}", seen[^1].Strands.Length == all, seen[^1].Strands.Length);
            }

            Fresh();
            Sent(Blob(20, 20), Blob(30, 30));
            Frames(1);
            Lands(Blob(5, 5));
            Sent(Blob(20, 20));
            Frames(.5);
            Lands(Blob(40, 5));
            version = 0;
            Sent(Blob(20, 20), Blob(30, 30));
            Frames(32);
            Check("theirs back to the set that's on, while another waited: what landed here goes after its half a minute all the same", seen[^1].Blobs.Length == 2, seen[^1].Blobs.Length);

            Fresh();
            Sent(Blob(20, 20), Blob(30, 30));
            Frames(1);
            var bodyWas = ((GameObjectStruct*)pal.Address)->DrawObject;
            ((GameObjectStruct*)pal.Address)->DrawObject = null;
            Frames(4);
            Sent(Blob(20, 20), Blob(35, 35));
            Frames(2);
            ((GameObjectStruct*)pal.Address)->DrawObject = bodyWas;
            mine->Transform.Position = new Vector3(73, 5, 80);
            Frames(1);
            mine->Transform.Position = new Vector3(99, 5, 80);
            Check("their body's gone six seconds, a new set of theirs in the middle: off them, as without it", seen[^1].Blobs.Length == 0, seen[^1].Blobs.Length);

            h.Call("shots.Throw", me.Address, Vector3.Zero, Vector3.Zero, 1f, 0f, 77.0, new Random(1));
            Check("a drop as they pull out: known when it came out", ((Array)h.Get("shots.shotPieces")!).Cast<object>().Any(p => Headless.PairValue(p, "ShotAt") is 77.0));

            foreach(var (what, off) in new[] { ("their body's gone for a moment", 0f), ("you're a little further off than a set goes on from", 26f) }) {
                Fresh();
                Sent(Blob(20, 20));
                Frames(1);
                Lands(Blob(5, 5));
                Lands(Strand(5, 40));
                Sent(Blob(20, 20), Blob(30, 30));
                Frames(.1);
                var body = ((GameObjectStruct*)pal.Address)->DrawObject;
                if(off > 0) mine->Transform.Position = new Vector3(99 - off, 5, 80); else ((GameObjectStruct*)pal.Address)->DrawObject = null;
                Frames(.1);
                ((GameObjectStruct*)pal.Address)->DrawObject = body;
                Frames(4);
                mine->Transform.Position = new Vector3(99, 5, 80);
                // (what landed here goes 25 m off anyway)
                Check($"{what} while a newer set waits: what's on them stays", off > 0 ? seen[^1].Blobs.Length == 2 : seen[^1].Blobs.Length == 3 && seen[^1].Strands.Length == 1, (seen[^1].Blobs.Length, seen[^1].Strands.Length));
            }

            // (more points than are looked up in a frame: some wait for the next)
            Fresh();
            object[] Lots(int off) => [.. Enumerable.Range(0, 70).Select(i => Blob(off + i % 10 * 5, i / 10 * 5)), .. Enumerable.Range(0, 14).Select(i => Strand(off + i % 2 * 20, 36 + i / 2 * 2))];
            foreach(var shot in Lots(0)) Lands(shot);
            Frames(6);
            Sent(Lots(1));
            Frames(1);
            Check("a lot at once: all of it there all the while", seen.All(s => s.Blobs.Length == 70 && s.Strands.Length == 14), string.Join(" ", seen.Select(s => (s.Blobs.Length, s.Strands.Length)).Distinct()));

            foreach(var (what, does) in new (string, Action)[] {
                ("they clean themselves", () => Got(null)),
                ("they're gone", () => { Headless.Around([me, .. stands]); h.Put("keptFluidSync.keptSyncHere"); }),
                ("cum is turned off", () => h["CumOn"] = false),
                ("another area", () => Headless.Answer("IClientState.TerritoryType", _ => Convert.ChangeType(131, typeof(Dalamud.Plugin.Services.IClientState).GetProperty("TerritoryType")!.PropertyType))),
            }) {
                Fresh();
                Lands(Blob(20, 20));
                Lands(Strand(5, 5));
                Frames(6);
                Sent(Blob(24, 20), Strand(8, 5));
                Frames(.25);
                var before = seen[^1];
                does();
                Frames(.1);
                Check($"half way over, {what}: all of it gone, for good", before.Blobs.Length == 1 && before.Strands.Length == 1 && seen[^1].Blobs.Length + seen[^1].Strands.Length == 0 && h.Errors.IsEmpty, (before.Blobs.Length, before.Strands.Length, seen[^1].Blobs.Length, seen[^1].Strands.Length, h.Errors.FirstOrDefault()));
            }
        } finally {
            foreach(var what in new[] { "IEnumerable`1.GetEnumerator", "IEnumerable.GetEnumerator", "IClientState.TerritoryType" }) StandIn.Answers.TryRemove(what, out _);
        }
    }

    private static void Says(string what, Func<(Vector3[] Blobs, Vector3[][] Strands), IEnumerable<Vector3>> of, Vector3 end) {
        var one = seen.Select(s => of(s).ToArray()).ToList();
        var most = one.Max(s => s.Length);
        Check($"{what}: one of it all the while", one.All(s => s.Length == 1), $"{one.Min(s => s.Length)} to {most}");
        var jump = one.Zip(one.Skip(1)).Where(p => p.First.Length > 0 && p.Second.Length > 0).Max(p => p.Second.Max(at => p.First.Min(was => Vector3.Distance(at, was))));
        Check("no jump", jump < .004f, $"{jump * 100:0.0} cm in a frame");
        Check("and it ends where theirs is", Near(one[^1].FirstOrDefault(), end), one[^1].FirstOrDefault() - end);
    }

    private static bool Near(Vector3 a, Vector3 b) => Vector3.Distance(a, b) < .005f;

    private static int Point(int x, int y) => y * Across + x;
    private static Vector3 Spot(int x, int y) => new(x * .01f - .25f, 1 + y * .01f, .1f);

    private static void Fresh(float pace = 0) {
        Headless.Around([me, pal, .. stands]);
        Headless.Answer("IClientState.TerritoryType", _ => Convert.ChangeType(130, typeof(Dalamud.Plugin.Services.IClientState).GetProperty("TerritoryType")!.PropertyType));
        h = Headless.Start();
        h.Errors.Clear();
        (h["Enabled"], h["CumOn"]) = (true, true);
        look = (string)h.Call("fluidLooks.LookOf", me.Address)!;
        h.Put("standIns.ours", [.. Enumerable.Range(0, 6).SelectMany(i => new object?[] { new object[] { me.Address, Slots[i] },
            Headless.New("StandIns+StandIn", ("Address", stands[i].Address), ("Stage", 2), ("Skin", look), ("DrawnAt", DateTime.UtcNow), ("FileChecked", true), ("ModelOk", true), ("Dumped", true), ("VerifiedAt", DateTime.MaxValue)) })]);

        skin = Headless.New("SkinCloud", ("Race", (ushort)101));
        ((List<string>)Headless.Field(skin.GetType(), "BoneNames")!.GetValue(skin)!).Add("j_leash_00");
        var points = (IList)Headless.Field(skin.GetType(), "Vertices")!.GetValue(skin)!;
        for(var i = 0; i < Across * Across; i++)
            points.Add(Headless.New("SkinVertex", ("Rest", Spot(i % Across, i / Across)), ("OldRest", Spot(i % Across, i / Across) + new Vector3(0, .15f, 0)), ("RestNormal", Vector3.UnitZ),
                ("Bones", new[] { 0 }), ("Weights", new[] { 1f }), ("Kind", "Skin"), ("OwnSkin", true), ("Index", i)));
        foreach(var (grid, sent) in new[] { ("RestGrid", false), ("WireGrid", true) })
            Headless.Set(skin, grid, Static("SkinLibrary", "MakeRestGrid", skin, sent));
        Headless.Set(skin, "Done", true);
        ((IDictionary)Headless.Field(h.Get("skins")!.GetType(), "there")!.GetValue(h.Get("skins"))!)[pal.Address] = skin;
        h.Put("keptOwners.keptOwnerAt", Owner, pal.Address);

        var clock = (Stopwatch)h.Get("clock")!;
        clock.Stop();
        (now, version, walk, seen) = (1000, 0, new(pace, 0, 0), []);
        At(now);
        palRoot->Transform.Position = new Vector3(100, 5, 80);
        Says(0);
        h.Call("keptFluid.ApplyKeptCum");
    }

    private static object? Static(string type, string method, params object?[] args) => Headless.Dll.GetType("GrabbySlappy." + type, true)!.GetMethod(method, Headless.Any)!.Invoke(null, args);
    private static void At(double seconds) => typeof(Stopwatch).GetField("_elapsed", Headless.Any)!.SetValue(h.Get("clock"), (long)(seconds * Stopwatch.Frequency));
    private static void Says(int which) => h["keptFluidSync.keptSyncHere"] = new object[] { new object[] { Owner, pal.Address, which } };

    private static object Blob(int x, int y, double shot = 0, float streak = 1.2f) => Headless.New("ShotPiece", ("ShotAt", shot), ("Stage", 4), ("OnActor", pal.Address), ("OnVertex", Point(x, y)), ("OnRead", Read), ("OnLay", Vector3.UnitY), ("Size", .8f), ("Streak", streak), ("From", me.Address), ("At", (Vector3)palRoot->Transform.Position + Spot(x, y)));
    private static object Strand(int x, int y) {
        var strand = Headless.New("CumStrand", ("On", true), ("Count", 5), ("Spacing", .04f), ("From", me.Address));
        var points = (Array)strand.GetType().GetField("P")!.GetValue(strand)!;
        for(var i = 0; i < 5; i++)
            foreach(var (field, value) in new (string, object)[] { ("State", 2), ("Actor", pal.Address), ("Vertex", Point(x + i * 2, y)), ("Read", Read), ("Width", 1f), ("Normal", Vector3.UnitZ), ("At", (Vector3)palRoot->Transform.Position + Spot(x + i * 2, y)) })
                Headless.Set(points.GetValue(i)!, field, value);
        return strand;
    }
    private static int Read => (int)Headless.Field(skin.GetType(), "Read")!.GetValue(skin)!;

    private static object[] On() => [.. ((IEnumerable)Headless.PairValue(h.Call("keptFluid.PiecesOn", Owner)!, "Blobs")!).Cast<object>()];
    private static void Lands(object shot) => h.Call(shot.GetType().Name == "CumStrand" ? "keptFluid.KeepStrand" : "keptFluid.KeepSkinBlob", shot);

    private static void Sent(params object[] shots) => Sent(look, shots);
    private static void Sent(string look, params object[] shots) {
        object Anchor(int vertex) => Static("KeptAnchors", "KeptAnchorOf", skin, vertex)!;
        var bytes = new List<byte>();
        var (blobs, strands) = (new List<object>(), new List<object>());
        foreach(var shot in shots) {
            if(shot.GetType().Name == "CumStrand") {
                var points = ((Array)shot.GetType().GetField("P")!.GetValue(shot)!).Cast<object>().Select(p => Headless.New("KeptPoint", ("State", 2), ("Width", 1f), ("Vertex", Headless.PairValue(p, "Vertex")), ("Anchor", Anchor((int)Headless.PairValue(p, "Vertex")!)))).ToArray();
                bytes.AddRange((byte[])h.Call("KeptSyncStrandBytes", Headless.New("KeptStrand", ("Count", 5), ("Spacing", .04f), ("P", points)), skin)!);
                strands.Add(new object[] { Vector3.One, Vector3.One, 1f, strands.Count });
            } else {
                var vertex = (int)Headless.PairValue(shot, "OnVertex")!;
                bytes.AddRange((byte[])h.Call("KeptSyncBlobBytes", Headless.New("KeptBlob", ("OnSkin", true), ("Size", .8f), ("Streak", Headless.PairValue(shot, "Streak")), ("Lay", Vector3.UnitY), ("Vertex", vertex), ("Anchor", Anchor(vertex))), skin)!);
                blobs.Add(new object[] { Vector3.Zero, Vector3.One, 1f, blobs.Count });
            }
        }
        Got(Headless.New("KeptSyncSet", ("Version", ++version), ("Race", (ushort)101), ("Territory", 130u), ("CameAt", now), ("Pages", new[] { (new[] { look }, bytes.ToArray()) }), ("BlobsAre", blobs.ToArray()), ("StrandsAre", strands.ToArray())));
        Says(version);
    }
    private static void Got(object? set) {
        var queue = h.Get("keptFluidSync.keptSyncGot")!;
        queue.GetType().GetMethod("Enqueue")!.Invoke(queue, [Headless.Fit(new object?[] { pal.Address, Owner, set }, queue.GetType().GetGenericArguments()[0])]);
    }

    private static void Frames(double seconds) {
        for(var i = 0; i < Math.Round(seconds / Step); i++) {
            At(now += Step);
            palRoot->Transform.Position = (Vector3)palRoot->Transform.Position + walk * Step;
            h["renderFrame"] = (int)h.Get("renderFrame")! + 1;
            h["keptFluidSync.keptSyncHereAt"] = Environment.TickCount64;
            h.Call("keptFluid.ApplyKeptCum");
            var (blobs, strands) = (new List<Vector3>(), new List<Vector3[]>());
            var holds = (Array)h.Get("keptFluid.drawing.keptSlotHolds")!;
            for(var slot = 0; slot < 6; slot++) {
                if(holds.GetValue(slot) is not System.Runtime.CompilerServices.ITuple of || !Equals(of[0], look)) continue;
                for(var k = 0; k < 128; k++) if(Bone(slot, k, 0) is { } at) blobs.Add(at);
                for(var tube = 0; tube < 24; tube++) if(Bone(slot, 128 + tube * 5, 0) != null) strands.Add([.. Enumerable.Range(0, 5).Select(k => Bone(slot, 128 + tube * 5 + k, k) ?? default)]);
            }
            seen.Add(([.. blobs], [.. strands]));
        }
    }

    private static long Garbage() {
        var keptFluid = h.Get("keptFluid")!;
        var frame = keptFluid.GetType().GetMethod("ApplyKeptCum", Headless.Any)!.CreateDelegate<Action>(keptFluid);
        return Enumerable.Range(0, 20).Min(_ => { var was = GC.GetAllocatedBytesForCurrentThread(); frame(); return GC.GetAllocatedBytesForCurrentThread() - was; });
    }

    private static Vector3? Bone(int slot, int bone, int ring) {
        ref var b = ref bones[slot]->ModelPose.Data[bone + 1];
        var root = roots[slot]->Transform;
        var size = b.Scale.X * root.Scale.Y;
        if(size < .01f) return null;
        var turn = Quaternion.Normalize((Quaternion)root.Rotation * new Quaternion(b.Rotation.X, b.Rotation.Y, b.Rotation.Z, b.Rotation.W));
        var at = (Vector3)root.Position + Vector3.Transform(new Vector3(b.Translation.X, b.Translation.Y, b.Translation.Z) * root.Scale.Y, root.Rotation);
        return at + Vector3.Transform(new Vector3(0, 0, bone < 128 ? 0 : ring * .02f) * size, turn) - (Vector3)palRoot->Transform.Position;
    }
}
