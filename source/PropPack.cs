using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Game.ClientState.Conditions;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>What each kind of prop is made of, and the files its look is drawn with - as they come (PropFetch.cs).</summary>
/// <param name="baked">(Off the game's thread) the files of a plain model's look (RpBaking.cs). Null: it has none.</param>
/// <param name="leash">The leash's own files: what a look has none of is from there.</param>
/// <param name="resource">One of the leash's files in the plugin, written out: where it is.</param>
internal sealed class PropPack(PropShelf shelf, PropFetch fetch, Func<string, Dictionary<string, string>?> baked, Func<Dictionary<string, string>> leash, Func<string, string> resource) {
    private volatile Dictionary<string, PropRig>? rigs;
    private Task<long>? loading;                         // (when it was done with, ready or not)
    private const long AgainAfter = 30_000;              // (ms: couldn't be made ready - tried again)
    private const long SettledAfter = 10_000;            // (ms: logged in, everything else first)
    private volatile string problem = string.Empty;
    private string looks = string.Empty;
    private int lookVersion;
    private long loggedInAt;

    /// <summary>Where the props come from: the plugin's own releases.</summary>
    internal static Uri From(PropList list) => new($"{PluginInfo.Repository}/releases/download/{list.Release}/");
    /// <summary>What comes with the plugin itself: the list, what each kind is, the smoke's pictures.</summary>
    internal static string Beside => Path.Combine(Interface.AssemblyLocation.DirectoryName ?? string.Empty, "Props");

    /// <summary>What each kind is made of. Null: not ready.</summary>
    internal Dictionary<string, PropRig>? Rigs => rigs;
    /// <summary>Why it couldn't be made ready. Empty: nothing's wrong.</summary>
    internal string Problem => problem;
    /// <summary>This session's own files. (There once it's ready.)</summary>
    internal string Looks => looks;
    internal PropFetch Fetch => fetch;

    /// <summary>What each kind is read off the game's thread. True: ready - the files of each come by themselves (Here).</summary>
    internal bool Ready() {
        if(rigs != null) return true;
        if(loading is { } last && (!last.IsCompletedSuccessfully || Environment.TickCount64 - last.Result < AgainAfter)) return false;   // (it throws nothing: not done yet, or unloading)
        problem = string.Empty;
        var root = Path.Combine(Interface.GetPluginConfigDirectory(), "rpprops");
        var beside = Beside;
        loading = Background.Run("props read", stopping => {
            try {
                // (each session's materials in a folder of their own; the ones from before let go of)
                var looks = Path.Combine(root, "looks");
                if(Directory.Exists(looks)) foreach(var old in Directory.GetDirectories(looks))
                    try { if(Directory.GetLastWriteTimeUtc(old) < DateTime.UtcNow.AddDays(-1)) Directory.Delete(old, true); } catch(Exception) { }
                this.looks = Path.Combine(looks, $"{Environment.ProcessId}_{DateTime.UtcNow.Ticks:x}");
                if(shelf.List.All.Count == 0 || !File.Exists(Path.Combine(beside, "catalog.json"))) throw new FileNotFoundException("the props are missing from the plugin");
                var read = PropRig.Load(Path.Combine(beside, "catalog.json"));
                smokePictures = File.ReadAllBytes(Path.Combine(beside, "smoke.r8"));
                shelf.Open(stopping);
                rigs = read;
            } catch(Exception ex) when(ex is not OperationCanceledException) {
                problem = ex.Message;
                Log.Warning(ex, $"[props] couldn't be made ready - tried again in {AgainAfter / 1000} s");
            }
            return Environment.TickCount64;
        });
        return false;
    }

    /// <summary>The list that came with the plugin. Empty: it's missing, and there are no props.</summary>
    internal static PropList ListBeside() {
        try { return PropList.Read(File.ReadAllText(Path.Combine(Beside, "props.list"))); }
        catch(Exception ex) { Log.Warning(ex, "[props] the list of them can't be read"); return new("props", []); }
    }

