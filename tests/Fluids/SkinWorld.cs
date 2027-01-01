using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Text;
using System.Text.Json;
using Dalamud.Game.ClientState.Objects.SubKinds;
using FFXIVClientStructs.FFXIV.Client.Graphics.Scene;
using FFXIVClientStructs.Havok.Animation.Rig;
using GameObjectStruct = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;
using PlayerState = FFXIVClientStructs.FFXIV.Client.Game.UI.PlayerState;
using PartialSkeleton = FFXIVClientStructs.FFXIV.Client.Graphics.Render.PartialSkeleton;
using Skeleton = FFXIVClientStructs.FFXIV.Client.Graphics.Render.Skeleton;

namespace GrabbySlappy.Tests;

/// <summary>People with eyes and a flat sheet of skin each, and a plugin whose frames they're in: what comes along to another zone is checked on them (ZoneCases).</summary>
internal static unsafe class SkinWorld {
    internal const int Across = 50;   // (points a row, a centimetre apart. A pair's sent spots are 15 cm above them - KeptAnchor.WireRest)
    internal const float Step = 1 / 60f;

    /// <summary>One player in the test world.</summary>
    internal sealed class Body {
        public required IPlayerCharacter Who;
        public required string Name;
        public required string Uid;
        public uint Id;
        public hkaPose* Pose, Face;
        public Skeleton* Root;
        public object Skin = null!;
        public object? Remote;
        public bool Away;
        public nint Address => Who.Address;
        public string Ident => (string)(Headless.Kind("SyncCodes") ?? Headless.PluginType).GetMethod("CharacterIdent", Headless.Any)!.Invoke(null, [Name, 0u])!;
        public Vector3 At => Root->Transform.Position;
        public int Read => (int)Headless.Field(Skin.GetType(), "Read")!.GetValue(Skin)!;
        public override string ToString() => Name;
    }

    // (on the pair's own screen, OtherScreen.cs, the two are the other way round)
    internal static readonly bool Theirs = AssemblyLoadContext.GetLoadContext(typeof(SkinWorld).Assembly) != AssemblyLoadContext.Default;
    private static readonly Body testa = Somebody("Testa Probe", Theirs ? 2 : 0, 0x10000001, "TESTAPEX33"), proba = Somebody("Proba Secunda", Theirs ? 0 : 2, 0x10000003, "TESTAPAL22");
    internal static readonly Body Me = Theirs ? proba : testa, Pal = Theirs ? testa : proba,
        Other = Somebody("Invented Passer", 4, 0x10000005, "TESTOTHER3"), Posed = Somebody("Posed Actor", 201, 0);
    private static readonly Body[] everyone = [Me, Pal, Other, Posed];
    private static readonly IPlayerCharacter[] stands = [.. Enumerable.Range(0, 6).Select(i => Headless.Someone("", 20 + i * 2, default))];
    private static bool made;

    internal static Headless H = null!;
    internal static double Now;
    internal static string Look = "";
    private static Action kept = null!;

    private static Body Somebody(string name, int index, uint id, string uid = "") => new() { Who = Headless.Someone(name, index, default), Name = name, Uid = uid, Id = id };

