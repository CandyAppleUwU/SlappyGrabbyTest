using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Interface;
using Dalamud.Interface.Windowing;

namespace GrabbySlappy;

public sealed partial class Plugin {
    internal sealed class SettingsWindow : Window {
        private readonly Plugin plugin;

        public SettingsWindow(Plugin plugin) : base($"Slappy & Grabby {BuildVersion}###GrabbySlappy") {
            this.plugin = plugin;
            // (resizable - its shape kept: dragged wider or taller, all of it grows with it, text, tiles, buttons; smaller,
            // all of it shrinks - nothing's ever cut off)
            Flags = ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;
            Size = new Vector2(560, 420);
            SizeCondition = ImGuiCond.FirstUseEver;
        }

        // (how much bigger or smaller than as it comes it's drawn - from how wide the window's been made: 0.7 up to 2)
        private static float zoom = 1f;
        private float baseWidth;
        private const float MinZoom = 0.7f;
        private float baseHeight;       // (how tall what's in it is, as it comes - last frame's)
        private Vector2 lastSize;       // (the window's size as last set - which side was dragged since)
        private float kept = 1f;        // (how big it's drawn, kept between frames)

        // (the colours it's drawn in: warm - coral, teal, amber on charcoal)
        internal static readonly Vector4 White = new(1f, 1f, 1f, 1f);
        internal static readonly Vector4 Coral = new(1f, 0.45f, 0.4f, 1f);
        internal static readonly Vector4 CoralLit = new(0.84f, 0.3f, 0.27f, 1f);
        internal static readonly Vector4 Teal = new(0.28f, 0.84f, 0.74f, 1f);
        internal static readonly Vector4 TealLit = new(0.12f, 0.56f, 0.49f, 1f);
        internal static readonly Vector4 Amber = new(1f, 0.72f, 0.3f, 1f);
        internal static readonly Vector4 AmberLit = new(0.82f, 0.5f, 0.12f, 1f);
        internal static readonly Vector4 Sky = new(0.45f, 0.72f, 1f, 1f);
        internal static readonly Vector4 Muted = new(0.66f, 0.62f, 0.6f, 1f);
        internal static readonly Vector4 Soft = new(0.93f, 0.9f, 0.87f, 1f);
        internal static readonly Vector4 Good = new(0.5f, 0.92f, 0.55f, 1f);
        internal static readonly Vector4 Wait = new(1f, 0.8f, 0.4f, 1f);
        // (the panels' and tiles' grounds: the Dalamud theme's own - its frames, its buttons)
        internal static Vector4 CardBg => Theme(ImGuiCol.FrameBg);
        internal static Vector4 TileBg => Theme(ImGuiCol.Button);
        internal static Vector4 TileHover => Theme(ImGuiCol.ButtonHovered);
        private static Vector4 Theme(ImGuiCol which) => ImGui.ColorConvertU32ToFloat4(ImGui.GetColorU32(which));
        internal static readonly Vector4 Stop = new(0.78f, 0.14f, 0.16f, 1f);
        internal static readonly Vector4 StopHover = new(0.92f, 0.22f, 0.24f, 1f);

        private bool syncOpen;
        private bool compact;        // (every section folded: the compact window)
        private bool narrow;         // (once compact: the window stays that narrow - sections unfolded wrap into it; dragged wider: the full layout)
        private float lastCardHeight;
        private bool resizing;
        private Vector2 resizeFrom;
        private int keysDrawnFrame;  // (the frame the keybinds tab caught keys in - not caught twice)
        // (sync: folded away each time the window opens; the DPS: as you last left it - open to begin with)
        public override void OnOpen() {
            syncOpen = false;
            // (the first time: the introduction over it)
            if(!plugin.config.IntroSeen) plugin.introWindow.IsOpen = true;
        }

        public override void Draw() {
            var config = plugin.config;
            var changed = false;
            var style = ImGui.GetStyle();
            if(!string.IsNullOrEmpty(plugin.hookProblem)) {
                ImGui.TextColored(new Vector4(1f, 0.4f, 0.4f, 1f), plugin.hookProblem);
                ImGui.Spacing();
            }
            // the width everything's laid out to - worked out from what's in it (not the window's own width: lined up
            // to that, the auto-size could never shrink back)
            var left = ImGui.GetCursorPosX();
            // (its width as it comes - worked out at the font's own size; then everything as much bigger as the window's wider)
            zoom = 1f;
            ImGui.SetWindowFontScale(1f);
            compact = !config.TogetherOpen && !config.FunOpen && !config.DpsSectionOpen && !syncOpen;
            if(compact) narrow = true;
            // (Together, Fun and DPS all unfolded: the big window again - not a tower of them)
            if(narrow && config.TogetherOpen && config.FunOpen && config.DpsSectionOpen) { narrow = false; kept = MathF.Min(kept, 1f); }
            baseWidth = LayoutWidth(config);
            SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(80, 60), MaximumSize = new Vector2(4000, 4000) };
            // (how big: from the side that was dragged - its width, or its height - and then the window made just that size)
            var padding = ImGui.GetStyle().WindowPadding;
            var size = ImGui.GetWindowSize();
            var contentTop = ImGui.GetCursorStartPos().Y;
            var fromWidth = (size.X - padding.X * 2) / MathF.Max(baseWidth, 1f);
            var fromHeight = baseHeight > 1f ? (size.Y - contentTop - padding.Y) / baseHeight : fromWidth;
            // (only while it's being resized: otherwise the size stays put - something opening inside just makes it taller)
            var dx = MathF.Abs(size.X - lastSize.X);
            var dy = MathF.Abs(size.Y - lastSize.Y);
            // (being dragged: the window left the size the mouse gives it - set back each frame it flickered; snapped once let go)
            var wasResizing = resizing;
            resizing = ImGui.IsMouseDown(ImGuiMouseButton.Left) && (resizing || dx > 1f || dy > 1f);
            if(resizing && !wasResizing) resizeFrom = lastSize;
            // (which side's being dragged: from the whole drag so far - frame by frame it swapped, the size jumping)
            var byWidth = !resizing || MathF.Abs(size.X - resizeFrom.X) >= MathF.Abs(size.Y - resizeFrom.Y);
            if(lastSize == default) kept = Math.Clamp(fromWidth, MinZoom, 2f);
            else if(dx > 1f || dy > 1f) {
                var wantZoom = (resizing ? byWidth : dx >= dy) ? fromWidth : fromHeight;
                // (narrow, dragged wide enough for the full layout: the full layout)
                if(narrow && !compact && (resizing ? byWidth : dx >= dy)) {
                    var full = FullLayoutWidth(config);
                    var fullZoom = (size.X - padding.X * 2) / MathF.Max(full, 1f);
                    if(fullZoom >= MinZoom + 0.05f) { narrow = false; baseWidth = full; wantZoom = fullZoom; }
                }
                // (dragged smaller than the full window goes: everything folds - the compact window)
                if(!compact && !narrow && (resizing ? byWidth : dx >= dy) && wantZoom < MinZoom - 0.02f) {
                    config.TogetherOpen = config.FunOpen = config.DpsSectionOpen = false;
                    syncOpen = false;
                    compact = narrow = true;
                    changed = true;
                    baseWidth = LayoutWidth(config);
                    wantZoom = (size.X - padding.X * 2) / MathF.Max(baseWidth, 1f);
                }
                kept = Math.Clamp(wantZoom, MinZoom, 2f);
            }
            zoom = kept;
            ImGui.SetWindowFontScale(zoom);
            var layout = baseWidth * zoom;
            plugin.layoutLeft = left;
            plugin.layoutWidth = layout;
            var draw = ImGui.GetWindowDrawList();
            // (a key being set from a button's right-click: caught here, the keybinds tab not open)
            if(plugin.CapturingKey != 0 && ImGui.GetFrameCount() != keysDrawnFrame) { plugin.CaptureGuardTick(); CaptureKey(config); }

