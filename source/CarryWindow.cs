using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace GrabbySlappy;

/// <summary>Whom you carry, in four places: their way of being carried, putting them down, and where they sit off it. Carried yourself: who by, and getting down.</summary>
internal sealed class CarryWindow : ZoomWindow {
    private readonly Carrying carrying;
    private readonly CarrySwap swap;
    private readonly CarryEdits edits;

    internal CarryWindow(Carrying carrying, CarrySwap swap, CarryEdits edits) : base("Carrying###GrabbySlappyCarry", ImGuiWindowFlags.AlwaysAutoResize, whole: true) =>
        (this.carrying, this.swap, this.edits) = (carrying, swap, edits);

    protected override void DrawBody() {
        if(carrying.CarriedBy != 0) DrawCarried(MathF.Max(195 * UiScale, ImGui.GetFontSize() * 13f) * 2 + ImGui.GetStyle().CellPadding.X * 4);
        if(carrying.Ones.Count > 0) DrawCarrying();
    }

    /// <summary>The heading, and at its end the button that turns it round: with the one there is, or whom you pick.</summary>
    private void Heading(string text, float full, ReadOnlySpan<(nint Who, string Name)> with) {
        var high = ImGui.GetFontSize() * 1.6f;
        Look.PanelHeading(text, FontAwesomeIcon.PeopleCarry, full - high - ImGui.GetStyle().ItemInnerSpacing.X);
        ImGui.SameLine(0, ImGui.GetStyle().ItemInnerSpacing.X);
        ImGui.BeginDisabled(with.Length == 0 || swap.Waiting);
        var clicked = Look.ActionButton("##swap" + text, FontAwesomeIcon.ExchangeAlt, null, new Vector2(high), swap.Waiting, Look.PanelAccent, Look.PanelSelection);
        ImGui.EndDisabled();
        if(ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            PluginTip.Text(with.Length == 0 ? "Swap who carries whom. Works with a pair who agreed to the carry." : swap.Waiting ? "Waiting for them to swap." : "Swap who carries whom.");
        if(clicked && with.Length == 1) swap.Ask(with[0].Who);
        else if(clicked) ImGui.OpenPopup("##swapwith");
        if(!PluginTip.BeginPopup("##swapwith")) return;
        foreach(var (who, name) in with) if(ImGui.Selectable($"{name}##swap{who:X}")) swap.Ask(who);
        PluginTip.EndPopup();
    }

    private void DrawCarried(float full) {
        Heading("Carried", full, swap.Can(carrying.CarriedBy) ? [(carrying.CarriedBy, carrying.CarrierName)] : []);
        var kind = carrying.CarriedKind;
        ImGui.TextUnformatted($"{carrying.CarrierName} is carrying you");
        if(kind >= 0) ImGui.TextDisabled(CarryData.Names[Math.Clamp(kind, 0, CarryData.Names.Length - 1)]);
        if(Look.ToolButton("Get down", FontAwesomeIcon.Times, full, Look.Coral)) carrying.GetDown();
        ResetLimbs("Reset hands and feet", kind, CarryEdits.Role.Carried, full);
    }

    private void ResetLimbs(string label, int kind, CarryEdits.Role role, float full) {
        if(kind >= 0 && edits.Any(kind, role) && Look.ToolButton(label, FontAwesomeIcon.Redo, full, Look.PanelAccent, hint: "For this way of carrying.")) edits.Reset(kind, role);
    }

    private void DrawCarrying() {
        var scale = UiScale;
        // four places, like the leashes' window: someone there - their name (a click: the next way of carrying
        // them) and a red x beside it (put down); nobody - a click picks your target up into it
        var width = MathF.Max(195 * scale, ImGui.GetFontSize()*13f);
        var full = width * 2 + ImGui.GetStyle().CellPadding.X * 4;
        Span<(nint, string)> with = new (nint, string)[Carrying.CarryMost];
        var (pairs, held) = (0, default(Carrying.CarryOne));
        foreach(var c in carrying.Ones) {
            if(c.On && (held == null || c.Slot < held.Slot)) held = c;
            if(c.On && pairs < with.Length && swap.Can(c.Target)) with[pairs++] = (c.Target, c.Name);
        }
        Heading("Carrying", full, with[..pairs]);
        var height = 26 * scale;
        Carrying.CarryOne? down = null;
        // (as wide as its columns, whatever the window is now: as wide as the window, it was cut off when it grew - and
        // the window, sized to what's drawn, never grew to fit)
        if(ImGui.BeginTable("##carried", 2, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.NoHostExtendX, new Vector2(width * 2 + ImGui.GetStyle().CellPadding.X * 4, 0))) {
            ImGui.TableSetupColumn("##a", ImGuiTableColumnFlags.WidthFixed, width);
            ImGui.TableSetupColumn("##b", ImGuiTableColumnFlags.WidthFixed, width);
            for(var slot = 0; slot < Carrying.CarryMost; slot++) {
                if(slot % 2 == 0) ImGui.TableNextRow();
                ImGui.TableNextColumn();
                Carrying.CarryOne? one = null;
                foreach(var c in carrying.Ones) if(c.Slot == slot) one = c;
                var label = $"{slot + 1}.  {(one != null ? (one.Name.Length > 0 ? one.Name : "?") + (one.On ? string.Empty : "  (asking)") : "Pick up target")}##carry{slot}";
                if(one != null) ImGui.PushStyleColor(ImGuiCol.Button, Look.PanelSelection);
                var clicked = ImGui.Button(label, new Vector2(one != null ? width - height - 3 * scale : width, height));
                if(one != null) ImGui.PopStyleColor();
                if(one == null) {
                    if(ImGui.IsItemHovered()) PluginTip.Show(null, "Stand next to your target.", ("Pick up here", "LMB"));
                    if(clicked) carrying.CarryCommand(slot);
                    ImGui.TextDisabled(" ");
                    continue;
                }
                if(ImGui.IsItemHovered()) PluginTip.Show(CarryData.Names[Math.Clamp(one.Kind, 0, CarryData.Names.Length - 1)], "Cycle poses with /slappy cpose while targeting them.",
                    ("Next pose", "LMB"), ("Choose pose", "RMB"));
                if(clicked) carrying.CarryNext(one);
                // (a right click: every way of carrying, to pick one straight off)
                if(ImGui.IsItemClicked(ImGuiMouseButton.Right)) ImGui.OpenPopup($"##carrykinds{slot}");
                if(PluginTip.BeginPopup($"##carrykinds{slot}")) {
                    foreach(var kind in CarryData.Order)
                        if(carrying.CarryOffered(kind, Objects.LocalPlayer?.Address ?? 0, one.Target) && ImGui.Selectable($"{CarryData.Names[kind]}##carrykind{slot}_{kind}", kind == one.Kind)) carrying.CarrySetKind(one, kind);
                    PluginTip.EndPopup();
                }
                ImGui.SameLine(0, 3 * scale);
                if(Look.ActionButton($"##down{slot}",FontAwesomeIcon.Times,null,new Vector2(height),false,Look.Coral,Look.Stop)) down = one;
                if(ImGui.IsItemHovered()) PluginTip.Text($"Put {one.Name} down");
                ImGui.TextDisabled(CarryData.Names[Math.Clamp(one.Kind, 0, CarryData.Names.Length - 1)]);
            }
            ImGui.EndTable();
        }
        if(down != null) carrying.CarryStopOne(down, "put down.");
        if(carrying.Ones.Count > 1 && Look.ToolButton("Put everyone down",FontAwesomeIcon.Stop,full,Look.Coral)) carrying.CarryStop("everyone put down.");
        DrawPosition(full);
        if(held == null) return;
        ResetLimbs("Reset my hands", held.Kind, CarryEdits.Role.Carrier, full);
        ResetLimbs("Reset their hands and feet", held.Kind, CarryEdits.Role.Yours, full);
    }

    private int nudged = -1;   // (which of the ones you carry the sliders move)

    private void DrawPosition(float full) {
        Carrying.CarryOne? one = null, first = null;
        var count = 0;
        foreach(var c in carrying.Ones) {
            if(!c.On) continue;
            count++;
            if(first == null || c.Slot < first.Slot) first = c;
            if(c.Slot == nudged) one = c;
        }
        one ??= first;
        if(one == null || CarryNudges.At(one.Slot, one.Kind) is not (>= 0 and var at)) return;
        nudged = one.Slot;
        Look.PanelHeading("Position and rotation",FontAwesomeIcon.ArrowsAlt,full);
        if(count > 1)
            foreach(var c in carrying.Ones.OrderBy(c => c.Slot)) {
                if(!c.On) continue;
                if(ImGui.RadioButton($"{c.Slot + 1}. {(c.Name.Length > 0 ? c.Name : "?")}##carrynudge{c.Slot}", c.Slot == nudged)) nudged = c.Slot;
                ImGui.SameLine();
            }
        if(count > 1) ImGui.NewLine();
        var keep = false;
        ref var off = ref carrying.Nudges.Move(at);
        ref var turn = ref carrying.Nudges.Turn(at);
        // (where: on the left - turned: on the right, row by row)
        if(ImGui.BeginTable("##carrynudges", 2, ImGuiTableFlags.SizingFixedFit)) {
            void Row(string move, ref float m, string turnLabel, ref float r) {
                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                ImGui.SetNextItemWidth(110 * UiScale);
                // (dragged, not slid: a millimetre a pixel - fine enough to set a hand just so; shift: faster, alt: finer still; ctrl+click to type one)
                ImGui.DragFloat(move, ref m, CarryNudges.DragStep(0.001f), -2f, 2f, "%.3f m");
                keep |= ImGui.IsItemDeactivatedAfterEdit();
                ImGui.TableNextColumn();
                ImGui.SetNextItemWidth(110 * UiScale);
                ImGui.DragFloat(turnLabel, ref r, CarryNudges.DragStep(0.2f), -180f, 180f, "%.1f\u00b0");
                keep |= ImGui.IsItemDeactivatedAfterEdit();
            }
            Row("Left / right##carrydevx", ref off.X, "Tilt fwd / back##carryrotx", ref turn.X);
            Row("Up / down##carrydevy", ref off.Y, "Turn##carryroty", ref turn.Y);
            Row("Forward / back##carrydevz", ref off.Z, "Roll##carryrotz", ref turn.Z);
            ImGui.EndTable();
        }
        off = Vector3.Clamp(off, new Vector3(-2f), new Vector3(2f));
        turn = Vector3.Clamp(turn, new Vector3(-180f), new Vector3(180f));
        if(Look.ToolButton("Reset position",FontAwesomeIcon.Redo,full,Look.PanelAccent,
            hint:"Reset position and rotation for this slot and pose.")) { off = default; turn = default; keep = true; }
        if(keep) carrying.Nudges.Keep();
    }
}