    private static void Make() {
        made = true;
        Headless.Asked(typeof(hkaPose), "AccessBoneModelSpace", StandInBonesCases.ModelBoneAt);
        Headless.Asked(typeof(hkaPose), "GetSyncedPoseModelSpace", (nint)(delegate* unmanaged<hkaPose*, nint>)&KeptDrawCases.Synced);
        var place = (nint*)NativeMemory.AllocZeroed(16);
        *place = (nint)NativeMemory.AllocZeroed(0x1000);
        Headless.Asked(typeof(CameraManager), "Instance", (nint)place);
        var camera = (Camera*)NativeMemory.AllocZeroed((nuint)sizeof(Camera));
        CameraManager.Instance()->Cameras[0] = camera;
        ((FFXIVClientStructs.FFXIV.Client.Graphics.Scene.Object*)camera)->Position = new Vector3(100, 6, 83);
        for(var i = 0; i < everyone.Length; i++) {
            var body = everyone[i];
            StandInBonesCases.Make(body.Address, out body.Face, out _);
            StandInBonesCases.Make(body.Address, out body.Pose, out _);
            body.Root = GroupCases.Drawn(body.Address, new(99 + i, 5, 80));
            var parts = (PartialSkeleton*)NativeMemory.AlignedAlloc((nuint)(2 * sizeof(PartialSkeleton)), 16);
            NativeMemory.Clear(parts, (nuint)(2 * sizeof(PartialSkeleton)));
            (parts[0].HavokPoses[0], parts[1].HavokPoses[0]) = ((ulong)body.Pose, (ulong)body.Face);
            body.Root->PartialSkeletons = parts;
            body.Root->PartialSkeletonCount = 2;
            foreach(var pose in new Pointer2[] { new(body.Pose), new(body.Face) })
                for(var k = 0; k < pose.It->ModelPose.Length; k++) {
                    ref var b = ref pose.It->ModelPose.Data[k];
                    b.Rotation.W = b.Scale.X = b.Scale.Y = b.Scale.Z = 1;
                    pose.It->Skeleton->ReferencePose.Data[k] = b;
                }
            Named(body.Pose, 109, "j_kao");
            var names = new[] { "j_f_ago", "j_f_eye_l", "j_f_eye_r" };
            for(var k = 0; k < names.Length; k++) Named(body.Face, 101 + k, names[k]);
            Put(body.Face, 102, Eye(0));
            Put(body.Face, 103, Eye(1));
            ((GameObjectStruct*)body.Address)->EntityId = body.Id;
            body.Skin = Sheet();
        }
        for(var i = 0; i < stands.Length; i++) StandInBonesCases.Make(stands[i].Address, out _, out _);
    }
    private readonly struct Pointer2(hkaPose* it) { public readonly hkaPose* It = it; }

    private static void Named(hkaPose* pose, int bone, string name) {
        var bytes = Encoding.UTF8.GetBytes(name + "\0");
        var text = (byte*)NativeMemory.AlignedAlloc((nuint)bytes.Length, 16);
        bytes.CopyTo(new Span<byte>(text, bytes.Length));
        *(nint*)&pose->Skeleton->Bones.Data[bone].Name = (nint)text;
        pose->Skeleton->ParentIndices.Data[bone] = -1;
    }

    internal static Vector3 Spot(int x, int y) => new(x * .01f - .25f, 1 + y * .01f, .1f);
    internal static int Point(int x, int y) => y * Across + x;

    internal static object Sheet() {
        var skin = Headless.New("SkinCloud", ("Race", (ushort)101));
        ((List<string>)Headless.Field(skin.GetType(), "BoneNames")!.GetValue(skin)!).Add("j_leash_00");
        foreach(var (bone, at) in new[] { ("j_kao", Spot(20, 40)), ("j_f_eye_l", Eye(0)), ("j_f_eye_r", Eye(1)) })
            ((IDictionary)Headless.Field(skin.GetType(), "Rest")!.GetValue(skin)!)[bone] = Headless.Fit(new object[] { at, Quaternion.Identity, Vector3.One }, Headless.Field(skin.GetType(), "Rest")!.FieldType.GetGenericArguments()[1]);
        var points = (IList)Headless.Field(skin.GetType(), "Vertices")!.GetValue(skin)!;
        for(var i = 0; i < Across * Across; i++) {
            var (x, y) = (i % Across, i / Across);
            points.Add(Headless.New("SkinVertex", ("Rest", Spot(x, y)), ("OldRest", Spot(x, y) + new Vector3(0, .15f, 0)), ("RestNormal", Vector3.UnitZ), ("Bones", new[] { 0 }), ("Weights", new[] { 1f }),
                ("Kind", "Skin"), ("PartBone", y >= 30 ? "j_kao" : "j_sebo_c"), ("Area", y is >= 25 and < 30 ? "Throat" : "None"), ("OwnSkin", true), ("Index", i)));
        }
        foreach(var (grid, sent) in new[] { ("RestGrid", false), ("WireGrid", true) }) Headless.Set(skin, grid, Static("SkinLibrary", "MakeRestGrid", skin, sent));
        Headless.Set(skin, "Done", true);
        return skin;
    }