            // ---- the header: the badge, the name - and under it whether you're connected; the round buttons at the right
            if(narrow) changed |= CompactHeader(layout);
            else {
                var top = ImGui.GetCursorScreenPos();
                var badge = 42 * Scale;   // (the header's height)
                ImGui.SetCursorScreenPos(top + new Vector2(2 * Scale, 0));
                ImGui.SetWindowFontScale(1.3f * zoom);
                ImGui.TextColored(White, "Slappy & Grabby");
                ImGui.SetWindowFontScale(zoom);
                ImGui.SameLine(0, 8 * Scale);
                ImGui.SetCursorPosY(ImGui.GetCursorPosY() + 2 * Scale);
                Pill($"EARLY BETA {BuildVersion}", Amber);
                ImGui.SetCursorScreenPos(top + new Vector2(2 * Scale, badge - ImGui.GetTextLineHeight()));
                string status;
                Vector4 colour;
                if(!config.Enabled) { status = "Slappy is off - sync disconnected"; colour = Muted; }
                else if(!config.SyncEnabled) { status = "Sync off - only you see what you do"; colour = Muted; }
                else {
                    plugin.KeepOnlineCount();
                    var state = plugin.sync?.Status ?? "Waiting for your character";
                    var connected = state == "Connected";
                    status = connected ? $"Connected  ·  {plugin.onlineText}" : state;
                    colour = connected ? Good : Wait;
                }
                var dot = ImGui.GetCursorScreenPos() + new Vector2(4 * Scale, ImGui.GetTextLineHeight() / 2);
                draw.AddCircleFilled(dot, 3.5f * Scale, ImGui.GetColorU32(colour));
                ImGui.SetCursorPosX(ImGui.GetCursorPosX() + 12 * Scale);
                ImGui.TextColored(colour, status);
                Tip(config.SyncEnabled ? "The sync server - and how many are connected to it right now. Your code and your pairs: Sync, below." : "Turn it on in Sync, below - your pairs then see what you do, and you theirs.");
                // (the round buttons: stats, keybinds, settings - Dev with the dev key - and Discord)
                var round = 32 * Scale;
                var discordWidth = MathF.Max(ImGui.CalcTextSize("Discord").X, ImGui.CalcTextSize("Ko-Fi").X) + 22 * Scale;
                var count = plugin.IsDev() ? 4 : 3;
                var x = top.X + layout - discordWidth - count * (round + 6 * Scale);
                ImGui.SetCursorScreenPos(new Vector2(x, top.Y + (badge - round) / 2));
                if(plugin.IsDev()) {
                    if(RoundIcon("dev", FontAwesomeIcon.Wrench, round)) plugin.devWindow.Toggle();
                    Tip("Dev tools");
                    ImGui.SameLine(0, 6 * Scale);
                }
                if(RoundIcon("stats", FontAwesomeIcon.ChartBar, round)) plugin.statsWindow.Toggle();
                Tip("Your stats");
                ImGui.SameLine(0, 6 * Scale);
                if(RoundIcon("keys", FontAwesomeIcon.Keyboard, round)) plugin.optionsWindow.ShowKeys();
                Tip("Keybinds - your keys, and when they work");
                ImGui.SameLine(0, 6 * Scale);
                if(RoundIcon("settings", FontAwesomeIcon.Cog, round)) plugin.optionsWindow.Toggle();
                Tip("Settings - consent, undress, sound, kissing, hand holding...");
                // (Discord over Ko-Fi: one button, split across)
                ImGui.SameLine(0, 6 * Scale);
                ImGui.SetCursorScreenPos(new Vector2(ImGui.GetCursorScreenPos().X, top.Y));
                SplitLinks(discordWidth, badge);
                // (a line under it all: coral into amber)
                var lineY = top.Y + badge + 10 * Scale;
                draw.AddRectFilledMultiColor(new Vector2(top.X, lineY), new Vector2(top.X + layout, lineY + 2 * Scale),
                    ImGui.GetColorU32(Coral), ImGui.GetColorU32(Amber), ImGui.GetColorU32(Amber), ImGui.GetColorU32(Coral));
                ImGui.SetCursorScreenPos(new Vector2(top.X, lineY + 12 * Scale));
            }

            // (the plugin off: everything below greyed out)
            ImGui.BeginDisabled(!config.Enabled);
            // ---- right now: what's going on with you - and STOP ALL beside it
            {
                var stopWidth = (narrow ? 34 : 150) * Scale;
                BeginCard(Coral);
                var cardStartY = ImGui.GetCursorPosY();
                CardTitle("Right now", Coral);
                nowRight = CardInsetLeft + layout - CardInset * 2 - stopWidth - 12 * Scale;
                var anything = false;
                anything |= NowDps();
                anything |= NowHands();
                foreach(var c in plugin.carries) { NowRow(FontAwesomeIcon.PeopleCarry, "Carrying", c.Name.Length > 0 ? c.Name : plugin.NameOf(c.Target), null); anything = true; }
                foreach(var l in plugin.leashLines) { NowRow(FontAwesomeIcon.Link, "Leash", $"on {plugin.NameOf(l.Actor)}", null); anything = true; }
                if(plugin.leashLines.Count == 0 && plugin.leashCarry) { NowRow(FontAwesomeIcon.Link, "Leash", "in your hands", null); anything = true; }
                if(plugin.fightOn) { NowRow(FontAwesomeIcon.FistRaised, "Fight", "you're in one", null); anything = true; }
                if(plugin.phoneUp) { NowRow(FontAwesomeIcon.MobileAlt, "Phone", "in your hand", null); anything = true; }
                if((config.DangleParts & LooseAll) != 0) { NowRow(FontAwesomeIcon.Feather, "Dangle", "your limbs hang loose", null); anything = true; }
                if(!anything) {
                    ImGui.TextColored(Muted, "Nothing going on.");
                    if(!narrow) ImGui.TextColored(Muted, "Target someone and pick something below.");
                }
                // (STOP ALL: at the card's right, as tall as what's beside it - at least a good big button)
                var rowsEnd = ImGui.GetCursorPosY();
                var height = MathF.Max(rowsEnd - cardStartY - style.ItemSpacing.Y, (narrow ? 44 : 64) * Scale);
                ImGui.SetCursorPos(new Vector2(CardInsetLeft + layout - CardInset * 2 - stopWidth, cardStartY));
                if(narrow ? StopCircle(CardInsetLeft + layout - CardInset * 2, cardStartY, stopWidth) : StopButton(new Vector2(stopWidth, height))) StopAll();
                if(narrow) Tip("STOP ALL");
                else Tip("Everything stops: every hand lets go, your leashes come back into your hands, you put down whoever you carry, all DPS ends,\nthe phone goes away, your limbs stop dangling, you leave a fight, nobody walks with you - and you slip off a pair's leash.\nSame as the let go of all key and /slappy stop.");
                ImGui.SetCursorPosY(MathF.Max(rowsEnd, cardStartY + height + style.ItemSpacing.Y));
                EndCard(layout);
            }

            // ---- together | fun: the commands as tiles, side by side - lit while they're going
            {
                var gap = 8 * Scale;
                var top = ImGui.GetCursorScreenPos();
                var tiles = new (string Id, FontAwesomeIcon Icon, string Label, bool Lit, Action Do, string Tip)[] {
                    ("hold", FontAwesomeIcon.HandHoldingHeart, "Hold Hands", plugin.AnyHandHeld(), plugin.HoldCommand, "Your target's hand taken (within 5 m) - their hand again: let go. Nobody targeted: let go of everyone.  (/slappy hold)"),
                    ("carry", FontAwesomeIcon.PeopleCarry, "Carry", plugin.carries.Count > 0, () => plugin.CarryCommand(), "Pick up your target (stand right by them) - a pair, who's asked first, or an NPC. Up to four at once.\nOn someone you carry: puts them down. Nobody targeted: the list of who you carry.  (/slappy carry)"),
                    ("kiss", FontAwesomeIcon.Kiss, "Kiss Target", plugin.kissTimedOn != 0, plugin.KissTargetCommand, "A short kiss on your target, right by you - a pair is asked first, unless they always allow you.  (/slappy kiss target)"),
                    ("hug", FontAwesomeIcon.Heart, "Hug", plugin.hugOn != 0, plugin.HugCommand, "Your arms round your target, from wherever you stand by them - again: let go.  (/slappy hug)"),
                    ("leash", FontAwesomeIcon.Link, "Leash", plugin.leashLines.Count > 0 || plugin.leashCarry, () => plugin.LeashCommand(null), "Pick a leash and take it in your hands, then hold Ctrl or Alt and click someone close to clip it on.  (/slappy leash)"),
                };
                var fun = new (string Id, FontAwesomeIcon Icon, string Label, bool Lit, Action Do, string Tip)[] {
                    ("fight", FontAwesomeIcon.FistRaised, "Fight", plugin.fightOn, () => plugin.FightCommand(string.Empty), "A fight with your target - or the fight's menu.  (/slappy fight)"),
                    ("phone", FontAwesomeIcon.MobileAlt, "Phone", plugin.phoneUp, plugin.PhoneCommand, "A phone in your hand - selfies, the back camera, or watch yourself hold it. Very unfinished!  (/slappy phone)"),
                    ("dangle", FontAwesomeIcon.Feather, "Dangle", (config.DangleParts & LooseAll) != 0, plugin.dangleWindow.Toggle, "Which of your limbs hang loose.  (/slappy dangle)"),
                };
                // (both unfolded: side by side, each as wide as its tiles; one: it across, the other a row of small buttons;
                // folded: rows)
                if(config.TogetherOpen && config.FunOpen && !narrow) {
                    var share = (layout - gap) * tiles.Length / (tiles.Length + fun.Length);
                    changed |= TileCard(top, share, "Together", Coral, CoralLit, tiles, ref config.TogetherOpen);
                    var leftHeight = lastCardHeight;
                    changed |= TileCard(top + new Vector2(share + gap, 0), layout - gap - share, "Fun", Teal, TealLit, fun, ref config.FunOpen);
                    ImGui.SetCursorScreenPos(new Vector2(top.X, top.Y + MathF.Max(leftHeight, lastCardHeight) + 8 * Scale));
                } else {
                    // (the tile width side by side - alone, a card's tiles stay that wide)
                    var sideShare = (layout - gap) * tiles.Length / (tiles.Length + fun.Length);
                    var sideTile = narrow ? float.MaxValue : (sideShare - CardInset * 2 - 6 * Scale * (tiles.Length - 1)) / tiles.Length;
                    if(config.TogetherOpen) {
                        changed |= TileCard(top, layout, "Together", Coral, CoralLit, tiles, ref config.TogetherOpen, sideTile);
                        ImGui.SetCursorScreenPos(new Vector2(top.X, top.Y + lastCardHeight + 8 * Scale));
                    } else changed |= CompactTiles("together", "Together", Coral, CoralLit, tiles, ref config.TogetherOpen, layout);
                    var funTop = ImGui.GetCursorScreenPos();
                    if(config.FunOpen) {
                        changed |= TileCard(funTop, layout, "Fun", Teal, TealLit, fun, ref config.FunOpen, sideTile);
                        ImGui.SetCursorScreenPos(new Vector2(funTop.X, funTop.Y + lastCardHeight + 8 * Scale));
                    } else changed |= CompactTiles("fun", "Fun", Teal, TealLit, fun, ref config.FunOpen, layout);
                }
            }

