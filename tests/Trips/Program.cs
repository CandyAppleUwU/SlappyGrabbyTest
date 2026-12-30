global using static GrabbySlappy.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace GrabbySlappy {
    /// <summary>The plugin's clock, to be put forward by hand.</summary>
    internal static class Services {
        internal sealed class Clock { public TimeSpan Elapsed; }
        internal static readonly Clock clock = new();
    }
}

namespace GrabbySlappy.Tests {
    // The doors, rooms, sentences and menu lines are those thranos785 found in the game (pull request 118).
    internal static class Program {
        private static int failed;
        private static void Check(string what, bool ok, object? saw = null) {
            Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {what}{(saw == null || ok ? "" : $": {saw}")}");
            if(!ok) failed++;
        }

        private const uint Mist = 339, Limsa = 129, Uldah = 130, UldahLower = 131, Central = 141, Cottage = 282, ApartmentHall = 573, Apartment = 608, HouseIn = 2002737, HallIn = 2007402, HallRooms = 2007404;
        private static readonly Vector3 Door = new(10, 2, -30), Off = new(300, 5, 40);

        private static TripPlace Ward(int ward, uint zone = Mist) => new(zone, 0, ward, 0, true, TripEnd.Outside);
        private static TripPlace Zone(uint zone) => new(zone, 0, -1, 0, false, TripEnd.Unknown);
        private static TripPlace Inside(uint zone, ulong house, int room = 0, TripEnd kind = TripEnd.House) => new(zone, house, 4, room, false, kind);

        private static int Main() {
            Words();
            Lies();
            Took();
            Sentences();
            Yeses();
            Told();
            Console.WriteLine(failed == 0 ? "all passed" : $"{failed} FAILED");
            return failed == 0 ? 0 : 1;
        }

        private static readonly Trip[] Real = [
            new(TripDoor.House, HouseIn, Door, Ward(4), Inside(Cottage, 99), 0, TripTie.Hand),
            new(TripDoor.House, HallRooms, Door, Inside(ApartmentHall, 0x8000_0000_0000_0001, 0, TripEnd.Lobby), Inside(Apartment, 0x8000_0000_0000_0001, 42, TripEnd.Room), 0, TripTie.Leash),
            new(TripDoor.WardGate, TripRules.GateId, Door, Zone(135), Ward(11) with { Kind = TripEnd.Ward }, 7, TripTie.Balloon),
            new(TripDoor.WardShard, 2_003_395, Door, Ward(4), Ward(4) with { Kind = TripEnd.WardShard }, 9, TripTie.Carry),
            new(TripDoor.CityShard, 9, Door, Zone(Uldah), Zone(UldahLower) with { Kind = TripEnd.CityShard }, 20, TripTie.Tail),
            new(TripDoor.ZoneLine, 4_100_200, Door, Zone(Uldah), Zone(Central) with { Kind = TripEnd.Zone }, 0, TripTie.Hand),
            new(TripDoor.WarpNpc, 1_003_597, Door, Zone(Limsa), Zone(Central) with { Kind = TripEnd.Warp }, 0, TripTie.Hand),
        ];

        /// <summary>What's told is what's heard, and the server passes it on.</summary>
        private static void Words() {
            foreach(var trip in Real) {
                var said = TripWords.Say(trip);
                var heard = TripWords.Hear(said);
                Check($"told and heard: {trip.Door} to {trip.To.Kind}", heard == (trip with { From = trip.From with { Outside = false }, To = trip.To with { Outside = false } }), $"{said} -> {heard}");
                Check($"...small, and of letters the server takes: {trip.Door}", said.Length < 250 && said.All(c => c is >= ' ' and <= '~' and not ('"' or '\\')), said);
            }
            Check("a newer version may say more", TripWords.Hear(TripWords.Say(Real[0]) + "|5|what") != null);
        }

        /// <summary>A pair can say anything: what no door does isn't taken.</summary>
        private static void Lies() {
            var (house, room, ward, line) = (Real[0], Real[1], Real[2], Real[5]);
            foreach(var (what, trip) in new (string, Trip)[] {
                ("a door that's none (a placard)", house with { DoorId = 2002736 }), ("nowhere else at all", house with { To = house.From }),
                ("a room with no number", room with { To = room.To with { Room = 0 } }), ("a room far too high", room with { To = room.To with { Room = 9999 } }),
                ("a ward there isn't", ward with { To = ward.To with { Ward = 30 } }), ("a ward gone into from the wrong city", ward with { From = Zone(Uldah) }),
                ("a line to where you are", line with { To = line.From with { Kind = TripEnd.Zone } }), ("a house by a zone's line", line with { To = house.To }),
                ("a zone by a house's door", house with { To = line.To }), ("a shard that isn't named", Real[4] with { Shard = 0 }),
                ("out of the world", house with { At = new(1e9f, 0, 0) }), ("no place at all", house with { At = new(float.NaN, 0, 0) }),
                ("not joined in any way", house with { Tie = TripTie.None }), ("joined in one there isn't", house with { Tie = (TripTie)99 }),
                ("a door of a kind there isn't", house with { Door = (TripDoor)99 }), ("an end there isn't", house with { To = house.To with { Kind = (TripEnd)99 } }),
            }) Check("not taken: " + what, TripWords.Hear(TripWords.Say(trip)) == null);
            var good = TripWords.Say(house);
            foreach(var text in new[] { "", "tr1|", "pa|1|2", good.Replace("|4|", "|x|"), good.Replace(HouseIn.ToString(), "-5"), good.Replace(HouseIn.ToString(), "99999999999999999999"), string.Join('|', good.Split('|')[..^1]) })
                Check($"not taken: \"{text}\"", TripWords.Hear(text) == null);
        }