    internal static void Fresh() {
        if(!made) Make();
        foreach(var body in everyone) {
            (body.Remote, body.Away) = (null, false);
            (body.Root->Transform.Position, body.Root->Transform.Rotation, body.Root->Transform.Scale) = (new Vector3(99 + Array.IndexOf(everyone, body), 5, 80), Quaternion.Identity, Vector3.One);
        }
        loads = false;
        if(Theirs) Ids(0x10000003, 0x10000001); else Ids(0x10000001, 0x10000003);
        Around(Me, Pal, Other, Posed);
        Headless.Answer("IClientState.TerritoryType", _ => Convert.ChangeType(130, typeof(Dalamud.Plugin.Services.IClientState).GetProperty("TerritoryType")!.PropertyType));
        Headless.Answer("IClientState.IsGPosing", _ => false);
        H = Headless.Start();
        H.Errors.Clear();
        (H["Enabled"], H["CumOn"], H["CumEyeClose"], H["DefTouchOk"], H["DefKissOk"]) = (true, true, true, true, true);
        Look = (string)H.Call("fluidLooks.LookOf", Me.Address)!;
        var slots = new nint[] { 20, 21, 22, 23, 24, 25 };
        H.Put("standIns.ours", [.. Enumerable.Range(0, 6).SelectMany(i => new object?[] { new object[] { Me.Address, slots[i] },
            Headless.New("StandIns+StandIn", ("Address", stands[i].Address), ("Stage", 2), ("Skin", Look), ("DrawnAt", DateTime.UtcNow), ("FileChecked", true), ("ModelOk", true), ("Dumped", true), ("VerifiedAt", DateTime.MaxValue)) })]);
        foreach(var body in everyone) Wears(body, body.Skin);
        Found();
        foreach(var body in new[] { Pal, Other }) body.Remote = Headless.New("RemotePlayer", ("Uid", body.Uid), ("Owner", body.Address), ("BoundActor", body.Address), ("Ident", body.Ident));
        H.Put("remotes", Pal.Uid, Pal.Remote, Other.Uid, Other.Remote);
        H.Call("pairs.RefreshIdents");
        Known(1);
        ((Stopwatch)H.Get("clock")!).Stop();
        At(Now = 1000);
        var keeps = H.Get("keptFluid")!;
        kept = keeps.GetType().GetMethod("ApplyKeptCum", Headless.Any)!.CreateDelegate<Action>(keeps);
        kept();
    }

    private static void Found() {
        H.Put("keptOwners.keptOwnerAt", [.. everyone.SelectMany(b => new object?[] { Owner(b), b.Address })]);
        Wears(Pal, Pal.Skin);
    }
    internal static void Around(params Body[] here) {
        Headless.Around([.. here.Select(b => b.Who), .. stands]);
        if(here.Length == 0) Headless.Answer("IObjectTable.LocalPlayer", _ => null);
    }
    internal static void Wears(Body body, object skin) => ((IDictionary)Headless.Field(H.Get("skins")!.GetType(), "there")!.GetValue(H.Get("skins"))!)[body.Address] = skin;
    internal static uint Owner(Body body) => (uint)H.Call("keptOwners.KeptOwnerOf", body.Address)!;
    internal static object? Static(string type, string method, params object?[] args) => Headless.Dll.GetType("GrabbySlappy." + type, true)!.GetMethod(method, Headless.Any)!.Invoke(null, args);
    internal static void At(double seconds) => typeof(Stopwatch).GetField("_elapsed", Headless.Any)!.SetValue(H.Get("clock"), (long)(seconds * Stopwatch.Frequency));

    private static void Next(double step) {
        At(Now += step);
        H["renderFrame"] = (int)H.Get("renderFrame")! + 1;
        foreach(var body in new[] { Pal, Me }) if(!(body == Pal ? body.Away : loads) && !((IDictionary)H.Get("keptOwners.keptOwnerAt")!).Contains(body.Id)) Found();
        Here();
        if(!loads) kept();   // (the bone update waits till you're there: Frames.cs)
    }

    private static void Here() {
        foreach(var body in new[] { Pal, Other }) if(body.Remote != null) H.Call("keptFluidSync.KeptSyncHandOver", body.Uid, body.Away ? 0 : body.Address);
        H.Call("keptFluidSync.KeptSyncHere");
    }

    internal static Vector3 Eye(int side) => Spot(side == 0 ? 23 : 17, 40);

    private static void Put(hkaPose* pose, int bone, Vector3 at) {
        ref var b = ref pose->ModelPose.Data[bone];
        (b.Translation.X, b.Translation.Y, b.Translation.Z) = (at.X, at.Y, at.Z);
    }

