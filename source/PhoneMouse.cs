using System;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Threading;
using Dalamud.Bindings.ImGui;

namespace GrabbySlappy;

// What's kept of the mouse from the game: the selfie's right button, and the wheel while the crouch key's held. And the wheel
// counted for the phone: ImGui's own never came while it was the game's mouse.
// Selfie: the right mouse button kept from the game - dragging with it turned the camera AND turned you to face where it
// looks (your back to the phone). Left drag still turns the camera. Done on the game window's messages (a subclass, as
// the game reads its mouse from them - it's how ImGui windows keep the mouse from it too): a right press in Selfie isn't
// passed on, nor its release, nor "right held" on mouse moves meanwhile. Only a press that started in Selfie is kept -
// one held from before goes through as it was (its release too: the game never thinks it's still held).
internal sealed class PhoneMouse {
    private delegate nint SubclassProc(nint window, uint message, nint wParam, nint lParam, nuint id, nuint data);
    [DllImport("comctl32.dll")] private static extern bool SetWindowSubclass(nint window, SubclassProc proc, nuint id, nuint data);
    [DllImport("comctl32.dll")] private static extern bool RemoveWindowSubclass(nint window, SubclassProc proc, nuint id);
    [DllImport("user32.dll")] private static extern int GetSystemMetrics(int what);
    [DllImport("comctl32.dll")] private static extern nint DefSubclassProc(nint window, uint message, nint wParam, nint lParam);

    private const uint WmMouseMove = 0x0200, WmLButtonDown = 0x0201, WmLButtonUp = 0x0202, WmLButtonDblClk = 0x0203, WmRButtonDown = 0x0204, WmRButtonUp = 0x0205, WmRButtonDblClk = 0x0206, WmMouseWheel = 0x020A;
    private const nint MkLButton = 0x0001, MkRButton = 0x0002;
    private const nuint Id = 0x534C4150;   // ("SLAP")

    private volatile bool crouchWants, phoneWants;     // (whose the wheel is: the crouch key held; the phone camera's up - its zoom)
    private int crouchTurned, phoneTurned;             // (the wheel's turns, in 120ths, since each last took them)
    private volatile bool clicksOurs, leftKept;        // (the mouse rests on something of ours; a left press of it swallowed: its moves, its release are too)
    private volatile bool rightWanted;                 // (Selfie up)
    private volatile bool rightKept;                   // (a right press swallowed: its moves / release are too)
    private int rightClicks;                           // (...not yet taken)
    private volatile bool rightTold;                   // (...it was on something of ours: ImGui has it)
    private readonly ConcurrentQueue<(ImGuiMouseButton Button, bool Down)> presses = new();   // (swallowed, and not handed to ImGui yet)
    private volatile bool leftLate, rightLate;         // (seen to be up before the window said so: should it say so yet, that's ours too)
    /// <summary>Is that button of the mouse down, whatever the window has been told? (Tests: their own.)</summary>
    private Func<ImGuiMouseButton, bool> held = static button => (Keys.GetAsyncKeyState((button == ImGuiMouseButton.Left) == (GetSystemMetrics(23) == 0) ? 0x01 : 0x02) & 0x8000) != 0;

    // (if it couldn't be taken off the window on unload, it's kept alive passing everything on - never a call into freed code)
    private SubclassProc? proc;
    private nint window;

    /// <summary>The wheel's the crouch's: not the camera's, nor anything else's.</summary>
    internal bool CrouchHasWheel => crouchWants;
    internal void WheelForCrouch(bool wanted) => crouchWants = wanted;
    /// <summary>Wheel notches since last asked (+: away from you).</summary>
    internal float TakeCrouchWheel() => Interlocked.Exchange(ref crouchTurned, 0) / 120f;

    /// <summary>The wheel counted for the phone from now on (the game gets it too).</summary>
    internal void WheelForPhone(bool wanted) {
        if(wanted) TakePhoneWheel();   // (nothing from before it came out)
        phoneWants = wanted;
    }
    /// <summary>Wheel notches since last asked (+: away from you - zoom in).</summary>
    internal float TakePhoneWheel() => Interlocked.Exchange(ref phoneTurned, 0) / 120f;

    /// <summary>(Every frame) the mouse only rests on something of ours: a click on it is kept from the game here. ImGui isn't asked to have the mouse for it: Dalamud
    /// then took the wheel as well, before the window or anything on it got to see it, and the camera didn't zoom.</summary>
    internal void ClicksForUs(bool on) => clicksOurs = on;

