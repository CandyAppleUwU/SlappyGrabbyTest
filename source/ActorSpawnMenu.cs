using Dalamud.Bindings.ImGui;
using Dalamud.Interface.ImGuiFileDialog;

namespace GrabbySlappy;

/// <summary>What a new actor can be made from, as a menu - and the window that picks its MCDF file.</summary>
internal sealed class ActorSpawnMenu(Actors ownActors, ActorPresetsWindow presetsWindow) {
    private readonly FileDialogManager actorFiles = new();

    /// <summary>(Each frame of the window it's in) the file picker and the presets' window, while they're open.</summary>
    internal void DrawDialogs() {
        actorFiles.Draw();
        presetsWindow.Draw();
    }

    /// <summary>(As its popup is opened) what other plugins have is read.</summary>
    internal void Opening() => presetsWindow.ReadOfOthers();

    /// <summary>The choices, inside an open popup.</summary>
    internal void Draw() {
        if(ImGui.Selectable("Clone of you")) ownActors.SpawnActorClone();
        if(ImGui.Selectable("From MCDF file..."))
            actorFiles.OpenFileDialog("Pick an MCDF file", "MCDF{.mcdf}", (ok, path) => { if(ok && !string.IsNullOrEmpty(path)) ownActors.SpawnActorFromFile(path); });
        presetsWindow.DrawMenu();
    }
}