            // ---- DPS: yours into their spot (give) or theirs into yours (receive)
            // (folded away like sync: what's going on with you at the right)
            bool giving = false, receiving = false;
            for(var w = 0; w < 5; w++) { giving |= plugin.GivingIn(w); receiving |= plugin.ReceivingIn(w); }
            var dpsSummary = giving && receiving ? "giving & receiving" : giving ? "giving" : receiving ? "receiving" : string.Empty;
            var dpsOpen = config.DpsSectionOpen;
            if(dpsOpen) SectionBar("dps", FontAwesomeIcon.Fire, "Dynamic Penetration System (18+)", dpsSummary, Amber, ref dpsOpen, layout);
            else changed |= CompactDps(ref dpsOpen, layout);
            if(dpsOpen != config.DpsSectionOpen) { config.DpsSectionOpen = dpsOpen; changed = true; }
            if(dpsOpen) {
            BeginCard(Amber);
            {
                var inner = layout - CardInset * 2;
                var gap = 8 * Scale;
                var label = 90 * Scale;
                // (its settings: a round button at the Give row's right)
                var round = 36 * Scale;
                string[] spots = { "Pussy", "Mouth", "Butthole" };
                int[] order = { 0, 2, 1 };
                // (each as wide as its words need - and the hands, one over the other, half as tall)
                var tile = 0f;
                foreach(var spot in spots) tile = MathF.Max(tile, ImGui.CalcTextSize(spot).X * 1.15f);
                tile += 30 * Scale;
                var stackWidth = ImGui.CalcTextSize("Right hand").X * 1.15f + 24 * Scale;
                var stackGap = 3 * Scale;
                var stackHeight = ImGui.GetFontSize() * 1.15f + 6 * Scale;
                var tileHeight = MathF.Max(36 * Scale, stackHeight * 2 + stackGap);
                // (narrow: Give / Receive over their buttons, the buttons as wide as fit)
                if(narrow) {
                    label = 0f;
                    round = 28 * Scale;
                    tile = MathF.Min(tile, (inner - stackWidth - gap * 3) / 3);
                }
                for(var row = 0; row < 2; row++) {
                    var bottom = row == 1;
                    var rowTop = ImGui.GetCursorScreenPos();
                    if(narrow) {
                        var line = MathF.Max(ImGui.GetFontSize() * 1.15f, round) + 4 * Scale;
                        BigText(draw, rowTop + new Vector2(0, (line - ImGui.GetFontSize() * 1.15f) / 2), bottom ? "Receive" : "Give", Soft, 1.15f);
                        if(!bottom) {
                            ImGui.SetCursorScreenPos(rowTop + new Vector2(inner - round, (line - round) / 2));
                            if(RoundIcon("dpssettings", FontAwesomeIcon.SlidersH, round)) plugin.dpsWindow.Toggle();
                            Tip("DPS settings - jiggle, bulge, the mouth, sounds, moans - and your spots");
                        }
                        rowTop += new Vector2(0, line);
                        ImGui.SetCursorScreenPos(rowTop);
                    } else BigText(draw, rowTop + new Vector2(0, (tileHeight - ImGui.GetFontSize() * 1.15f) / 2), bottom ? "Receive" : "Give", Soft, 1.15f);
                    ImGui.Dummy(new Vector2(MathF.Max(label, 1f), tileHeight));
                    Tip(bottom ? "Your target's into your spot - they're asked first, unless they ticked DPS for you. Again: stop." : "Yours into your target's spot - they're asked first, unless they ticked DPS for you. Again: stop.");
                    for(var n = 0; n < 3; n++) {
                        var which = order[n];
                        ImGui.SetCursorScreenPos(rowTop + new Vector2((narrow ? 0 : label + gap) + n * (tile + gap), 0));
                        var lit = bottom ? plugin.ReceivingIn(which) : plugin.GivingIn(which);
                        if(TextTile($"{(bottom ? "r" : "g")}{which}", spots[n], tile, tileHeight, lit, AmberLit)) plugin.DpsCommand(which, bottom);
                        Tip(bottom ? $"/slappy bot {spots[n].ToLowerInvariant()}: your target's into your {spots[n].ToLowerInvariant()}." : $"/slappy top {spots[n].ToLowerInvariant()}: yours into your target's {spots[n].ToLowerInvariant()}.");
                        BindPopup($"{(bottom ? "r" : "g")}{which}", spots[n], 0, DpsCommandText(which, bottom));
                    }
                    // the hands: left over right
                    for(var hand = 0; hand < 2; hand++) {
                        var which = hand == 0 ? DpsLeftHand : DpsRightHand;
                        ImGui.SetCursorScreenPos(rowTop + new Vector2((narrow ? 0 : label + gap) + 3 * (tile + gap), hand * (stackHeight + stackGap) + (tileHeight - stackHeight * 2 - stackGap) / 2));
                        var lit = bottom ? plugin.ReceivingIn(which) : plugin.GivingIn(which);
                        if(TextTile($"{(bottom ? "r" : "g")}{which}", hand == 0 ? "Left hand" : "Right hand", stackWidth, stackHeight, lit, AmberLit)) plugin.DpsCommand(which, bottom);
                        BindPopup($"{(bottom ? "r" : "g")}{which}", hand == 0 ? "Left hand" : "Right hand", 0, DpsCommandText(which, bottom));
                    }
                    if(!bottom && !narrow) {
                        ImGui.SetCursorScreenPos(rowTop + new Vector2(inner - round, (tileHeight - round) / 2));
                        if(RoundIcon("dpssettings", FontAwesomeIcon.SlidersH, round)) plugin.dpsWindow.Toggle();
                        Tip("DPS settings - jiggle, bulge, the mouth, sounds, moans - and your spots");
                    }
                    ImGui.SetCursorScreenPos(rowTop + new Vector2(0, tileHeight + gap));
                }
            }
            EndCard(layout);
            }

            // ---- sync: folded away - its own card, its state at the right
            {
                var summary = !config.SyncEnabled ? "off" : plugin.sync?.Status == "Connected" ? "connected" : "connecting";
                if(!syncOpen) CompactSync(layout);
                else if(SectionBar("sync", FontAwesomeIcon.Wifi, "Sync", summary, Sky, ref syncOpen, layout)) {
                    BeginCard(Sky);
                    changed |= plugin.DrawSyncSettings();
                    EndCard(layout);
                }
            }

            ImGui.EndDisabled();
            if(changed) plugin.Save();
            // (what's in it, as tall as it is as it comes - and the window just big enough for it all at this size)
            baseHeight = (ImGui.GetCursorPosY() - contentTop) / zoom;
            var wanted = new Vector2(layout + padding.X * 2, contentTop + baseHeight * zoom + padding.Y);
            wanted = new Vector2(MathF.Round(wanted.X), MathF.Round(wanted.Y));
            if(resizing) lastSize = size;
            else {
                if(MathF.Abs(size.X - wanted.X) > 1f || MathF.Abs(size.Y - wanted.Y) > 1f) ImGui.SetWindowSize(wanted);
                lastSize = wanted;
            }
            ImGui.SetWindowFontScale(1f);
            zoom = 1f;
        }

        /// <summary>STOP ALL: everything lets go - DPS, the phone, dangling limbs (not the penis), a fight too.</summary>
        private void StopAll() {
            plugin.LetGoOfEverything("settings button");
            if(plugin.phoneUp) plugin.PutPhoneAway();
            // (the limbs stop hanging loose - the penis's dangle stays as it's set)
            if((plugin.config.DangleParts & LooseAll & ~LoosePenis) != 0) { plugin.config.DangleParts &= LoosePenis; plugin.Save(); }
            if(plugin.fightOn) plugin.FightCommand("leave");
            Say("[Slappy & Grabby] stopped everything.");
        }

        // ---------------------------------------------------------------- the tile cards

        private static float TileCardHeight => (CardPadding * 2 + 24 + 66) * Scale;

        /// <summary>A card of three tiles at a place: its title, its tiles in its colour.</summary>
        private bool TileCard(Vector2 at, float width, string title, Vector4 accent, Vector4 lit, (string Id, FontAwesomeIcon Icon, string Label, bool Lit, Action Do, string Tip)[] tiles, ref bool open, float maxTile = float.MaxValue) {
            var draw = ImGui.GetWindowDrawList();
            var changed = false;
            // (as many across as fit at their names' width - the rest wrap to more rows, the card taller)
            var gap = 6 * Scale;
            var avail = width - CardInset * 2;
            var least = 62 * Scale;
            foreach(var t in tiles) least = MathF.Max(least, ImGui.CalcTextSize(t.Label).X * 1.05f + 14 * Scale);
            // (the big window: all in one row, as they always were - only the narrow one wraps)
            var across = narrow ? Math.Clamp((int)MathF.Floor((avail + gap) / (least + gap)), 1, tiles.Length) : tiles.Length;
            var rows = (tiles.Length + across - 1) / across;
            var tile = MathF.Min((avail - gap * (across - 1)) / across, narrow ? MathF.Max(least * 1.3f, 96 * Scale) : maxTile);
            var tileHeight = 62 * Scale;
            var height = TileCardHeight + (rows - 1) * (tileHeight + gap);
            lastCardHeight = height;
            draw.AddRectFilled(at, at + new Vector2(width, height), ImGui.GetColorU32(CardBg), 10 * Scale);
            draw.AddRectFilled(at, at + new Vector2(3 * Scale, height), ImGui.GetColorU32(accent), 10 * Scale, ImDrawFlags.RoundCornersLeft);
            BigText(draw, at + new Vector2(CardInset, CardInset * 0.8f), title.ToUpperInvariant(), accent, 1.05f);
            for(var i = 0; i < tiles.Length; i++) {
                var column = i % across;
                var row = i / across;
                ImGui.SetCursorScreenPos(at + new Vector2(CardInset + column * (tile + gap), CardInset * 0.8f + 26 * Scale + row * (tileHeight + gap)));
                if(Tile(tiles[i].Id, tiles[i].Icon, tiles[i].Label, tile, tileHeight, tiles[i].Lit, accent, lit)) tiles[i].Do();
                Tip(tiles[i].Tip);
                BindPopup(tiles[i].Id, tiles[i].Label, TileKey(tiles[i].Id), TileCommand(tiles[i].Id));
            }
            // (its chevron, top right: folds it into a row of small buttons)
            var chevron = 22 * Scale;
            ImGui.SetCursorScreenPos(at + new Vector2(width - CardInset - chevron + 6 * Scale, CardInset * 0.8f - 4 * Scale));
            if(ImGui.InvisibleButton("##fold" + title, new Vector2(chevron, chevron))) { open = false; changed = true; }
            IconText(draw, ImGui.GetItemRectMin() + new Vector2(chevron / 2, chevron / 2), FontAwesomeIcon.ChevronUp, ImGui.IsItemHovered() ? Soft : Muted, 0.8f);
            return changed;
        }