    /// <summary>(Every frame, before ImGui's) those clicks handed to ImGui, which nobody else does: Dalamud tells it of a press only while ImGui has the mouse already, and
    /// until it has, takes every button down for up again each frame. So first the mouse is asked for, and a frame later the press goes in.</summary>
    internal void HandOver() {
        // (let go of outside the window, as another one came up: nobody says so. It stayed ours for good then, and nothing in the game could be clicked any more)
        if(leftKept && !held(ImGuiMouseButton.Left)) { (leftKept, leftLate) = (false, true); presses.Enqueue((ImGuiMouseButton.Left, false)); }
        if(rightTold && !held(ImGuiMouseButton.Right)) { (rightKept, rightTold, rightLate) = (false, false, true); presses.Enqueue((ImGuiMouseButton.Right, false)); }
        if(presses.IsEmpty && !leftKept && !rightTold) return;
        ImGui.SetNextFrameWantCaptureMouse(true);   // (as long as it's held: all of the mouse is ours)
        var io = ImGui.GetIO();
        if(!io.WantCaptureMouse) return;
        while(presses.TryDequeue(out var press)) io.AddMouseButtonEvent((int)press.Button, press.Down);
    }

    internal void KeepRight(bool wanted) => rightWanted = wanted;
    /// <summary>Right clicks kept from the game since last asked.</summary>
    internal int TakeRightClicks() => Interlocked.Exchange(ref rightClicks, 0);

    /// <summary>(The game's main thread - it owns the window) the subclass put on once.</summary>
    internal unsafe void On() {
        if(proc != null) return;
        try {
            var framework = FFXIVClientStructs.FFXIV.Client.System.Framework.Framework.Instance();
            var its = framework != null && framework->GameWindow != null ? framework->GameWindow->WindowHandle : 0;
            if(its == 0) return;
            var made = new SubclassProc(Detour);
            if(!SetWindowSubclass(its, made, Id, 0)) { Log.Warning("[phone] couldn't watch the mouse"); proc = made; return; }
            proc = made;
            window = its;
        } catch(Exception ex) {
            Log.Warning($"[phone] couldn't watch the mouse ({ex})");
            proc = new SubclassProc(Detour);   // (not tried again)
        }
    }

    internal void Off() {
        rightWanted = clicksOurs = false;
        presses.Clear();
        if(proc is not { } its || window == 0) return;
        var on = window;
        try {
            // (taken off on the thread that put it on - the game's main one)
            var task = Framework.RunOnFrameworkThread(() => RemoveWindowSubclass(on, its, Id));
            if(task.Wait(2000) && task.Result) { window = 0; proc = null; rightKept = false; return; }
        } catch(Exception ex) { Log.Warning($"[phone] mouse watch: {ex}"); }
        // (couldn't take it off: kept alive - it only passes things on now)
        GCHandle.Alloc(its);
        Log.Warning("[phone] the mouse watch couldn't be taken off - left passing everything on");
    }

    private nint Detour(nint window, uint message, nint wParam, nint lParam, nuint id, nuint data) {
        try { if(Keeps(message, ref wParam)) return 0; } catch(Exception) { }
        return DefSubclassProc(window, message, wParam, lParam);
    }

    /// <summary>One of the window's messages: whether it's kept from the game - if not, what's passed on of it.</summary>
    private bool Keeps(uint message, ref nint wParam) {
        switch(message) {
            case WmRButtonDown or WmRButtonDblClk when rightWanted:
                rightKept = true;
                Interlocked.Increment(ref rightClicks);   // (a right click in Selfie: the phone to the other hand)
                return true;
            case WmLButtonDown or WmLButtonDblClk:
                (leftKept, leftLate) = (clicksOurs, false);
                if(leftKept) presses.Enqueue((ImGuiMouseButton.Left, true));
                return leftKept;
            case WmLButtonUp when leftKept:
                leftKept = false;
                presses.Enqueue((ImGuiMouseButton.Left, false));
                return true;
            case WmLButtonUp when leftLate:
                leftLate = false;
                return true;
            case WmRButtonUp when rightLate:
                rightLate = false;
                return true;
            case WmRButtonDown or WmRButtonDblClk:
                rightLate = false;
                rightKept = rightTold = clicksOurs;   // (a press the game gets: its release is the game's too)
                if(rightTold) presses.Enqueue((ImGuiMouseButton.Right, true));
                return rightKept;
            case WmRButtonUp when rightKept:
                rightKept = false;
                if(rightTold) presses.Enqueue((ImGuiMouseButton.Right, false));
                rightTold = false;
                return true;
            case WmMouseWheel when crouchWants:   // (the crouch key held: the wheel's the crouch's - and not the camera's)
                Interlocked.Add(ref crouchTurned, (short)(((long)wParam >> 16) & 0xFFFF));
                return true;
            case WmMouseWheel when phoneWants:
                Interlocked.Add(ref phoneTurned, (short)(((long)wParam >> 16) & 0xFFFF));
                break;
            case WmMouseMove when rightKept || leftKept:
                if(rightKept) wParam &= ~MkRButton;
                if(leftKept) wParam &= ~MkLButton;
                break;
        }
        return false;
    }
}
