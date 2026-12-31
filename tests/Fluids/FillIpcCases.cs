using System;
using System.Collections.Concurrent;
using System.Linq;
using static GrabbySlappy.Tests.Program;

namespace GrabbySlappy.Tests;

internal static class FillIpcCases {
    private static void Run() {
        var me = Headless.Someone("Self", 0, default);
        Headless.Around(me);
        try {
            var h = Headless.Start();
            h.Setting("Enabled", true);
            Headless.Answer("IFramework.IsInFrameworkUpdateThread", _ => true);
            var fill = (Func<int,(float Amount, float Capacity, bool Draining)>)h.Ipc["GrabbySlappy.Heart.Fill"].Answers!;
            var push = (Func<int,float,bool>)h.Ipc["GrabbySlappy.Heart.PushOut"].Answers!;
            Check("fill gate rejects invalid spots", fill(2) == default && !push(2, 50) && !push(0, float.NaN));
            for(var i = 0; i < 2; i++) {
                Headless.Set(h.Call("HoleIn", h.Settings, i)!, "Set", true);
                h.Call("flood.FillFrom", i, (nint)0);
            }
            Check("missing style uses standard amount", fill(0) == (100f,300f,false) && fill(1) == (100f,500f,false));
            Check("automatic release picks rear", push(-1, 50) && fill(1).Draining && !fill(0).Draining);

            var client = Headless.New("SyncClient");
            (h["sync"], h["syncUid"]) = (client, "TESTASELF4");
            var queue = (ConcurrentQueue<string>)Headless.Field(client.GetType(), "outbox")!.GetValue(client)!;
            string Send() {
                Headless.Set(h.Its("stateOut"), "sentAt", DateTime.MinValue);
                Headless.Set(h.Its("stateOut"), "lookedAt", 0L);
                h.Call("serverLink.SendState", h.Get(Headless.OwnHands));
                return queue.LastOrDefault() ?? "";
            }
            h.Call("drips.HoleDripSent", 0, false);
            for(var i = 0; i < 257; i++) queue.Enqueue("");
            Send();
            queue.Clear();
            var start = Send();
            Check("queue full retries one measured start and drip", start.Contains("\"fd\":[1,1,0]") && start.Contains("\"fd2\":[1,500]") && start.Contains("\"hd\":[1,0,0]"));
            queue.Clear();
            Check("no packet just to remove events", Send() == "");
            Check("cannot stop the other spot", !push(0, 0) && push(-1, 0) && !fill(1).Draining);
            var stop = Send();
            Check("stop cannot start a legacy flood", stop.Contains("\"fd2\":[1,0]") && !stop.Contains("\"fd\":") && !stop.Contains("\"hd\":"));
            var remote = Headless.New("RemotePlayer", ("Uid", "TESTAPAL22"), ("Owner", (nint)42));
            void Hear(string packet) {
                using var json = System.Text.Json.JsonDocument.Parse(packet);
                h.Call("flood.ReceiveFloodSync", remote, json.RootElement.GetProperty("d"));
            }
            int Waiting() => (int)((System.Collections.ICollection)h.Get("flood.remoteFloods")!).Count;
            Hear("{\"d\":{}}");
            Hear(start);
            Hear(start);
            Hear(stop);
            Check("a repeated packet and a stop queue only one remote stream", Waiting() == 1);
            Hear("{\"d\":{\"fd\":[2,1,0]}}");
            Check("legacy flood still plays without metadata", Waiting() == 2);
            h.Call("drips.HoleDripSent", 1, false);
            h.Call("serverLink.ResetSyncSession");
            h["syncUid"] = "TESTASELF4";
            queue.Clear();
            var again = Send();
            Check("reconnect drops old events", again.Length > 0 && !again.Contains("\"fd") && !again.Contains("\"hd\":"));
            h.Call("keptFluid.ClearScene");
            Check("a scene redraw preserves fill levels", fill(1).Amount > 0);
            h.Call("keptFluid.AskCleanSelf");
            Check("clean self preserves levels", fill(0).Amount > 0);
            h.Call("keptFluid.AskCleanAll");
            Check("clean all clears both levels", fill(0).Amount == 0 && fill(1).Amount == 0);
        } finally {
            Headless.Answer("IFramework.IsInFrameworkUpdateThread", _ => false);
            Headless.Around();
        }
    }
}
