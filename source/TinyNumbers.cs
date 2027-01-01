using System;
using System.Runtime.InteropServices;

namespace GrabbySlappy;

/// <summary>Numbers too small to matter (under 1e-38) count as none while our code runs: a processor can take a hundred times as long for each of them.</summary>
// (whatever's eased towards nothing - an offset, a sway, a shake - gets there in the end, and stays there: a little less each frame rounds to the same.
// The thread is the game's: it's as it was again after each part of ours)
internal static class TinyNumbers {
    private const uint Which = 0x0300_0000, None = 0x0100_0000;   // (_MCW_DN, _DN_FLUSH)

    [DllImport("ucrtbase.dll", CallingConvention = CallingConvention.Cdecl)] private static extern int _controlfp_s(out uint now, uint to, uint which);

    private static bool gone;   // (it can't be told here: left at that)

    /// <summary>As the game had them on the thread we last ran on. Null: not known.</summary>
    internal static bool? NoneAlready { get; private set; }

    internal static Flushed Flush() {
        if(gone) return default;
        try {
            if(_controlfp_s(out var was, 0, 0) != 0) return default;
            NoneAlready = (was & Which) == None;
            return (was & Which) == None || _controlfp_s(out _, None, Which) != 0 ? default : new Flushed(was & Which);
        } catch(Exception ex) when(ex is DllNotFoundException or EntryPointNotFoundException) { gone = true; return default; }
    }

    /// <summary>Till it's let go of.</summary>
    internal readonly ref struct Flushed {
        private readonly uint was;
        private readonly bool on;
        internal Flushed(uint was) => (this.was, on) = (was, true);
        public void Dispose() { if(on) _ = _controlfp_s(out _, was, Which); }
    }
}