        // ---------------------------------------------------------------- the compact window: rows of small buttons

        private static readonly (int Which, string Letter, string Name)[] CompactSpots = { (0, "P", "Pussy"), (2, "M", "Mouth"), (1, "B", "Butthole"), (DpsLeftHand, "L", "Left hand"), (DpsRightHand, "R", "Right hand") };

        /// <summary>The compact header: the name, the plugin's on/off switch, the round buttons, Discord / Ko-Fi split across.</summary>
        private bool CompactHeader(float layout) {
            var config = plugin.config;
            var changed = false;
            var draw = ImGui.GetWindowDrawList();
            var top = ImGui.GetCursorScreenPos();
            var height = 28 * Scale;
            var title = ImGui.GetFontSize() * 1.15f;
            BigText(draw, top + new Vector2(2 * Scale, (height - title) / 2), "Slappy & Grabby", White, 1.15f);
            // (on / off: the whole plugin)
            var switchAt = top + new Vector2(ImGui.CalcTextSize("Slappy & Grabby").X * 1.15f + 12 * Scale, (height - 20 * Scale) / 2);
            var switchSize = new Vector2(44 * Scale, 20 * Scale);
            ImGui.SetCursorScreenPos(switchAt);
            if(ImGui.InvisibleButton("##compacton", switchSize)) { config.Enabled = !config.Enabled; changed = true; }
            Tip($"The whole plugin on or off.  (version {BuildVersion})");
            var on = config.Enabled;
            draw.AddRectFilled(switchAt, switchAt + switchSize, ImGui.GetColorU32(on ? new Vector4(0.2f, 0.7f, 0.3f, 1f) : TileBg), switchSize.Y / 2);
            var knob = switchSize.Y / 2 - 2 * Scale;
            draw.AddCircleFilled(switchAt + new Vector2(on ? switchSize.X - switchSize.Y / 2 : switchSize.Y / 2, switchSize.Y / 2), knob, ImGui.GetColorU32(White), 20);
            var word = on ? "ON" : "OFF";
            var wordSize = ImGui.CalcTextSize(word) * 0.75f;
            draw.AddText(ImGui.GetFont(), ImGui.GetFontSize() * 0.75f, switchAt + new Vector2(on ? 7 * Scale : switchSize.X - wordSize.X - 7 * Scale, (switchSize.Y - wordSize.Y) / 2), ImGui.GetColorU32(White), word);
            // (the round buttons and the split link at the right)
            var round = 24 * Scale;
            var linkWidth = 64 * Scale;
            var count = plugin.IsDev() ? 4 : 3;
            ImGui.SetCursorScreenPos(new Vector2(top.X + layout - linkWidth - count * (round + 5 * Scale), top.Y + (height - round) / 2));
            if(plugin.IsDev()) {
                if(RoundIcon("dev", FontAwesomeIcon.Wrench, round)) plugin.devWindow.Toggle();
                Tip("Dev tools");
                ImGui.SameLine(0, 5 * Scale);
            }
            if(RoundIcon("stats", FontAwesomeIcon.ChartBar, round)) plugin.statsWindow.Toggle();
            Tip("Your stats");
            ImGui.SameLine(0, 5 * Scale);
            if(RoundIcon("keys", FontAwesomeIcon.Keyboard, round)) plugin.optionsWindow.ShowKeys();
            Tip("Keybinds");
            ImGui.SameLine(0, 5 * Scale);
            if(RoundIcon("settings", FontAwesomeIcon.Cog, round)) plugin.optionsWindow.Toggle();
            Tip("Settings");
            DiagonalLinks(new Vector2(top.X + layout - linkWidth, top.Y), new Vector2(linkWidth, height));
            var lineY = top.Y + height + 6 * Scale;
            draw.AddRectFilledMultiColor(new Vector2(top.X, lineY), new Vector2(top.X + layout, lineY + 2 * Scale),
                ImGui.GetColorU32(Coral), ImGui.GetColorU32(Amber), ImGui.GetColorU32(Amber), ImGui.GetColorU32(Coral));
            ImGui.SetCursorScreenPos(new Vector2(top.X, lineY + 8 * Scale));
            return changed;
        }

        /// <summary>Discord and Ko-Fi in one box split corner to corner - still two buttons.</summary>
        private static void DiagonalLinks(Vector2 at, Vector2 size) {
            var draw = ImGui.GetWindowDrawList();
            var mouse = ImGui.GetMousePos();
            var inside = mouse.X >= at.X && mouse.Y >= at.Y && mouse.X <= at.X + size.X && mouse.Y <= at.Y + size.Y;
            // (which half the mouse is over: above the line from bottom left to top right - Discord)
            var local = (mouse - at) / size;
            var overDiscord = inside && local.X + local.Y < 1f;
            var overKofi = inside && !overDiscord;
            var bl = at + new Vector2(0, size.Y);
            var tr = at + new Vector2(size.X, 0);
            var br = at + size;
            var discord = overDiscord ? DiscordBlue * new Vector4(1.15f, 1.15f, 1.15f, 1f) : DiscordBlue;
            var kofi = overKofi ? KofiOrange * new Vector4(1.15f, 1.15f, 1.15f, 1f) : KofiOrange;
            draw.AddTriangleFilled(at, tr, bl, ImGui.GetColorU32(discord));
            draw.AddTriangleFilled(tr, br, bl, ImGui.GetColorU32(kofi));
            var small = ImGui.GetFontSize() * 0.75f;
            draw.AddText(ImGui.GetFont(), small, at + new Vector2(3 * Scale, 1 * Scale), ImGui.GetColorU32(White), "Discord");
            var kofiSize = ImGui.CalcTextSize("Ko-Fi") * 0.75f;
            draw.AddText(ImGui.GetFont(), small, br - kofiSize - new Vector2(3 * Scale, 1 * Scale), ImGui.GetColorU32(White), "Ko-Fi");
            ImGui.SetCursorScreenPos(at);
            if(ImGui.InvisibleButton("##diaglinks", size)) Dalamud.Utility.Util.OpenLink(overDiscord ? DiscordInvite : KofiLink);
            if(overDiscord) ImGui.SetTooltip("Join the Discord (opens in your browser)");
            else if(overKofi) ImGui.SetTooltip(KofiTip);
        }

        /// <summary>A compact row's card: its colour, its title - the chevron at the right unfolds it. Returns where its
        /// buttons start and how tall it is.</summary>
        private (Vector2 Start, float Height) CompactRowBegin(string id, string title, FontAwesomeIcon? icon, Vector4 accent, ref bool open, float width, ref bool changed) {
            var draw = ImGui.GetWindowDrawList();
            var at = ImGui.GetCursorScreenPos();
            var height = 40 * Scale;
            draw.AddRectFilled(at, at + new Vector2(width, height), ImGui.GetColorU32(CardBg), 10 * Scale);
            draw.AddRectFilled(at, at + new Vector2(3 * Scale, height), ImGui.GetColorU32(accent), 10 * Scale, ImDrawFlags.RoundCornersLeft);
            var x = CardInset;
            if(icon is { } i) { IconText(draw, at + new Vector2(x + 7 * Scale, height / 2), i, accent, 0.9f); x += 20 * Scale; }
            var size = ImGui.GetFontSize() * 1.05f;
            BigText(draw, at + new Vector2(x, (height - size) / 2), title, accent, 1.05f);
            x += ImGui.CalcTextSize(title).X * 1.05f + 12 * Scale;
            // (the chevron: unfolds it)
            var chevron = 28 * Scale;
            ImGui.SetCursorScreenPos(at + new Vector2(width - chevron - 6 * Scale, (height - chevron) / 2));
            if(ImGui.InvisibleButton("##unfold" + id, new Vector2(chevron, chevron))) { open = true; changed = true; }
            IconText(draw, ImGui.GetItemRectMin() + new Vector2(chevron / 2, chevron / 2), FontAwesomeIcon.ChevronDown, ImGui.IsItemHovered() ? Soft : Muted, 0.8f);
            return (at + new Vector2(x, 0), height);
        }

        private static void CompactRowEnd(Vector2 rowAt, float height) =>
            ImGui.SetCursorScreenPos(new Vector2(rowAt.X, rowAt.Y + height + 6 * Scale));

        /// <summary>A small round button: an icon (or a letter) - lit while going.</summary>
        private static bool RoundTile(string id, FontAwesomeIcon? icon, string? letter, float size, bool lit, Vector4 accent, Vector4 litColour) {
            var at = ImGui.GetCursorScreenPos();
            var pressed = ImGui.InvisibleButton("##rtile" + id, new Vector2(size, size));
            var hovered = ImGui.IsItemHovered();
            var draw = ImGui.GetWindowDrawList();
            var bg = lit ? (hovered ? litColour * new Vector4(1.15f, 1.15f, 1.15f, 1f) : litColour) : hovered ? TileHover : TileBg;
            draw.AddCircleFilled(at + new Vector2(size / 2, size / 2), size / 2, ImGui.GetColorU32(bg), 24);
            if(icon is { } i) IconText(draw, at + new Vector2(size / 2, size / 2), i, lit ? White : accent, 0.95f);
            else if(letter != null) {
                var text = ImGui.CalcTextSize(letter) * 1.05f;
                BigText(draw, at + (new Vector2(size, size) - text) / 2, letter, lit ? White : Soft, 1.05f);
            }
            return pressed;
        }