    private static int drops;   // (no two just as big)
    internal static object Drop(Body on, int x, int y) => Headless.New("ShotPiece", ("Stage", 4), ("OnActor", on.Address), ("OnVertex", Point(x, y)), ("OnRead", on.Read), ("OnLay", Vector3.UnitY), ("Size", .5f + .01f * (drops++ % 60)), ("Streak", 1.1f + .05f * (drops % 11)),
        ("From", Me.Address), ("At", on.At + Spot(x, y)));
    internal static object Strand(Body on, int x, int y) {
        var strand = Headless.New("CumStrand", ("On", true), ("Count", 5), ("Spacing", .04f), ("From", Me.Address), ("Born", Now));
        var points = (Array)strand.GetType().GetField("P")!.GetValue(strand)!;
        for(var i = 0; i < 5; i++)
            foreach(var (field, value) in new (string, object)[] { ("State", 2), ("Actor", on.Address), ("Vertex", Point(x + i * 2, y)), ("Read", on.Read), ("Width", 1f), ("Normal", Vector3.UnitZ), ("Anchor", Static("KeptAnchors", "KeptAnchorOf", on.Skin, Point(x + i * 2, y))!), ("At", on.At + Spot(x + i * 2, y)) })
                Headless.Set(points.GetValue(i)!, field, value);
        return strand;
    }
    internal static bool IsStrand(object shot) => shot.GetType().Name == "CumStrand";

    internal static void Lands(params object[] shots) { foreach(var shot in shots) H.Call(IsStrand(shot) ? "keptFluid.KeepStrand" : "keptFluid.KeepSkinBlob", shot); }

    /// <summary>What's kept on them: each drop by its point, each strand (~) by its first. In brackets: hidden.</summary>
    internal static string On(Body body) {
        if(H.Call("keptFluid.PiecesOn", Owner(body)) is not { } group) return "none";
        string At(int vertex) => vertex < 0 ? "()" : $"{vertex % Across},{vertex / Across}";
        var all = ((IEnumerable)Headless.PairValue(group, "Blobs")!).Cast<object>().Select(b => At((int)Headless.PairValue(b, "Vertex")!)).Concat(((IEnumerable)Headless.PairValue(group, "Strands")!).Cast<object>().Select(s =>
            "~" + At((int)Headless.PairValue(((Array)Headless.PairValue(s, "P")!).GetValue(0)!, "Vertex")!))).Order(StringComparer.Ordinal).ToList();
        return all.Count == 0 ? "none" : string.Join(' ', all);
    }

    private static Body By(int whom) => everyone[whom];
    private static readonly List<(double At, object Strand)> flying = new();
    private static double statesAt;

    internal static void Begin() {
        Fresh();
        flying.Clear();
        statesAt = Now;
    }
    internal static void Goes(double step) {
        for(var i = 0; i < flying.Count; i++) {
            if(flying[i].At > Now || !(bool)Headless.PairValue(flying[i].Strand, "On")! && Remove(i--)) continue;
            Lands(flying[i].Strand);
            Headless.Set(flying[i].Strand, "On", false);
            Remove(i--);
        }
        Next(step);
        static bool Remove(int i) { flying.RemoveAt(i); return true; }
    }
    internal static void Shoot(int whom, int x, int y, bool strand, double settles) {
        if(!strand) { Lands(Drop(By(whom), x, y)); return; }
        var one = Strand(By(whom), x, y);
        flying.Add((Now + settles, one));
        var slots = (Array)H.Get("shots.cumStrands")!;
        slots.SetValue(one, Enumerable.Range(0, slots.Length).First(i => !(bool)Headless.PairValue(slots.GetValue(i)!, "On")!));
    }
    internal static void Hits(int whom, int side) => H.Call("cumEyes.CumEyeHit", By(whom).Address, By(whom).At + Eye(side), false);
    internal static bool Shut(int whom, int side) => H.Call("cumEyes.EyesShut", By(whom).Address) is { } c && Now <= (double)Headless.PairValue(c, "Until")! && (float)Headless.PairValue(c, side == 0 ? "Left" : "Right")! > 0;
    internal static string OnThem(int whom) => On(By(whom));
    internal static void Sees(bool them) {
        Around(loads ? [] : them ? [Me, Pal, Other, Posed] : [Me, Other, Posed]);
        Pal.Away = !them;
        H.Call("pairs.RefreshIdents");
        Headless.Set(Pal.Remote!, "Owner", them ? Pal.Address : 0);
    }
    internal static void CleanMyself() { H.Call("keptFluid.AskCleanSelf"); H["hearts.cleanSyncCount"] = (int)H.Get("hearts.cleanSyncCount")! + 1; }
    internal static void CleanUp() => H.Call("keptFluid.AskCleanAll");
    internal static void GoTo(int territory) => Headless.Answer("IClientState.TerritoryType", _ => Convert.ChangeType(territory, typeof(Dalamud.Plugin.Services.IClientState).GetProperty("TerritoryType")!.PropertyType));