        private sealed class Known : TripKnown {
            public uint Near, Ward, Out;
            internal override uint WardShardAt(uint zone, Vector3 at) => Vector3.Distance(at, Door) < 30 ? 3 : Ward;
            internal override uint WardShardBy(Vector3 at) => Near;
            internal override uint CityShardAt(byte city, uint from, uint zone, Vector3 at) => Out;
            internal override bool CityHas(byte city, uint zone) => city == 2 && zone is Uldah or UldahLower;
            internal override bool Takes(uint person, uint zone) => person == 1_003_597 && zone == Central;
        }

        /// <summary>By where you've come out: which of the doors around you it was.</summary>
        private static void Took() {
            var asks = new Known();
            TripNear house = new(TripDoor.House, HouseIn, Door), hall = new(TripDoor.House, HallRooms, Door), gate = new(TripDoor.WardGate, 1, Door), shard = new(TripDoor.WardShard, 2_003_395, Door, Shard: 3),
                city = new(TripDoor.CityShard, 9, Door, City: 2), line = new(TripDoor.ZoneLine, 77, Door, Central), other = new(TripDoor.ZoneLine, 78, Door, 140), boat = new(TripDoor.WarpNpc, 1_003_597, Door), warp = new(TripDoor.Warp, 2_005_000, Door, Central);
            void Is(string what, TripPlace was, TripPlace here, Vector3 me, TripDoor? door, TripEnd to, params TripNear[] near) {
                var trip = TripTook.Which(was, Door, near.ToList(), here, me, asks);
                Check(what, door == null ? trip == null : trip != null && trip.Door == door && trip.To.Kind == to && trip.From == was && TripWords.Hear(TripWords.Say(trip)) != null, trip);
            }
            Is("into a house", Ward(4), Inside(Cottage, 99), Off, TripDoor.House, TripEnd.House, house, shard);
            Is("out of it", Inside(Cottage, 99), Ward(4), Off, TripDoor.House, TripEnd.Outside, house);
            Is("into a room, once it's known which", Inside(ApartmentHall, 1, 0, TripEnd.Lobby), Inside(Apartment, 1, 42, TripEnd.Room), Off, TripDoor.House, TripEnd.Room, hall);
            Is("...not yet", Inside(ApartmentHall, 1, 0, TripEnd.Lobby), Inside(Apartment, 1, 0, TripEnd.Unknown), Off, null, 0, hall);
            Is("still where you were", Ward(4), Ward(4), Door, null, 0, house, shard, gate);
            asks.Ward = 7;
            Is("into a ward", Zone(135), Ward(11), Off, TripDoor.WardGate, TripEnd.Ward, gate);
            Is("...by a city's shard", Zone(Limsa), Ward(11), Off, TripDoor.CityShard, TripEnd.Ward, city);
            Is("over to another ward", Ward(4), Ward(5), Off, TripDoor.WardGate, TripEnd.Ward, gate);
            Is("to the ward's other half", Ward(4), Ward(4), Off, TripDoor.WardGate, TripEnd.Ward, gate);
            Is("out of a ward", Ward(4), Zone(135), Off, TripDoor.WardGate, TripEnd.WardExit, gate);
            asks.Near = 9;
            Is("by a ward's shard", Ward(4), Ward(4), Off, TripDoor.WardShard, TripEnd.WardShard, shard, house);
            asks.Near = 3;
            Is("...back at the same one", Ward(4), Ward(4), Off, null, 0, shard);
            asks.Out = 20;
            Is("by a city's shard", Zone(Uldah), Zone(Uldah), Off, TripDoor.CityShard, TripEnd.CityShard, city, line);
            Is("...into its other half", Zone(Uldah), Zone(UldahLower), Off, TripDoor.CityShard, TripEnd.CityShard, city);
            Is("over a line, not the other one", Zone(Uldah), Zone(Central), Off, TripDoor.ZoneLine, TripEnd.Zone, other, line, city);
            Is("by a free door", Zone(Limsa), Zone(Central), Off, TripDoor.Warp, TripEnd.Warp, warp, line);
            Is("by somebody's boat", Zone(Limsa), Zone(Central), Off, TripDoor.WarpNpc, TripEnd.Warp, boat);
            Is("teleported away beside all of them", Zone(Uldah), Zone(478), Off, null, 0, line, boat, warp, city, house);
            Check("there: the same room", TripRules.Same(Inside(Apartment, 1, 42, TripEnd.Room), Inside(Apartment, 1, 42, TripEnd.Room)));
            Check("...not the one beside it", !TripRules.Same(Inside(Apartment, 1, 43, TripEnd.Room), Inside(Apartment, 1, 42, TripEnd.Room)));
            Check("...nor the same house in another ward", !TripRules.Same(Inside(Cottage, 98), Inside(Cottage, 99)));
            Check("...nor another ward", !TripRules.Same(Ward(5), Ward(4) with { Kind = TripEnd.Ward }));
            Check("rooms and their tabs", (TripRules.TabOf(0), TripRules.TabOf(1), TripRules.TabOf(15), TripRules.TabOf(16), TripRules.TabOf(512), TripRules.TabOf(513)) == (-1, 0, 0, 1, 34, -1));
        }

