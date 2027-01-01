using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace GrabbySlappy.Tests;

/// <summary>Who carries whom, turned round (source/CarrySwap.cs): with a click of either, and only between two who agreed to the carry.</summary>
internal static partial class Wire {
    public static void CarrySwaps(Action<string, IReadOnlyList<string>, string> check) {
        var wrong = new List<string>();
        void Is(string what, bool ok, object? saw = null) { if(!ok) wrong.Add($"{what}{(saw == null ? "" : $": {saw}")}"); }
        var (mine, theirs) = (Ident(Me), Ident(Pal));
        Headless h = null!;
        object remote = null!;
        var said = new List<string>();
        var active = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(Headless.Kind("CarryPoser+ActiveCarry")!))!;
        string Said() {
            h.Call("carryFrame.swap.Step");
            active.Clear();
            h.Call("carrying.FindMyCarries", Me.Address, mine, false, 0d, active);
            h.Call("carrying.CarryAnswers", Me.Address, mine, h.Call("carrying.FindPairCarries", Me.Address, mine, false, active), "");
            h.Call("carrying.CloseEmpty");
            return (string)h.Call("carryFrame.swap.State")!;
        }
        void Frames(int many) { for(var i = 0; i < many; i++) Said(); }
        void Hears(object state) {
            var d = JsonSerializer.SerializeToElement(state);
            h.Call("carrying.ReceiveCarry", remote, d);
            h.Call("carryFrame.swap.Receive", remote, d);
        }
        List<string> Carried() => ((IEnumerable)h.Get("carrying.carries")!).Cast<object>().Select(c => $"{Headless.Field(c.GetType(), "To")!.GetValue(c)} {Headless.Field(c.GetType(), "Kind")!.GetValue(c)} {Headless.Field(c.GetType(), "On")!.GetValue(c)}").ToList();
        nint By() => (nint)h.Get("carrying.carriedByOwner")!;
        object Window() => h.Get("carrying.carryWindow")!;
        bool Open(bool? now = null) { var p = Window().GetType().GetProperty("IsOpen")!; if(now is { } set) p.SetValue(Window(), set); return (bool)p.GetValue(Window())!; }
        void New(bool always) {
            h = Start();
            remote = ((IDictionary)h.Get("remotes")!)[PalUid]!;
            h["SyncPairs"] = new[] { Headless.New("SyncPair", ("Uid", PalUid), ("CarryOk", always)) };
            h["Enabled"] = true;
            h["ConsentNotifications"] = Enum.Parse(Headless.SettingsType.GetNestedType("ConsentDisplay")!, "DalamudToast");
            h["ConsentSound"] = 0;
            h.Put("byIdent", theirs, Pal.Address);
        }
        void Carrying(int kind) {
            Headless.Set(h.Call("carrying.CarryStart", Pal.Address, theirs, 0)!, "Kind", kind);
            Hears(new { cyk = new[] { mine } });
            Frames(1);
        }

        // ---- you carry them, and click
        New(false);
        h.Call("carryFrame.swap.Ask", Pal.Address);
        Is("nobody carried: nothing's asked", Said() == "", Said());
        Carrying(2);
        Is("you carry them", Carried().SequenceEqual([$"{theirs} 2 True"]) && By() == 0, string.Join("; ", Carried()));
        h.Call("carryFrame.swap.Ask", Pal.Address);
        Is("your click is told", Said() == $",\"cyw\":[\"{theirs}\",1]", Said());
        Frames(5);
        Is("...and they stay in your arms till they've done it", Carried().Count == 1 && By() == 0);
        Hears(new { cys = new[] { new object[] { mine, 2, 0 } } });
        Frames(1);
        Is("they've taken you up: carried, at once, with no question", Carried().Count == 0 && By() == Pal.Address && Equals(h.Get("carryAsking"), ""), $"{string.Join("; ", Carried())}, by {By()}, asking {h.Get("carryAsking")}");
        Is("...and your yes is told them", ((string)h.Call("carrying.CarryState")!).Contains($"\"cyk\":[\"{mine}\"]") || ((string)h.Call("carrying.CarryState")!).Contains($"\"cyk\":[\"{theirs}\"]"), h.Call("carrying.CarryState"));
        Hears(new { cys = Array.Empty<object>() });
        Frames(1);
        h.Put("onceAt", ('c', PalUid), -10d);
        Frames(1);
        Hears(new { cys = new[] { new object[] { mine, 2, 0 } } });
        Frames(1);
        Is("put down, the yes was for that once", By() == 0);

        // ---- they carry you, and click
        New(true);
        Hears(new { cys = new[] { new object[] { mine, 3, 0 } } });
        Frames(1);
        Is("they carry you, and the window's there", By() == Pal.Address && Open());
        var asks = new { cys = new[] { new object[] { mine, 3, 0 } }, cyw = new object[] { mine, 7 } };
        Hears(new { cys = new[] { new object[] { mine, 3, 0 } }, cyw = new object[] { Ident(Other), 1 } });
        Is("somebody else meant: nothing", Carried().Count == 0);
        Hears(asks);
        Frames(1);
        Is("their click: you carry them, the same way, before their yes has come", Carried().SequenceEqual([$"{theirs} 3 True"]) && By() == 0, $"{string.Join("; ", Carried())}, by {By()}");
        Hears(new { cyk = new[] { mine }, cyw = new object[] { mine, 7 } });
        Frames(3);
        Is("...and with it", Carried().SequenceEqual([$"{theirs} 3 True"]));
        h.Call("carrying.CarryStop", "");
        Hears(new { cys = new[] { new object[] { mine, 3, 0 } }, cyw = new object[] { mine, 7 } });
        Frames(2);
        Is("the same click heard again does nothing", Carried().Count == 0 && By() == Pal.Address, string.Join("; ", Carried()));

        // ---- they're carried, and ask to carry you
        foreach(var choice in new[] { "Deny", "Once" }) {
            New(false);
            Carrying(0);
            Hears(new { cyk = new[] { mine }, cyw = new object[] { mine, 1 } });
            Frames(2);
            Is("carried, they ask: you're asked", Equals(h.Get("carryAsking"), PalUid) && Carried().Count == 1, h.Get("carryAsking"));
            if(((IDictionary)h.Get("consentToasts")!)["carry"] is not { } toast) { wrong.Add("no question"); continue; }
            Headless.Set(toast, "choice", Enum.Parse(Headless.Kind("ConsentChoice")!, choice));
            Frames(1);
            h.Call("CloseConsentToasts", true);
            Frames(1);
            Is($"...{choice}", Said() == (choice == "Once" ? $",\"cyw\":[\"{theirs}\",1]" : "") && Carried().Count == 1, Said());
        }

        // ---- not agreed to
        New(false);
        Hears(new { cys = new[] { new object[] { mine, 0, 0 } }, cyw = new object[] { mine, 1 } });
        Frames(2);
        Is("a carry you haven't said yes to can't be swapped", Carried().Count == 0 && By() == 0 && !(bool)h.Call("carryFrame.swap.Can", Pal.Address)!);

        // ---- the window
        New(false);
        Carrying(0);
        Is("open as you pick them up", Open());
        Open(false);
        h.Call("carrying.CarryCommand", -1);
        Is("closed, the command opens it", Open() && Carried().Count == 1);
        h.Call("carrying.CarryStop", "");
        Frames(1);
        Is("nobody carried: gone by itself, folded up or not", !Open());
        check("who carries whom turned round, and the window back", wrong, "both ways");
    }
}
