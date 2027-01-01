using Dalamud.Bindings.ImGui;

namespace GrabbySlappy;

/// <summary>The ticks under the sliders of the cum settings.</summary>
internal static class CumTicks {
    internal static bool Draw(Settings config, Settings mainConfig) {
        var changed = UiToggle("Stays on you through zone changes##cum", ref mainConfig.CumThroughZones);
        if(ImGui.IsItemHovered()) PluginTip.Text("Cum on your own body comes along to another zone or world. Your pairs see it there too.");
        changed |= ResetIcon(mainConfig, nameof(Settings.CumThroughZones));
        changed |= UiToggle("Eyes close when hit##cum", ref config.CumEyeClose);
        if(ImGui.IsItemHovered()) PluginTip.Text("Closes an eye when cum lands on or near it.");
        return changed | ResetIcon(config, nameof(Settings.CumEyeClose));
    }
}