        /// <summary>A folded Together / Fun card: its tiles as small round buttons, their names on hover.</summary>
        private bool CompactTiles(string id, string title, Vector4 accent, Vector4 lit, (string Id, FontAwesomeIcon Icon, string Label, bool Lit, Action Do, string Tip)[] tiles, ref bool open, float width) {
            var changed = false;
            var rowAt = ImGui.GetCursorScreenPos();
            var (start, height) = CompactRowBegin(id, title.ToUpperInvariant(), null, accent, ref open, width, ref changed);
            var round = 30 * Scale;
            for(var i = 0; i < tiles.Length; i++) {
                ImGui.SetCursorScreenPos(start + new Vector2(i * (round + 6 * Scale), (height - round) / 2));
                if(RoundTile(id + tiles[i].Id, tiles[i].Icon, null, round, tiles[i].Lit, accent, lit)) tiles[i].Do();
                Tip(tiles[i].Label);
                BindPopup(tiles[i].Id, tiles[i].Label, TileKey(tiles[i].Id), TileCommand(tiles[i].Id));
            }
            CompactRowEnd(rowAt, height);
            return changed;
        }

        /// <summary>The folded DPS: TOP / BOT (a click flips it) and a small button for each spot - P M B L R.</summary>
        private bool CompactDps(ref bool open, float width) {
            var config = plugin.config;
            var changed = false;
            var rowAt = ImGui.GetCursorScreenPos();
            var (start, height) = CompactRowBegin("dps", "DPS (18+)", FontAwesomeIcon.Fire, Amber, ref open, width, ref changed);
            var round = 30 * Scale;
            var bottom = config.CompactBottom;
            var word = bottom ? "BOT" : "TOP";
            var pill = new Vector2(ImGui.CalcTextSize("TOP").X * 1.05f + 26 * Scale, round);
            ImGui.SetCursorScreenPos(start + new Vector2(0, (height - round) / 2));
            if(TextTile("dpsflip", word, pill.X, pill.Y, false, AmberLit)) { config.CompactBottom = !bottom; changed = true; }
            Tip(bottom ? "Bot: theirs into yours. Click: Top." : "Top: yours into theirs. Click: Bot.");
            var x = pill.X + 14 * Scale;
            foreach(var (which, letter, name) in CompactSpots) {
                ImGui.SetCursorScreenPos(start + new Vector2(x, (height - round) / 2));
                var lit = bottom ? plugin.ReceivingIn(which) : plugin.GivingIn(which);
                if(RoundTile($"dps{(bottom ? "r" : "g")}{which}", null, letter, round, lit, Amber, AmberLit)) plugin.DpsCommand(which, bottom);
                Tip(name);
                BindPopup($"{(bottom ? "r" : "g")}{which}", name, 0, DpsCommandText(which, bottom));
                x += round + 6 * Scale;
            }
            CompactRowEnd(rowAt, height);
            return changed;
        }

        /// <summary>The folded Sync: how many pairs are near you, and the connection at the right.</summary>
        private void CompactSync(float width) {
            var config = plugin.config;
            var changed = false;
            var draw = ImGui.GetWindowDrawList();
            var rowAt = ImGui.GetCursorScreenPos();
            var near = 0;
            foreach(var remote in plugin.remotes.Values) if(remote.Owner != 0) near++;
            var (_, height) = CompactRowBegin("sync", $"SYNC ({near})", FontAwesomeIcon.Wifi, Sky, ref syncOpen, width, ref changed);
            Vector4 colour;
            string status;
            if(!config.Enabled) { status = "Slappy is off"; colour = Muted; }
            else if(!config.SyncEnabled) { status = "off"; colour = Muted; }
            else {
                plugin.KeepOnlineCount();
                var state = plugin.sync?.Status ?? "Waiting for your character";
                var connected = state == "Connected";
                status = connected ? $"Connected  ·  {plugin.onlineText}" : state;
                colour = connected ? Good : Wait;
            }
            var size = ImGui.CalcTextSize(status);
            var textAt = rowAt + new Vector2(width - 40 * Scale - size.X, (height - size.Y) / 2);
            draw.AddCircleFilled(textAt - new Vector2(8 * Scale, -size.Y / 2), 3.5f * Scale, ImGui.GetColorU32(colour));
            draw.AddText(textAt, ImGui.GetColorU32(colour), status);
            CompactRowEnd(rowAt, height);
        }

        // ---------------------------------------------------------------- right-click: the button's key and command

        private static int TileKey(string id) => id switch { "hold" => 5, "carry" => 13, "kiss" => 15, "hug" => 16, "leash" => 14, _ => 0 };
        private static string TileCommand(string id) => id switch {
            "hold" => "/slappy hold", "carry" => "/slappy carry", "kiss" => "/slappy kiss target", "hug" => "/slappy hug",
            "leash" => "/slappy leash", "fight" => "/slappy fight", "phone" => "/slappy phone", "dangle" => "/slappy dangle", _ => string.Empty,
        };
        private static string DpsCommandText(int which, bool bottom) =>
            $"/slappy {(bottom ? "bot" : "top")} {(which switch { 0 => "pussy", 1 => "butthole", 2 => "mouth", DpsLeftHand => "lhand", _ => "rhand" })}";

        /// <summary>The button just drawn, right-clicked: its keybind (set it there) and its command.</summary>
        private void BindPopup(string id, string name, int key, string command) {
            if(ImGui.IsItemClicked(ImGuiMouseButton.Right)) ImGui.OpenPopup("##bind" + id);
            if(!ImGui.BeginPopup("##bind" + id)) return;
            var config = plugin.config;
            ImGui.TextColored(Soft, name);
            ImGui.Separator();
            if(key != 0 && ImGui.BeginTable("##bindtable" + id, 4, ImGuiTableFlags.SizingFixedFit)) {
                ImGui.TableSetupColumn("what", ImGuiTableColumnFlags.WidthFixed, 70 * Scale);
                ImGui.TableSetupColumn("key", ImGuiTableColumnFlags.WidthFixed, 170 * Scale);
                ImGui.TableSetupColumn("mode", ImGuiTableColumnFlags.WidthFixed, 1);
                ImGui.TableSetupColumn("clear", ImGuiTableColumnFlags.WidthFixed);
                var none = false;
                var changed = key switch {
                    5 => KeyRow(5, "Keybind", ref config.HoldHandsKey, true, false, ref none, "Your target: their hand taken - again: let go."),
                    13 => KeyRow(13, "Keybind", ref config.CarryKey, true, false, ref none, "Your target: picked up - or put down."),
                    15 => KeyRow(15, "Keybind", ref config.LipKissKey, true, false, ref none, "Hold it: you kiss your target on the lips."),
                    16 => KeyRow(16, "Keybind", ref config.HugKey, true, false, ref none, "Your arms round your target - again: let go."),
                    14 => KeyRow(14, "Keybind", ref config.LeashKey, true, false, ref none, "The leash menu."),
                    _ => false,
                };
                ImGui.EndTable();
                if(changed) plugin.Save();
            } else ImGui.TextColored(Muted, "No keybind for this one.");
            if(command.Length > 0) {
                ImGui.Spacing();
                ImGui.TextColored(Muted, "Command:");
                ImGui.SameLine();
                ImGui.TextUnformatted(command);
                ImGui.SameLine();
                if(ImGui.SmallButton("Copy##bindcopy" + id)) ImGui.SetClipboardText(command);
            }
            ImGui.EndPopup();
        }

        // ---------------------------------------------------------------- right now: its rows

        private float nowRight;   // (where the rows end - STOP ALL's beside them)

        /// <summary>The DPS going on with you: whose into whose, how deep - an x to end it.</summary>
        private bool NowDps() {
            if(SelfActor() is not { } me) return false;
            var any = false;
            foreach(var (from, on, which, _) in plugin.dpsNow) {
                if(from != me.Address && on != me.Address) continue;
                any = true;
                var spot = DpsNames[Math.Clamp(which, 0, DpsNames.Length - 1)];
                var giving = from == me.Address;
                var other = giving ? on : from;
                var deep = plugin.DpsInsideNow(from, on, which);
                // (one you started: its spot a dropdown - switched there and then, nothing lined up or started over)
                var switchable = plugin.CanSwitchDps(from, on, which);
                var what = giving ? $"in {plugin.NameOf(other)}'s" + (switchable ? "" : $" {spot}") : $"{plugin.NameOf(other)}'s in your" + (switchable ? "" : $" {spot}");
                (int, Action<int>)? pick = switchable ? (which, hole => plugin.SwitchDps(from, on, which, hole)) : null;
                if(NowRow(giving ? FontAwesomeIcon.ArrowRight : FontAwesomeIcon.ArrowLeft, giving ? "Giving" : "Receiving", what, deep, $"dps{from}{on}{which}", pick)) plugin.DpsEnd(from, on, which);
            }
            return any;
        }

        /// <summary>Your hands: what each holds.</summary>
        private bool NowHands() {
            var any = false;
            foreach(var h in plugin.hands) {
                if(h is not { Releasing: false } || h.Zone < 0 || h.Zone >= ZoneDef.All.Length) continue;
                any = true;
                var zone = ZoneDef.All[h.Zone];
                var who = plugin.NameOf(h.Actor);
                var what = h.Leash ? $"on {who}'s leash" : zone.Kind == ZoneKind.Hand ? $"holding {who}'s hand" : $"on {who}'s {zone.Name.ToLowerInvariant()}";
                NowRow(zone.Kind == ZoneKind.Hand ? FontAwesomeIcon.HandHoldingHeart : FontAwesomeIcon.HandPaper, h.Side == 0 ? "Left hand" : "Right hand", what, null);
            }
            return any;
        }