        /// <summary>The game's sentences, filled in, in its four languages - and nothing like them is answered.</summary>
        private static void Sentences() {
            foreach(var (sentence, said) in new[] {
                ("Enter <if([gstr1==gstr3],your,<if(gnum8,<ennoun(ObjStr,2,gnum8,1,1)>,gstr3)>'s)> room?", "Enter Somebody Else's room?"),
                ("<num(lnum1)>号室：<if(gnum8,<sheet(ObjStr,gnum8,0)>,gstr3)>の個室に移動します。 <br>よろしいですか？", "001号室：Somebody Elseの個室に移動します。\nよろしいですか？"),
                ("Wohnung Nr. <num(lnum1)> von <if([gstr1==gstr3],dir,gstr3)> betreten?", "Wohnung Nr. 15 von Somebody Else betreten?"),
                ("Aller dans la chambre n°<num(lnum1)> (<if(gnum8,<sheet(ObjStr,gnum8,0)>,gstr3)>)<nbsp>?", "Aller dans la chambre n°15 (Somebody Else)\u00A0?"),
            }) {
                var always = TripRules.Always(sentence);
                Check($"\"{said.Replace('\n', ' ')}\"", TripRules.Says(said, always), string.Join(" / ", always));
                Check("...not another question", !TripRules.Says("Relinquish all rights to this property?", always) && !TripRules.Says("Destroy this item?", always));
            }
            Check("a sentence that isn't there asks nothing", !TripRules.Says("Anything?", TripRules.Always("")) && !TripRules.Says("Anything?", TripRules.Always("<num(lnum1)>")));
            foreach(var line in new[] { "Mist Beach", "[Main] Mist Beach.", "\u00A0Mist Beach。" }) Check($"the line \"{line}\"", TripRules.IsPlaceLine(line, "Mist Beach."));
            Check("not one that only begins like it", !TripRules.IsPlaceLine("Mist Beach West", "Mist Beach") && !TripRules.IsPlaceLine("", "") && !TripRules.IsPlaceLine("Cancel", ""));
        }

        /// <summary>A yes for this once: only the one, only with them, only to there, only for a while.</summary>
        private static void Yeses() {
            var along = new OnceAlong();
            void At(double s) => clock.Elapsed = TimeSpan.FromSeconds(s);
            At(100);
            along.Led("A", TripTie.Leash);
            Check("let go of while they're here: used up as ever", !along.Keeps("A", TripTie.Leash, here: true));
            Check("gone all at once: it waits", along.Keeps("A", TripTie.Leash, here: false));
            Check("...only that one, only with them", !along.Keeps("A", TripTie.Hand, false) && !along.Keeps("B", TripTie.Leash, false));
            Check("...and counts nowhere else yet", along.Into("A", Cottage) == TripTie.None && along.Into("A", 0) == TripTie.None);
            At(121);
            Check("...not for long", !along.Keeps("A", TripTie.Leash, false));
            along.After("A", TripTie.Leash, Cottage);
            Check("on your way after them it's kept", along.Keeps("A", TripTie.Leash, true) && along.Into("A", Cottage) == TripTie.Leash);
            Check("...into there only", along.Into("A", Apartment) == TripTie.None && along.Into("B", Cottage) == TripTie.None);
            At(197);
            Check("...and not for good", !along.Keeps("A", TripTie.Leash, true) && along.Into("A", Cottage) == TripTie.None);
            along.After("A", TripTie.Hand, Cottage);
            along.Over("A");
            Check("over: gone", !along.Keeps("A", TripTie.Hand, true) && along.Into("A", Cottage) == TripTie.None);
        }

        /// <summary>What the server hears of where you are.</summary>
        private static void Told() {
            var said = new HereSaid();
            Check("nothing said yet", !said.Said && said.Due() && !said.Due());
            Check("somewhere new: said", said.Says("a", out var moved) && moved && said.Said);
            Check("the same again: not", !said.Says("a", out moved) && !moved);
            said.Now();
            Check("...but when it's asked for", said.Due() && said.Says("a", out moved) && !moved);
            said.Anew();
            Check("another connection: all of it", !said.Said && said.Says("a", out moved) && moved);
            var going = false;
            said.Also(() => going);
            Check("not on your way", !said.Away);
            going = true;
            Check("on your way: those around are let go of once", said.Away && said.Leaves() && !said.Leaves());
            said.Back();
            Check("...and once again the next time", said.Leaves());
        }
    }
}