    internal static void Syncs() {
        (H["SyncEnabled"], H["pairRoster.syncUid"]) = (true, Me.Uid);
        ((IList)Headless.PairValue(H.Settings, "SyncPairs")!).Add(Headless.New("SyncPair", ("Uid", Pal.Uid), ("KissOk", true)));
        H.Put("pairRoster.syncPeers", Pal.Uid, Headless.New("PeerInfo", ("Online", true), ("Ident", Pal.Ident)));
    }
    private static bool loads;
    internal static void Loads(bool on) {
        loads = on;
        var there = (IDictionary)Headless.Field(H.Get("skins")!.GetType(), "there")!.GetValue(H.Get("skins"))!;
        if(on) there.Clear(); else there.Remove(Me.Address);
    }
    internal static void Drawn() => Wears(Me, Me.Skin = Sheet());
    internal static void Meets() {
        H.Call("keptFluidSync.Forget", Pal.Uid);
        Wears(Pal, Pal.Skin = Sheet());
        Sees(true);
    }
    internal static void Ids(int you, int pair) {
        (Me.Id, Pal.Id) = ((uint)you, (uint)pair);
        foreach(var body in new[] { Me, Pal }) ((GameObjectStruct*)body.Address)->EntityId = body.Id;
    }
    internal static void Known(int character) {
        (player->IsLoaded, player->ContentId) = (character != 0, (ulong)character);
        Headless.Asked(typeof(PlayerState), "Instance", (nint)player);
    }
    private static readonly PlayerState* player = (PlayerState*)NativeMemory.AllocZeroed(0x20000);
    internal static void Stays(bool on) => H["CumThroughZones"] = on;
    internal static void OffAndOn() {
        var stops = ((Array)H.Call("Stops", Enum.Parse(Headless.Kind("LeftWhy")!, "TurnedOff"))!).Cast<object>();
        ((Action)Headless.PairValue(stops.Single(s => (string)Headless.PairValue(s, "Name")! == "cum on you"), "Do")!)();
    }
    internal static void Strays() {
        var drop = Drop(Me, 10, 10);
        Headless.Set(drop, "From", Other.Address);
        H.Call("keptFluid.ComesApart", Other.Address, Now);
        var strand = Strand(Me, 30, 10);
        Headless.Set(((Array)strand.GetType().GetField("P")!.GetValue(strand)!).GetValue(4)!, "State", 3);
        Lands(drop, strand);
    }
    internal static float Lid(int side) => ((IDictionary)H.Get("cumEyes.eyeCovers")!)[Me.Address] is { } c ? ((float[])Headless.PairValue(c, "Shown")!)[side] : 0;

    internal static string State() {
        // (its pages go by the hour, not by the frames)
        foreach(var at in new[] { "keptSyncPageAt", "keptSyncHoldUntil", "keptSyncAskedAt" })
            if((DateTime)H.Get("keptFluidSync." + at)! is var was && was.Year > 2000) H["keptFluidSync." + at] = was.AddSeconds(statesAt - Now);
        statesAt = Now;
        return $"{H.Call("hearts.CleanSyncState")}{H.Call("keptFluidSync.KeptSyncState", 6000)}{H.Call("keptFluidSync.KeptSyncSaysState")}";
    }
    internal static void Hears(string words) {
        using var d = JsonDocument.Parse($"{{\"v\":1{words}}}");
        H.Call("hearts.ReceiveCleanSync", Pal.Remote, d.RootElement);
        H.Call("keptFluidSync.ReceiveKeptSync", Pal.Remote, d.RootElement);
    }
    internal static string Wrong() => string.Join("\n", H.Errors);
}
