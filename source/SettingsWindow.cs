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

        public SettingsWindow(Plugin plugin) : base("Slappy & Grabby###GrabbySlappy") {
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
            if(lastSize == default) kept = Math.Clamp(fromWidth, MinZoom, 2f);
            else if(dx > 1f || dy > 1f) kept = Math.Clamp(dx >= dy ? fromWidth : fromHeight, MinZoom, 2f);
            zoom = kept;
            ImGui.SetWindowFontScale(zoom);
            var layout = baseWidth * zoom;
            plugin.layoutLeft = left;
            plugin.layoutWidth = layout;
            var draw = ImGui.GetWindowDrawList();

            // ---- the header: the badge, the name - and under it whether you're connected; the round buttons at the right
            {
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
                if(!config.SyncEnabled) { status = "Sync off - only you see what you do"; colour = Muted; }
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

            // ---- right now: what's going on with you - and STOP ALL beside it
            {
                var stopWidth = 150 * Scale;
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
                    ImGui.TextColored(Muted, "Target someone and pick something below.");
                }
                // (STOP ALL: at the card's right, as tall as what's beside it - at least a good big button)
                var rowsEnd = ImGui.GetCursorPosY();
                var height = MathF.Max(rowsEnd - cardStartY - style.ItemSpacing.Y, 64 * Scale);
                ImGui.SetCursorPos(new Vector2(CardInsetLeft + layout - CardInset * 2 - stopWidth, cardStartY));
                if(StopButton(new Vector2(stopWidth, height))) StopAll();
                Tip("Everything stops: every hand lets go, your leashes come back into your hands, you put down whoever you carry, all DPS ends,\nthe phone goes away, your limbs stop dangling, you leave a fight, nobody walks with you - and you slip off a pair's leash.\nSame as the let go of all key and /slappy stop.");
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
                // (each card as wide as its tiles: the tiles the same width in both)
                var share = (layout - gap) * tiles.Length / (tiles.Length + fun.Length);
                TileCard(top, share, "Together", Coral, CoralLit, tiles);
                TileCard(top + new Vector2(share + gap, 0), layout - gap - share, "Fun", Teal, TealLit, fun);
                ImGui.SetCursorScreenPos(new Vector2(top.X, top.Y + TileCardHeight + 8 * Scale));
            }

            // ---- DPS: yours into their spot (give) or theirs into yours (receive)
            // (folded away like sync: what's going on with you at the right)
            bool giving = false, receiving = false;
            for(var w = 0; w < 5; w++) { giving |= plugin.GivingIn(w); receiving |= plugin.ReceivingIn(w); }
            var dpsSummary = giving && receiving ? "giving & receiving" : giving ? "giving" : receiving ? "receiving" : string.Empty;
            var dpsOpen = config.DpsSectionOpen;
            SectionBar("dps", FontAwesomeIcon.Fire, "Dynamic Penetration System (18+)", dpsSummary, Amber, ref dpsOpen, layout);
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
                for(var row = 0; row < 2; row++) {
                    var bottom = row == 1;
                    var rowTop = ImGui.GetCursorScreenPos();
                    BigText(draw, rowTop + new Vector2(0, (tileHeight - ImGui.GetFontSize() * 1.15f) / 2), bottom ? "Receive" : "Give", Soft, 1.15f);
                    ImGui.Dummy(new Vector2(label, tileHeight));
                    Tip(bottom ? "Your target's into your spot - they're asked first, unless they ticked DPS for you. Again: stop." : "Yours into your target's spot - they're asked first, unless they ticked DPS for you. Again: stop.");
                    for(var n = 0; n < 3; n++) {
                        var which = order[n];
                        ImGui.SetCursorScreenPos(rowTop + new Vector2(label + gap + n * (tile + gap), 0));
                        var lit = bottom ? plugin.ReceivingIn(which) : plugin.GivingIn(which);
                        if(TextTile($"{(bottom ? "r" : "g")}{which}", spots[n], tile, tileHeight, lit, AmberLit)) plugin.DpsCommand(which, bottom);
                        Tip(bottom ? $"/slappy bot {spots[n].ToLowerInvariant()}: your target's into your {spots[n].ToLowerInvariant()}." : $"/slappy top {spots[n].ToLowerInvariant()}: yours into your target's {spots[n].ToLowerInvariant()}.");
                    }
                    // the hands: left over right
                    for(var hand = 0; hand < 2; hand++) {
                        var which = hand == 0 ? DpsLeftHand : DpsRightHand;
                        ImGui.SetCursorScreenPos(rowTop + new Vector2(label + gap + 3 * (tile + gap), hand * (stackHeight + stackGap) + (tileHeight - stackHeight * 2 - stackGap) / 2));
                        var lit = bottom ? plugin.ReceivingIn(which) : plugin.GivingIn(which);
                        if(TextTile($"{(bottom ? "r" : "g")}{which}", hand == 0 ? "Left hand" : "Right hand", stackWidth, stackHeight, lit, AmberLit)) plugin.DpsCommand(which, bottom);
                    }
                    if(!bottom) {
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
                if(SectionBar("sync", FontAwesomeIcon.Wifi, "Sync", summary, Sky, ref syncOpen, layout)) {
                    BeginCard(Sky);
                    changed |= plugin.DrawSyncSettings();
                    EndCard(layout);
                }
            }

            if(changed) plugin.Save();
            // (what's in it, as tall as it is as it comes - and the window just big enough for it all at this size)
            baseHeight = (ImGui.GetCursorPosY() - contentTop) / zoom;
            var wanted = new Vector2(layout + padding.X * 2, contentTop + baseHeight * zoom + padding.Y);
            wanted = new Vector2(MathF.Round(wanted.X), MathF.Round(wanted.Y));
            if(MathF.Abs(size.X - wanted.X) > 1f || MathF.Abs(size.Y - wanted.Y) > 1f) ImGui.SetWindowSize(wanted);
            lastSize = wanted;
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
        private void TileCard(Vector2 at, float width, string title, Vector4 accent, Vector4 lit, (string Id, FontAwesomeIcon Icon, string Label, bool Lit, Action Do, string Tip)[] tiles) {
            var draw = ImGui.GetWindowDrawList();
            var height = TileCardHeight;
            draw.AddRectFilled(at, at + new Vector2(width, height), ImGui.GetColorU32(CardBg), 10 * Scale);
            draw.AddRectFilled(at, at + new Vector2(3 * Scale, height), ImGui.GetColorU32(accent), 10 * Scale, ImDrawFlags.RoundCornersLeft);
            BigText(draw, at + new Vector2(CardInset, CardInset * 0.8f), title.ToUpperInvariant(), accent, 1.05f);
            var gap = 6 * Scale;
            var tile = (width - CardInset * 2 - gap * (tiles.Length - 1)) / tiles.Length;
            for(var i = 0; i < tiles.Length; i++) {
                ImGui.SetCursorScreenPos(at + new Vector2(CardInset + i * (tile + gap), CardInset * 0.8f + 26 * Scale));
                if(Tile(tiles[i].Id, tiles[i].Icon, tiles[i].Label, tile, 62 * Scale, tiles[i].Lit, accent, lit)) tiles[i].Do();
                Tip(tiles[i].Tip);
            }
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
            ImGui.TextColored(Soft, rest);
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
        private float LayoutWidth(Settings config) {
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