    /// <summary>What fetches them. (Connecting has a limit, what comes then hasn't: only that something does. A connection nobody uses is let go of soon:
    /// none is left when the plugin's unloaded, what runs then is told to stop with all the other work.)</summary>
    internal static PropDownload Downloads() =>
        new(new SocketsHttpHandler { UseCookies = false, ConnectTimeout = TimeSpan.FromSeconds(20), PooledConnectionIdleTimeout = TimeSpan.FromSeconds(5) }, PluginInfo.BuildVersion, TimeSpan.FromSeconds(30));

    /// <summary>(The UI, every frame) what's missing is had, a while after you've logged in.</summary>
    internal void Keep() {
        var now = Environment.TickCount64;
        if(!Client.IsLoggedIn) { loggedInAt = 0; return; }
        if(loggedInAt == 0) loggedInAt = now;
        if(now - loggedInAt < SettledAfter || !Ready()) return;
        fetch.Tick(BetweenAreas || Conditions[ConditionFlag.InCombat] || Conditions[ConditionFlag.BoundByDuty]);
    }

    /// <summary>Its files are here: it can be drawn.</summary>
    internal bool Here(string type) => shelf.Here(shelf.List.IndexOf(type));

    /// <summary>It's needed now: before all the others - and what comes out of it, or goes with it.</summary>
    internal void Want(string type, PropFetch.For who) {
        fetch.Want(shelf.List.IndexOf(type), who);
        if(rigs is not { } all || !all.TryGetValue(type, out var rig)) return;
        if(rig.Gives.Length > 0) fetch.Want(shelf.List.IndexOf(rig.Gives), who);
        if(GoesWith(rig.Kind) is { } with) fetch.Want(shelf.List.IndexOf(with), who);
    }
    private static string? GoesWith(string kind) => kind switch { "smoke" => "rp_lighter", "pack" => "rp_cigarette", "hookah" => "rp_hose", "camera" => "rp_flash", "candle" or "campfire" => "rp_lighter", "grill" => "rp_spatula", _ => null };

    /// <summary>How far it is: 0 to 1. Below 0: nobody's asked for it yet.</summary>
    internal float Share(string type) => fetch.Share(shelf.List.IndexOf(type));

    /// <summary>Where a prop's files are, or will be: assets, its type, the files.</summary>
    internal string FolderOf(string type) => shelf.FolderOf(shelf.List.IndexOf(type));

    /// <summary>(Off the game's thread, one after another: FilesAhead) the files a prop's stand-in's drawn with - null: not one of these.</summary>
    internal Dictionary<string, string>? Paths(string key) {
        if(PlainLooks.RpIsBake(key)) return baked(key);
        var type = TypePart(key);
        if(rigs is not { } all || !Has(type)) return null;
        var paths = new Dictionary<string, string>(leash());
        Vector3? tint = HandlePart(key) is { } c ? new Vector3(MathF.Pow(c.X, 2.2f), MathF.Pow(c.Y, 2.2f), MathF.Pow(c.Z, 2.2f)) : null;
        try { foreach(var (game, file) in PropFiles.Stage(FolderOf(type), looks, key, ++lookVersion, all, tint)) paths[game] = file; }
        catch(FileNotFoundException) { shelf.Lost(shelf.List.IndexOf(type)); throw; }   // (somebody's been at them: had again)
        // (a drink's points are a bone each: on the fluids' skeleton, the leash's with many more)
        if(all[type].Kind == "drink" || all[type].Many != 0 || SkinPart(key).EndsWith(PropFiles.InBits, StringComparison.Ordinal)) paths[LeashSkeletonPath] = resource(CumSkeleton);
        return paths;
    }

    /// <summary>A drink: on the fluids' skeleton.</summary>
    internal bool Big(string type) => rigs is { } all && all.TryGetValue(type, out var rig) && (rig.Kind == "drink" || rig.Many != 0);

    /// <summary>Put up where it's to stand, never in a hand: a hoop, a table. By its button (checkers: the chess board).</summary>
    internal bool StandsUp(string id) => rigs is { } all && all.TryGetValue(PropNames.RpOfMenu(id).Type, out var rig) && PropScene.Fixture(rig.Kind);

    internal bool Has(string type) => rigs is { } all && type.StartsWith("rp_", StringComparison.Ordinal) && all.TryGetValue(type, out var rig) && rig.Kind != "fluid";
}
