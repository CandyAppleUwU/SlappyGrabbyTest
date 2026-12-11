using System;
using Dalamud.Game.Gui.Dtr;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.IoC;
using Dalamud.Plugin.Services;

namespace GrabbySlappy;

// The game's server info bar (top right): how many pairs are near you - an X while sync isn't connected or the plugin's
// off. Off unless turned on (Settings, General). Clicked: the main window.
public sealed partial class Plugin {
    [PluginService] public static IDtrBar DtrBar { get; private set; } = null!;

    private IDtrBarEntry? dtrEntry;
    private static readonly string DtrIcon = ((char)Dalamud.Game.Text.SeIconChar.BoxedLetterS).ToString();   // (Slappy's mark in the bar)
    private const string DtrCross = "\uE04C";   // (the X other sync plugins show too: not connected)
    private string dtrShown = string.Empty;
    private DateTime dtrAt;

    private volatile bool dtrClicked;

    private void UpdateServerInfoBar() {
        if(dtrClicked) { dtrClicked = false; settingsWindow.IsOpen = !settingsWindow.IsOpen; }
        if(!config.ServerInfoBar) { RemoveServerInfoBar(); return; }
        if((DateTime.UtcNow - dtrAt).TotalSeconds < 0.5 && dtrEntry != null) return;
        dtrAt = DateTime.UtcNow;
        if(dtrEntry == null) {
            dtrEntry = DtrBar.Get("Slappy & Grabby");
            dtrEntry.OnClick = _ => dtrClicked = true;   // (opened on the UI thread, next frame - as /slappy does)
            dtrShown = string.Empty;
        }
        string text, tip;
        if(!config.Enabled) { text = $"{DtrIcon} {DtrCross}"; tip = "Slappy & Grabby: turned off"; }
        else if(!config.SyncEnabled || sync == null || syncUid.Length == 0 || sync.Status != "Connected") {
            text = $"{DtrIcon} {DtrCross}";
            tip = !config.SyncEnabled ? "Slappy & Grabby: sync is off" : $"Slappy & Grabby: not connected ({sync?.Status ?? "waiting"})";
        } else {
            var near = 0;
            foreach(var remote in remotes.Values) if(remote.Owner != 0) near++;
            text = $"{DtrIcon} {near}";
            tip = $"Slappy & Grabby: {near} paired near you";
        }
        var key = text + "|" + tip;
        if(key == dtrShown) return;
        dtrShown = key;
        dtrEntry.Text = new SeString(new Dalamud.Game.Text.SeStringHandling.Payloads.TextPayload(text));
        dtrEntry.Tooltip = new SeString(new Dalamud.Game.Text.SeStringHandling.Payloads.TextPayload(tip));
        dtrEntry.Shown = true;
    }

    private void RemoveServerInfoBar() {
        if(dtrEntry == null) return;
        try { dtrEntry.Remove(); } catch(Exception) { }
        dtrEntry = null;
        dtrShown = string.Empty;
    }
}
