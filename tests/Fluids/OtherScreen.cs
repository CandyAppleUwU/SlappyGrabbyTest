using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;

namespace GrabbySlappy.Tests;

/// <summary>The pair's own screen: the same plugin once more, loaded beside this one with all it has to itself (every static, the game's stand-ins, these tests).</summary>
internal sealed class OtherScreen : AssemblyLoadContext {
    private static OtherScreen? made;
    private readonly string[] folders = [Path.GetDirectoryName(Headless.Dll.Location)!, Headless.Meta("Dalamud"), Path.GetDirectoryName(typeof(OtherScreen).Assembly.Location)!];
    private static readonly string runtime = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
    private readonly Type world;

    private OtherScreen() : base("theirs") {
        var tests = LoadFromAssemblyPath(typeof(OtherScreen).Assembly.Location);
        tests.GetType(typeof(Headless).FullName!, true)!.GetMethod(nameof(Headless.Load))!.Invoke(null, [Headless.Dll.Location]);
        world = tests.GetType(typeof(SkinWorld).FullName!, true)!;
    }

    protected override Assembly? Load(AssemblyName name) => File.Exists(Path.Combine(runtime, name.Name + ".dll")) ? null :
        folders.Select(f => Path.Combine(f, name.Name + ".dll")).FirstOrDefault(File.Exists) is { } file ? LoadFromAssemblyPath(file) : null;
    protected override nint LoadUnmanagedDll(string name) {
        foreach(var f in folders)
            foreach(var file in new[] { name, name + ".dll" })
                if(File.Exists(Path.Combine(f, file)) && NativeLibrary.TryLoad(Path.Combine(f, file), out var handle)) return handle;
        return 0;
    }

    internal static Type World => (made ??= new()).world;
}