        /// <summary>One row: its icon, what (muted), the rest - a depth bar if there is one - and an x if it can end.</summary>
        private bool NowRow(FontAwesomeIcon icon, string what, string rest, float? deep, string? endId = null, (int Current, Action<int> Switch)? pick = null) {
            var draw = ImGui.GetWindowDrawList();
            var at = ImGui.GetCursorScreenPos();
            var line = ImGui.GetTextLineHeight();
            IconText(draw, at + new Vector2(8 * Scale, line / 2), icon, Coral, 0.9f);
            ImGui.SetCursorScreenPos(at + new Vector2(24 * Scale, 0));
            ImGui.TextColored(Muted, what);
            ImGui.SameLine(CardInsetLeft + 110 * Scale);
            // (wrapped short of STOP ALL - and of the x, if there is one)
            ImGui.PushTextWrapPos(nowRight - (endId != null ? 22 * Scale : 0f));
            ImGui.PushStyleColor(ImGuiCol.Text, Soft);
            ImGui.TextUnformatted(rest);
            ImGui.PopStyleColor();
            ImGui.PopTextWrapPos();
            if(pick is { } choose) {
                // (the spot: a dropdown, as tall as the line)
                ImGui.SameLine(0, 4 * Scale);
                ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(6 * Scale, 0));
                ImGui.SetNextItemWidth(ImGui.CalcTextSize("butthole").X + ImGui.GetFrameHeight() + 14 * Scale);
                var current = choose.Current;
                if(ImGui.Combo("##spot" + endId, ref current, DpsNames, DpsNames.Length) && current != choose.Current) choose.Switch(current);
                ImGui.PopStyleVar();
                Tip("Switch to another spot - right away, as you are now");
            }
            var ended = false;
            if(endId != null) {
                ImGui.SameLine(nowRight - 18 * Scale);
                ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0, 0, 0, 0));
                ImGui.PushFont(Dalamud.Interface.UiBuilder.IconFont);
                ended = ImGui.SmallButton(FontAwesomeIcon.Times.ToIconString() + "##" + endId);
                ImGui.PopFont();
                ImGui.PopStyleColor();
                Tip("End this one");
            }
            if(deep is { } inside) {
                // (how deep: a bar under it, and the centimetres)
                var windowX = ImGui.GetWindowPos().X;
                var barLeft = windowX + CardInsetLeft + 110 * Scale;
                var barY = ImGui.GetCursorScreenPos().Y + 2 * Scale;
                var barWidth = MathF.Max(40 * Scale, windowX + nowRight - barLeft - 80 * Scale);
                var share = Math.Clamp(inside / 0.25f, 0f, 1f);
                draw.AddRectFilled(new Vector2(barLeft, barY), new Vector2(barLeft + barWidth, barY + 5 * Scale), ImGui.GetColorU32(TileBg), 3 * Scale);
                if(share > 0) draw.AddRectFilledMultiColor(new Vector2(barLeft, barY), new Vector2(barLeft + barWidth * share, barY + 5 * Scale),
                    ImGui.GetColorU32(Coral), ImGui.GetColorU32(Amber), ImGui.GetColorU32(Amber), ImGui.GetColorU32(Coral));
                draw.AddText(new Vector2(barLeft + barWidth + 8 * Scale, barY - line / 2 + 3 * Scale), ImGui.GetColorU32(Muted), $"{inside * 100f:0.0} cm deep");
                ImGui.Dummy(new Vector2(1, 9 * Scale));
            }
            return ended;
        }

        // ---------------------------------------------------------------- the pieces it's drawn with

        private const float CardPadding = 12f;
        private static float CardInset => CardPadding * Scale;
        private float CardInsetLeft => plugin.layoutLeft + CardInset;
        private Vector2 cardTop;
        private Vector4 cardAccent;

        /// <summary>A card: everything up to EndCard drawn on a rounded panel with a coloured edge.</summary>
        private void BeginCard(Vector4 accent) {
            var draw = ImGui.GetWindowDrawList();
            draw.ChannelsSplit(2);
            draw.ChannelsSetCurrent(1);
            cardTop = ImGui.GetCursorScreenPos();
            cardAccent = accent;
            ImGui.SetCursorScreenPos(cardTop + new Vector2(CardInset, CardInset * 0.8f));
            ImGui.Indent(CardInset);
        }

        private void EndCard(float width) {
            ImGui.Unindent(CardInset);
            var draw = ImGui.GetWindowDrawList();
            var bottom = ImGui.GetCursorScreenPos().Y + CardInset * 0.4f;
            draw.ChannelsSetCurrent(0);
            var rounding = 10 * Scale;
            draw.AddRectFilled(cardTop, new Vector2(cardTop.X + width, bottom), ImGui.GetColorU32(CardBg), rounding);
            draw.AddRectFilled(cardTop, new Vector2(cardTop.X + 3 * Scale, bottom), ImGui.GetColorU32(cardAccent), rounding, ImDrawFlags.RoundCornersLeft);
            draw.ChannelsMerge();
            ImGui.SetCursorScreenPos(new Vector2(cardTop.X, bottom + 8 * Scale));
        }

        private static void CardTitle(string title, Vector4 colour) {
            var at = ImGui.GetCursorScreenPos();
            BigText(ImGui.GetWindowDrawList(), at, title.ToUpperInvariant(), colour, 1.05f);
            ImGui.Dummy(new Vector2(ImGui.CalcTextSize(title.ToUpperInvariant()).X * 1.05f, ImGui.GetFontSize() * 1.05f + 4 * Scale));
        }

        /// <summary>A bar that folds a section open and shut: its icon, its name, a word on how it is - and a chevron.</summary>
        private static bool SectionBar(string id, FontAwesomeIcon icon, string title, string summary, Vector4 accent, ref bool open, float width) {
            var at = ImGui.GetCursorScreenPos();
            var height = 34 * Scale;
            if(ImGui.InvisibleButton("##section" + id, new Vector2(width, height))) open = !open;
            var draw = ImGui.GetWindowDrawList();
            var bg = ImGui.IsItemHovered() ? TileBg : CardBg;
            draw.AddRectFilled(at, at + new Vector2(width, height), ImGui.GetColorU32(bg), 10 * Scale);
            draw.AddRectFilled(at, at + new Vector2(3 * Scale, height), ImGui.GetColorU32(accent), 10 * Scale, ImDrawFlags.RoundCornersLeft);
            IconText(draw, at + new Vector2(CardInset + 8 * Scale, height / 2), icon, accent, 0.95f);
            var size = ImGui.GetFontSize() * 1.05f;
            BigText(draw, at + new Vector2(CardInset + 24 * Scale, (height - size) / 2), title.ToUpperInvariant(), accent, 1.05f);
            var summarySize = ImGui.CalcTextSize(summary);
            draw.AddText(at + new Vector2(width - CardInset - 22 * Scale - summarySize.X, (height - summarySize.Y) / 2), ImGui.GetColorU32(Muted), summary);
            IconText(draw, at + new Vector2(width - CardInset - 6 * Scale, height / 2), open ? FontAwesomeIcon.ChevronUp : FontAwesomeIcon.ChevronDown, Muted, 0.8f);
            ImGui.SetCursorScreenPos(new Vector2(at.X, at.Y + height + (open ? 4 : 8) * Scale));
            return open;
        }

        /// <summary>STOP ALL's button: red, the stop hand and its name.</summary>
        /// <summary>The narrow window's STOP ALL: a red circle with a hand at the card's top right - its name on hover.</summary>
        private static bool StopCircle(float right, float top, float size) {
            ImGui.SetCursorPos(new Vector2(right - size, top));
            var at = ImGui.GetCursorScreenPos();
            var pressed = ImGui.InvisibleButton("##stopall", new Vector2(size, size));
            var draw = ImGui.GetWindowDrawList();
            var bg = ImGui.IsItemActive() ? new Vector4(0.6f, 0.08f, 0.1f, 1f) : ImGui.IsItemHovered() ? StopHover : Stop;
            var centre = at + new Vector2(size / 2, size / 2);
            draw.AddCircleFilled(centre, size / 2, ImGui.GetColorU32(bg), 32);
            draw.AddCircle(centre, size / 2, ImGui.GetColorU32(new Vector4(1f, 0.5f, 0.5f, 0.35f)), 32, 1.5f * Scale);
            IconText(draw, centre, FontAwesomeIcon.HandPaper, White, 1.05f);
            return pressed;
        }

        private static bool StopButton(Vector2 size) {
            var at = ImGui.GetCursorScreenPos();
            var pressed = ImGui.InvisibleButton("##stopall", size);
            var draw = ImGui.GetWindowDrawList();
            var bg = ImGui.IsItemActive() ? new Vector4(0.6f, 0.08f, 0.1f, 1f) : ImGui.IsItemHovered() ? StopHover : Stop;
            draw.AddRectFilled(at, at + size, ImGui.GetColorU32(bg), 10 * Scale);
            draw.AddRect(at, at + size, ImGui.GetColorU32(new Vector4(1f, 0.5f, 0.5f, 0.35f)), 10 * Scale, ImDrawFlags.None, 1.5f * Scale);
            IconText(draw, at + new Vector2(size.X / 2, size.Y / 2 - 10 * Scale), FontAwesomeIcon.HandPaper, White, 1.5f);
            var textScale = 1.2f;
            var text = ImGui.CalcTextSize("STOP ALL") * textScale;
            BigText(draw, at + new Vector2((size.X - text.X) / 2, size.Y / 2 + 6 * Scale), "STOP ALL", White, textScale);
            return pressed;
        }

        /// <summary>A tile: an icon over its name - lit while what it does is going on.</summary>
        private static bool Tile(string id, FontAwesomeIcon icon, string label, float width, float height, bool lit, Vector4 accent, Vector4 litColour) {
            var at = ImGui.GetCursorScreenPos();
            var pressed = ImGui.InvisibleButton("##tile" + id, new Vector2(width, height));
            var hovered = ImGui.IsItemHovered();
            var draw = ImGui.GetWindowDrawList();
            var bg = lit ? (hovered ? litColour * new Vector4(1.15f, 1.15f, 1.15f, 1f) : litColour) : hovered ? TileHover : TileBg;
            if(ImGui.IsItemActive()) bg *= new Vector4(0.85f, 0.85f, 0.85f, 1f);
            draw.AddRectFilled(at, at + new Vector2(width, height), ImGui.GetColorU32(bg), 8 * Scale);
            IconText(draw, at + new Vector2(width / 2, height * 0.37f), icon, lit ? White : accent, 1.35f);
            var scale = 1.05f;
            var size = ImGui.CalcTextSize(label) * scale;
            BigText(draw, at + new Vector2((width - size.X) / 2, height * 0.64f), label, lit ? White : Soft, scale);
            return pressed;
        }

        /// <summary>A tile with just its name.</summary>
        internal static bool TextTile(string id, string label, float width, float height, bool lit, Vector4 litColour) {
            var at = ImGui.GetCursorScreenPos();
            var pressed = ImGui.InvisibleButton("##ttile" + id, new Vector2(width, height));
            var hovered = ImGui.IsItemHovered();
            var draw = ImGui.GetWindowDrawList();
            var bg = lit ? (hovered ? litColour * new Vector4(1.15f, 1.15f, 1.15f, 1f) : litColour) : hovered ? TileHover : TileBg;
            if(ImGui.IsItemActive()) bg *= new Vector4(0.85f, 0.85f, 0.85f, 1f);
            draw.AddRectFilled(at, at + new Vector2(width, height), ImGui.GetColorU32(bg), 8 * Scale);
            var scale = 1.15f;
            var size = ImGui.CalcTextSize(label) * scale;
            BigText(draw, at + (new Vector2(width, height) - size) / 2, label, lit ? White : Soft, scale);
            return pressed;
        }

        /// <summary>A round button with an icon in it.</summary>
        internal static bool RoundIcon(string id, FontAwesomeIcon icon, float size) {
            var at = ImGui.GetCursorScreenPos();
            var pressed = ImGui.InvisibleButton("##round" + id, new Vector2(size, size));
            var draw = ImGui.GetWindowDrawList();
            var bg = ImGui.IsItemHovered() ? TileHover : TileBg;
            draw.AddCircleFilled(at + new Vector2(size / 2, size / 2), size / 2, ImGui.GetColorU32(bg), 24);
            IconText(draw, at + new Vector2(size / 2, size / 2), icon, Soft, 0.95f);
            return pressed;
        }

        /// <summary>A pill: a rounded label (outlined) - or, with a fill and a height, a pill-shaped button.</summary>
        internal static bool Pill(string text, Vector4 colour, Vector4? fill = null, float height = 0) {
            var size = ImGui.CalcTextSize(text);
            var pad = new Vector2(8 * Scale, 2 * Scale);
            var box = new Vector2(size.X + pad.X * 2, height > 0 ? height : size.Y + pad.Y * 2);
            var at = ImGui.GetCursorScreenPos();
            var pressed = fill != null && ImGui.InvisibleButton("##pill" + text, box);
            if(fill == null) ImGui.Dummy(box);
            var draw = ImGui.GetWindowDrawList();
            if(fill is { } f) draw.AddRectFilled(at, at + box, ImGui.GetColorU32(ImGui.IsItemHovered() ? f * new Vector4(1.15f, 1.15f, 1.15f, 1f) : f), box.Y / 2);
            else draw.AddRect(at, at + box, ImGui.GetColorU32(colour), box.Y / 2, ImDrawFlags.None, 1.2f * Scale);
            draw.AddText(at + (box - size) / 2, ImGui.GetColorU32(colour), text);
            return pressed;
        }

        /// <summary>Text drawn bigger than the rest.</summary>
        internal static void BigText(ImDrawListPtr draw, Vector2 at, string text, Vector4 colour, float scale) =>
            draw.AddText(ImGui.GetFont(), ImGui.GetFontSize() * scale, at, ImGui.GetColorU32(colour), text);

        /// <summary>An icon drawn centred on a point.</summary>
        internal static void IconText(ImDrawListPtr draw, Vector2 centre, FontAwesomeIcon icon, Vector4 colour, float scale) {
            ImGui.PushFont(Dalamud.Interface.UiBuilder.IconFont);
            var text = icon.ToIconString();
            var fontSize = ImGui.GetFontSize() * scale;
            var size = ImGui.CalcTextSize(text) * scale;
            draw.AddText(ImGui.GetFont(), fontSize, centre - size / 2, ImGui.GetColorU32(colour), text);
            ImGui.PopFont();
        }

        internal static void Tip(string text) { if(ImGui.IsItemHovered()) ImGui.SetTooltip(text); }

        /// <summary>This build's version (x.x.xxx).</summary>
        private static string BuildVersion => typeof(Plugin).Assembly.GetName().Version is { } v ? $"{v.Major}.{v.Minor}.{v.Build}" : "?";

        internal const string DiscordInvite = "https://discord.gg/bKswgraKvh";
        internal const string KofiLink = "https://ko-fi.com/candyappleffxiv";
        internal const string KofiTip = "The plugin is free but making it takes time and running a server isn't free so please consider supporting";
        internal static readonly Vector4 DiscordBlue = new(0.345f, 0.396f, 0.949f, 1f);
        internal static readonly Vector4 KofiOrange = new(1f, 0.506f, 0.247f, 1f);

        /// <summary>Discord (the top half, blue) over Ko-Fi (the bottom half, orange) - one button split across.</summary>
        internal static void SplitLinks(float width, float height) {
            var at = ImGui.GetCursorScreenPos();
            var half = new Vector2(width, height / 2);
            var draw = ImGui.GetWindowDrawList();
            var rounding = 8 * Scale;
            Half("discord", "Discord", DiscordBlue, at, ImDrawFlags.RoundCornersTop, DiscordInvite, "Join the Discord (opens in your browser)");
            Half("kofi", "Ko-Fi", KofiOrange, at + new Vector2(0, half.Y), ImDrawFlags.RoundCornersBottom, KofiLink, KofiTip);
            ImGui.SetCursorScreenPos(at + new Vector2(0, height));
            ImGui.Dummy(new Vector2(width, 0));

            void Half(string id, string text, Vector4 colour, Vector2 corner, ImDrawFlags corners, string link, string tip) {
                ImGui.SetCursorScreenPos(corner);
                if(ImGui.InvisibleButton("##link" + id, half)) Dalamud.Utility.Util.OpenLink(link);
                var hovered = ImGui.IsItemHovered();
                draw.AddRectFilled(corner, corner + half, ImGui.GetColorU32(hovered ? colour * new Vector4(1.15f, 1.15f, 1.15f, 1f) : colour), rounding, corners);
                var size = ImGui.CalcTextSize(text) * 0.9f;
                draw.AddText(ImGui.GetFont(), ImGui.GetFontSize() * 0.9f, corner + (half - size) / 2, ImGui.GetColorU32(White), text);
                if(hovered) ImGui.SetTooltip(tip);
            }
        }

        /// <summary>How wide the window's contents are: the widest of its rows at their natural size.</summary>
        private float LayoutWidth(Settings config) => compact || narrow ? CompactLayoutWidth() : FullLayoutWidth(config);

        private float CompactLayoutWidth() {
            float Text(string s) => ImGui.CalcTextSize(s).X;
            {
                // (the compact window: its header, the DPS row - the widest of the rows of small buttons)
                var round = 30 * Scale;
                var header = Text("Slappy & Grabby") * 1.15f + 56 * Scale + (plugin.IsDev() ? 4 : 3) * 30 * Scale + 70 * Scale + 30 * Scale;
                var dps = CardInset + Text("DPS (18+)") * 1.05f + 36 * Scale + Text("TOP") + 26 * Scale + 5 * (round + 6 * Scale) + 40 * Scale;
                var together = CardInset + Text("TOGETHER") * 1.05f + 20 * Scale + 5 * (round + 6 * Scale) + 40 * Scale;
                return MathF.Max(MathF.Max(header, dps), MathF.Max(together, 330 * Scale));
            }
        }

        private float FullLayoutWidth(Settings config) {
            var style = ImGui.GetStyle();
            float Text(string s) => ImGui.CalcTextSize(s).X;
            float Button(string s) => Text(s) + style.FramePadding.X * 2;
            var width = 0f;
            // sync: its rows and the pairs table
            width = MathF.Max(width, plugin.SyncLayoutWidth());
            // the cards: six tiles across, the header's line
            width = MathF.Max(width, 560 * Scale);
            // (seven tiles across the two cards, each wide enough for its name)
            var tileWidth = 0f;
            foreach(var name in new[] { "Hold Hands", "Carry", "Kiss Target", "Hug", "Leash", "Fight", "Phone", "Dangle" }) tileWidth = MathF.Max(tileWidth, Text(name) * 1.05f + 14 * Scale);
            width = MathF.Max(width, tileWidth * 7 + 6 * Scale * 5 + CardInset * 4 + 8 * Scale);
            width = MathF.Max(width, 60 * Scale + Text("Slappy & Grabby") * 1.3f + Text($"EARLY BETA {BuildVersion}") + 24 * Scale + Text("Discord") + 30 * Scale + (plugin.IsDev() ? 4 : 3) * 38 * Scale);
            return width;
        }

        internal static float Scale => Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale * zoom * UiZoom;

        private static void Section(string title) {
            ImGui.Spacing();
            ImGui.TextColored(new Vector4(1f, 0.6f, 0.85f, 1f), title);
            ImGui.Separator();
            ImGui.Spacing();
        }

        /// <summary>The keys table's first column: wide enough for its longest label.</summary>
        private static float KeyLabelWidth => MathF.Max(120 * Scale, ImGui.CalcTextSize("Right Hand (Grab/Slap)").X + 8 * Scale);

        private static void MouseRow(string label, string button) {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.AlignTextToFramePadding();
            ImGui.TextUnformatted(label);
            ImGui.TableNextColumn();
            ImGui.BeginDisabled();
            ImGui.Button($"{button}##mouse{label}", new Vector2(-1, 0));
            ImGui.EndDisabled();
            ImGui.TableNextColumn();
            ImGui.TableNextColumn();
        }

        /// <summary>(The options window's Keybinds tab:) when the keys work, and the keys - in groups.</summary>
        internal bool DrawKeys(Settings config) {
            var changed = false;
            keysDrawnFrame = ImGui.GetFrameCount();
            plugin.CaptureGuardTick();
            if(plugin.CapturingKey != 0) CaptureKey(config);
            changed |= plugin.DrawKeyConditions(Scale);
            var none = false;
            bool Group(string title, string id) {
                ImGui.Spacing();
                ImGui.TextColored(new Vector4(0.95f, 0.55f, 0.85f, 1f), title);
                ImGui.Separator();
                if(!ImGui.BeginTable(id, 4, ImGuiTableFlags.SizingFixedFit)) return false;
                ImGui.TableSetupColumn("what", ImGuiTableColumnFlags.WidthFixed, KeyLabelWidth);
                ImGui.TableSetupColumn("key", ImGuiTableColumnFlags.WidthFixed, 170 * Scale);
                ImGui.TableSetupColumn("mode", ImGuiTableColumnFlags.WidthFixed, 70 * Scale);
                ImGui.TableSetupColumn("clear", ImGuiTableColumnFlags.WidthFixed);
                return true;
            }
            if(Group("Hands", "##keyshands")) {
                    changed |= KeyRow(10, "Left Hand (Grab/Slap)", ref config.LeftHandKey, false, false, ref none, "With the grab key held: your left hand.");
                    changed |= KeyRow(11, "Right Hand (Grab/Slap)", ref config.RightHandKey, false, false, ref none, "With the grab key held: your right hand.");
                    changed |= KeyRow(12, "Slide (Hands/Mouth)", ref config.SlideKey, false, false, ref none, "Held: the hand on a body - or your mouth - follows the mouse over the skin.");
                    changed |= KeyRow(1, "Grab / slap", ref config.Key, false, false, ref none, "Hold it and click a body: a quick click slaps, holding grabs and pulls.\nHolding: middle mouse slides the hand, the wheel turns your elbow.");
                    changed |= KeyRow(2, "Group grab", ref config.GroupKey, false, false, ref none, "Hold it instead of the grab key: both sides at once (both cheeks, both breasts).");
                    changed |= KeyRow(3, "Hand lock", ref config.HandLockKey, true, false, ref none, "Press: your hands keep holding after you let go of the mouse.\nPress again: the grabs let go (hand holding and leashes stay - \"Let go of all\" ends those).");
                    changed |= HideNoteTick(3, ref config.HideLockNote);
                    changed |= KeyRow(4, "Up / down mirror", ref config.UpDownMirrorKey, true, false, ref none, "Group grabs move one side up and the other down.");
                    changed |= HideNoteTick(4, ref config.HideMirrorNote);
                    changed |= KeyRow(6, "Let go of all", ref config.LetGoKey, true, false, ref none, "Everything lets go: your hands, your leashes (back in your hands), walking with anyone -\nand you slip off a pair's leash. Also: /slappy stop");
                ImGui.EndTable();
            }
            if(Group("Body", "##keysbody")) {
                    changed |= KeyRow(8, "Kiss", ref config.KissKey, true, false, ref none, "Hold it and hold the left mouse button on someone's skin: your lips go there (on their mouth: a kiss on the lips).\nThe middle button slides them; the hand lock keeps them there. Kissing mode on or not.");
                    changed |= KeyRow(15, "Target lip kiss", ref config.LipKissKey, true, false, ref none, "Hold it: you kiss your target on the lips - no click (nobody targeted: whoever's nearest). Let go: the kiss ends.\nKissing mode on or not.");
                    changed |= KeyRow(16, "Hug", ref config.HugKey, true, false, ref none, "Your arms round your target, from wherever you stand by them. Press again: let go.  (/slappy hug)");
                    changed |= KeyRow(9, "Crouch", ref config.CrouchKey, true, false, ref none, "Hold it and turn the mouse wheel: down you go, a notch at a time - and back up.");
                    changed |= KeyRow(7, "Undress", ref config.UndressKey, true, false, ref none, "With a hand on someone: what they wear where your last-placed hand is comes off\n(head, top, gloves, legs, shoes) - through Glamourer; what it becomes is in the cog's Undress tab. A pair is asked first, and it's their game that does it.\nYourself: at once. /slappy redress puts everything back.");
                ImGui.EndTable();
            }
            if(Group("Together", "##keystogether")) {
                    changed |= KeyRow(5, "Hold hands", ref config.HoldHandsKey, true, false, ref none, "Your target (within 5 m): their hand taken. On someone whose hand you hold: let go.\nCarrying a leash: clips it on them instead.");
                    changed |= KeyRow(13, "Carry", ref config.CarryKey, true, false, ref none, "Your target: picked up - or put down.");
                    changed |= KeyRow(14, "Leash", ref config.LeashKey, true, false, ref none, "The leash menu.");
                ImGui.EndTable();
            }
            return changed;
        }

        private static int KeyDefault(int which) => which switch {
            1 => (int)Dalamud.Game.ClientState.Keys.VirtualKey.MENU, 2 => (int)Dalamud.Game.ClientState.Keys.VirtualKey.CONTROL,
            10 => 0x01, 11 => 0x02, 12 => 0x04, _ => 0,
        };

        private bool KeyRow(int which, string label, ref int key, bool clearable, bool hasMode, ref bool toggle, string tip) {
            var changed = false;
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.AlignTextToFramePadding();
            ImGui.TextUnformatted(label);
            if(ImGui.IsItemHovered()) ImGui.SetTooltip(tip);
            ImGui.TableNextColumn();
            var capturing = plugin.CapturingKey == which;
            var shown = capturing ? (capturingSoFar != 0 ? Plugin.ComboLabel(capturingSoFar) + " + ..." : "Press keys... (Esc: cancel)") : Plugin.ComboLabel(key);
            // (the crouch key, the kiss key: only half of it - the other half's what goes with it, greyed out: the wheel,
            // the left hand's button)
            var withWheel = which is 9 or 8;
            var keyWidth = withWheel ? (ImGui.GetContentRegionAvail().X - ImGui.CalcTextSize("+").X - ImGui.GetStyle().ItemSpacing.X * 2) / 2 : -1;
            // (the undress key, the carry key: the other way round - what goes with it first, greyed out: the grab key held
            // on someone; your target)
            if(which is 7 or 13 or 16) {
                var half = (ImGui.GetContentRegionAvail().X - ImGui.CalcTextSize("+").X - ImGui.GetStyle().ItemSpacing.X * 2) / 2;
                ImGui.BeginDisabled();
                ImGui.Button((which == 7 ? "Grab" : "Target") + $"###with{which}", new Vector2(half, 0));
                ImGui.EndDisabled();
                ImGui.SameLine();
                ImGui.AlignTextToFramePadding();
                ImGui.TextUnformatted("+");
                ImGui.SameLine();
                keyWidth = -1;
            }
            if(ImGui.Button(shown + $"###Key{which}", new Vector2(keyWidth, 0)) && plugin.CaptureMouseGuard <= 0)
                plugin.CapturingKey = capturing ? 0 : which;
            if(withWheel) {
                ImGui.SameLine();
                ImGui.AlignTextToFramePadding();
                ImGui.TextUnformatted("+");
                ImGui.SameLine();
                ImGui.BeginDisabled();
                ImGui.Button((which == 9 ? "Scroll Wheel" : Plugin.ComboLabel(plugin.config.LeftHandKey)) + $"###with{which}", new Vector2(-1, 0));
                ImGui.EndDisabled();
            }
            ImGui.TableNextColumn();
            // held down only while held, or pressed once on / once off
            if(hasMode && ImGui.Button((toggle ? "Toggle" : "Hold") + $"###Mode{which}", new Vector2(-1, 0))) { toggle = !toggle; changed = true; }
            if(hasMode && ImGui.IsItemHovered()) ImGui.SetTooltip("Hold: on while the key's held. Toggle: press once on, once off. Click to switch.");
            ImGui.TableNextColumn();
            if(clearable && key != 0 && ImGui.SmallButton($"Clear##clear{which}")) { key = 0; changed = true; }
            // (the ones that can't be unset: back to what they start as)
            if(!clearable && KeyDefault(which) is var start and not 0 && key != start && ImGui.SmallButton($"Reset##reset{which}")) { key = start; changed = true; }
            return changed;
        }

        /// <summary>The row just drawn: its note at the top left ticked away, in the column beside the key.</summary>
        private static bool HideNoteTick(int which, ref bool hide) {
            ImGui.TableSetColumnIndex(2);
            return ImGui.Checkbox($"Hide UI##hidenote{which}", ref hide);
        }

        private void CaptureKey(Settings config) {
            var (done, cancelled, combo) = plugin.CaptureCombo();
            capturingSoFar = combo;
            if(!done) return;
            var which = plugin.CapturingKey;
            plugin.CapturingKey = 0;
            capturingSoFar = 0;
            if(cancelled) return;
            if(which == 2) config.GroupKey = combo;
            else if(which == 3) config.HandLockKey = combo;
            else if(which == 4) config.UpDownMirrorKey = combo;
            else if(which == 5) config.HoldHandsKey = combo;
            else if(which == 6) config.LetGoKey = combo;
            else if(which == 7) config.UndressKey = combo;
            else if(which == 8) config.KissKey = combo;
            else if(which == 15) config.LipKissKey = combo;
            else if(which == 9) config.CrouchKey = combo;
            else if(which == 10) config.LeftHandKey = combo;
            else if(which == 11) config.RightHandKey = combo;
            else if(which == 12) config.SlideKey = combo;
            else if(which == 13) config.CarryKey = combo;
            else if(which == 14) config.LeashKey = combo;
            else if(which == 16) config.HugKey = combo;
            else config.Key = combo;
            plugin.Save();
        }

        private int capturingSoFar;

    }
}
