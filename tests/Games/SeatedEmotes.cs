using System;
using System.Collections;
using System.Collections.Generic;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using GameCharacter = FFXIVClientStructs.FFXIV.Client.Game.Character.Character;

namespace GrabbySlappy.Tests;

internal static unsafe partial class Program {
    private static ushort stoodBy;   // (what the game plays for the emote asked for, on their feet)
    private static byte AsksFor_(EmoteManager* of, ushort emote, void* how) { var c = (GameCharacter*)me; if(c->Timeline.BaseOverride != 0) return 0; *(ushort*)((nint)(&c->Timeline.TimelineSequencer) + 0xE0) = stoodBy; return 1; }
    private static byte PlaysOne_(EmoteController* of, uint emote, void* how) { *(ushort*)((nint)(&((GameCharacter*)me)->Timeline.TimelineSequencer) + 0xE0) = stoodBy; return 1; }

    /// <summary>An emote the game has for somebody who's sat is done sat: its own version, over the way they sit, the legs as they were; lying, with the arms. One for the hips up likewise. Only one there's no such thing of gets them up.</summary>
    private static void SeatedEmotes(params string[] types) {
        _ = Party; Slots(); var c = (GameCharacter*)me; ushort Base() => c->Timeline.BaseOverride; var slots = (ushort*)((nint)(&c->Timeline.TimelineSequencer) + 0xE0); ushort Slot(int i) => slots[i]; partOf[711] = partOf[703] = 1; partOf[721] = 3;
        var led = h.Get("ledAnimation")!; Headless.Set(led, "timelineKeys", new Dictionary<uint, string> { [640] = "event_base/event_base_chair_sit", [650] = "event_base/event_base_ground_sit" }); void Anew() { foreach(var list in new[] { "chair", "floor" }) Headless.Field(Party.Poses.It.GetType(), list).SetValue(Party.Poses.It, null); } Anew();
        object Sat(int plays, int part) => Headless.New("EmoteSat", ("Plays", (ushort)plays), ("Part", (byte)part)); object As(string how) => Enum.Parse(Headless.Kind("EmoteAs")!, how); object One(int plays, params (string, object?)[] more) => Headless.New("EmoteLoop", [("Plays", (ushort)plays), ("GoesOn", false), .. more]);
        var all = new Dictionary<uint, object> {
            [16] = One(700, ("Chair", Sat(701, 0)), ("Ground", Sat(702, 0)), ("Upper", Sat(703, 1))), [1] = One(710, ("Chair", Sat(711, 1)), ("Ground", Sat(711, 1)), ("Upper", Sat(711, 1))),
            [42] = One(720, ("Chair", Sat(721, 3)), ("Ground", Sat(721, 3)), ("Upper", Sat(721, 3)), ("Nods", true)), [46] = One(730, ("As", As("HipsUp"))), [12] = One(740) };
        var whole = (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(uint), all[16].GetType()))!; foreach(var (emote, one) in all) whole[emote] = one; object emotes = Party.Seats.Emotes.It; Headless.Set(emotes, "whole", whole);
        object? Hooked(string field, string with) { var hook = Headless.Field(emotes.GetType(), field).GetValue(emotes)!; var original = Headless.Field(hook.GetType(), "original").GetValue(hook)!; original.GetType().GetMethod("Set", Headless.Any)!.Invoke(original, [Delegate.CreateDelegate(hook.GetType().GetGenericArguments()[0], typeof(Program).GetMethod(with, Headless.Any)!)]); return null; } Hooked("asks", nameof(AsksFor_)); Hooked("hook", nameof(PlaysOne_));
        void Ask(uint emote) { stoodBy = (ushort)Open.Of(all[emote]).Plays; Check((byte)emotes.GetType().GetMethod("Asked", Headless.Any)!.Invoke(emotes, [null, (ushort)emote, null])! == 1, $"{emote}: the game won't have it, sat"); }
        // (somebody else's comes by the game's other way, and they're held all the while)
        var theirs = (EmoteController*)System.Runtime.InteropServices.NativeMemory.AllocZeroed((nuint)sizeof(EmoteController)); theirs->OwnerObject = (FFXIVClientStructs.FFXIV.Client.Game.Character.BattleChara*)me;
        void Told_(uint emote) { stoodBy = (ushort)Open.Of(all[emote]).Plays; emotes.GetType().GetMethod("Detour", Headless.Any)!.Invoke(emotes, [System.Reflection.Pointer.Box(theirs, typeof(EmoteController*)), emote, null]); }
        void Waves() { var bone = Bone("j_ude_a_r"); var under = new bool[myPose->ModelPose.Length]; var p = myPose->ModelPose[bone].Translation; var pin = new Vector3(p.X, p.Y, p.Z); var q = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -1.9f); for(var i = 0; i < under.Length; i++) { under[i] = i == bone || myPose->Skeleton->ParentIndices[i] >= 0 && under[myPose->Skeleton->ParentIndices[i]]; if(!under[i]) continue; var b = myPose->ModelPose.Data + i; var at = pin + Vector3.Transform(new Vector3(b->Translation.X, b->Translation.Y, b->Translation.Z) - pin, q); var r = Quaternion.Normalize(q * new Quaternion(b->Rotation.X, b->Rotation.Y, b->Rotation.Z, b->Rotation.W)); (b->Translation.X, b->Translation.Y, b->Translation.Z) = (at.X, at.Y, at.Z); (b->Rotation.X, b->Rotation.Y, b->Rotation.Z, b->Rotation.W) = (r.X, r.Y, r.Z, r.W); } }
        foreach(var type in types) {
            stands = Stood; var lies = type == "rp_sun_lounger"; var item = Up(type, Stood + new Vector3(0, 0, 2.6f)); Frames(5); Party.Seats.Click(item); Check(Till(16, () => ((string)Party.Seats.Mine).Length > 0), type + ": on it"); Frames(160); var home = Base(); Check(home == (lies ? 3 : 640), type + ": not held in the way they sit", home); Vector3 hips = Drawn("j_kosi"), foot = Drawn("j_asi_d_l"), head = Drawn("j_kao"), hand = Drawn("j_te_r");
            (float Off, float Hand, float Jump) Goes(int frames) { float off = 0, jump = 0; var was = Drawn("j_te_r"); for(var i = 0; i < frames; i++) { Frame(); off = MathF.Max(off, MathF.Max(Vector3.Distance(hips, Drawn("j_kosi")), Vector3.Distance(foot, Drawn("j_asi_d_l")))); jump = MathF.Max(jump, Vector3.Distance(was, Drawn("j_te_r"))); was = Drawn("j_te_r"); } return (off, Vector3.Distance(hand, was), jump); }
            // (lying they stir by themselves, slowly: that much isn't the emote's)
            var stirs = .03f; if(lies) { for(var i = 0; i < 8; i++) stirs = MathF.Max(stirs, Goes(100).Off + .01f); if(looks) Console.WriteLine($"     {type}: {stirs * 1000:0} mm with nothing going on"); }
            foreach(var (emote, how, told) in new[] { (1u, "Over", false), (1u, "Over", true), (42u, "Over", false), (16u, lies ? "Over" : "Sat", false), (46u, "HipsUp", true) }) {
                var name = $"{type}, {emote}{(told ? " told" : "")}"; if(told) Told_(emote); else Ask(emote); dynamic s = Party.Seats.Sitting[me]; var over = how == "Over"; var part = emote == 42 ? 3 : 1; var plays = emote switch { 1 => 711, 42 => 721, 46 => 730, _ => lies ? 703 : 701 };
                Check(Base() == (over ? home : plays) && (!over || Slot(0) == home && Slot(part) == plays), name + ": not the game's own for that", (Base(), Slot(0), Slot(1), Slot(3))); if(emote != 42) sways = Waves; var did = Goes(50);
                Check(over ? s.Run == null && s.Over != null : s.Run != null && (string)s.Run.Does.As.ToString() == how, name + ": not taken up", (s.Run?.ToString(), s.Over?.ToString())); Check(did.Off < stirs, name + ": up from it", did.Off); if(emote != 42) Check(did.Hand > .25f, name + ": nothing's to be seen of it", did.Hand); else if(!lies) Check(did.Hand < .03f, name + ": a nod takes their arms", did.Hand); Check(MathF.Abs(Drawn("j_kao").Y - head.Y) < .08f, name + ": the head's gone up", Drawn("j_kao").Y - head.Y); Check(Finite() && Torn() < .02f, name + ": a limb that grows or shrinks", Torn());
                // over, as the game does it
                sways = null; if(over) { slots[part] = 0; Frames(3); Check(s.Over == null, name + ": never over"); } else Check(Till(9, () => Party.Seats.Sitting[me].Run == null), name + ": never over"); var back = Goes(70); Check(Base() == home && back.Hand < stirs && back.Off < stirs, name + ": not back as they were", (Base(), back)); if(looks) Console.WriteLine($"     {name}: {how}, legs and hips {did.Off * 1000:0} mm off, a hand {did.Hand * 100:0} cm, at most {MathF.Max(did.Jump, back.Jump) * 100:0.0} a frame");
            }
            // one there's no such thing of: up for it; and one there is, begun meanwhile: back down
            Ask(12); Frames(90); Check(Base() == 740 && Party.Seats.Sitting[me].Run != null, type + ": one they stand up for isn't taken up", Base()); Check(Drawn("j_kao").Y > head.Y + .2f, type + ": not up for it", Drawn("j_kao").Y - head.Y);
            Ask(1); Check(Base() == home && Slot(1) == 711, type + ": stood, and not back down for one that's done sat", Base()); Frames(120); Check(Party.Seats.Sitting[me].Run == null && (ushort)Party.Seats.Sitting[me].Anim == home, type + ": held in nothing after", (ushort)Party.Seats.Sitting[me].Anim); var down = Goes(30); Check(down.Off < stirs, type + ": not back down", down.Off); slots[1] = 0; Frames(30);
            if(!lies) { Party.Poses.Mine = 1; Frames(60); Check(Base() == 650, type + ": not as on the ground", Base()); Ask(16); Check(Base() == 702, type + ": on the ground, and not the one for that", Base()); Frames(40); Check(Party.Seats.Sitting[me].Run != null, type + ": on the ground, not taken up"); Till(9, () => Party.Seats.Sitting[me].Run == null); Party.Poses.Mine = 0; Frames(60); }
            // their own legs let go of: it's done sat all the same
            if(!lies) { Party.Seats.Legs = true; Frames(90); var low = Drawn("j_kao").Y; Ask(1); Frames(40); Check(Base() == home && Slot(1) == 711 && MathF.Abs(Drawn("j_kao").Y - low) < .08f, type + ": free legs, and up for it", Drawn("j_kao").Y - low); slots[1] = 0; Party.Seats.Legs = false; Frames(30); }
            Party.Seats.GetUp(); Till(5, () => !(bool)Party.Seats.Any); c->Timeline.BaseOverride = 0; for(var i = 0; i < 4; i++) slots[i] = 0; Gone(item); stands = Stood; Frames(5);
        }
        partOf.Clear(); Headless.Set(led, "timelineKeys", new Dictionary<uint, string>()); Anew(); Headless.Set(emotes, "whole", null); System.Runtime.InteropServices.NativeMemory.Free(theirs);
    }
}
