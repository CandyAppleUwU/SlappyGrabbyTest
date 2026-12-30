using System;
using System.Collections;
using System.Linq;
using System.Numerics;
using System.Text.Json;

namespace GrabbySlappy.Tests;

// What stands about and isn't a game: ridden, sat on, cooked at, typed at, worn, put on a tray. Each by you, told of, and the same by a pair; and let go of whatever becomes of it.
internal static unsafe partial class Program {
    private static dynamic Party { get { if(!follows) { follows = true; Headless.Asked(typeof(FFXIVClientStructs.FFXIV.Client.Game.Character.Character), "IsJumping", (nint)(delegate* unmanaged<nint, nint, nint, nint, nint>)&Nothing); } return games.Around; } }
    /// <summary>What a pair's plugin says of it.</summary>
    private static void Tells(string more) { Heard(JsonDocument.Parse("{\"v\":1" + more + "}").RootElement); }
    private static void Quiet() { Tells(""); }
    private static bool Told(string name, Func<JsonElement, bool> right) => Said().TryGetProperty(name, out var one) && right(one);

    private static void Riding() { _ = Party;
        foreach(var type in new[] { "rp_bike", "rp_scooter", "rp_skateboard" }) {
            var item = Up(type, Stood + new Vector3(0, 0, 2.5f)); Frames(5); string key = item.Key;
            Party.Rides.Click(item); Check(Till(6, () => (string)Party.Rides.Mine == key), type + ": over to it and on"); Check(Till(3, () => (bool)Party.Rides.Rides_(me)), type + ": on it");
            Frames(60); Check(Finite(), type + ": a body that's nowhere"); Check(Told("ride", d => d[0].GetString() == key), type + ": told of", Said());
            for(var i = 0; i < 90; i++) { stands += new Vector3(.05f, 0, .02f); Frame(); } var off = (Vector3)item.P.Grip.At - stands; Check(new Vector2(off.X, off.Z).Length() < 1.2f, type + ": it comes along", off); Check(Finite(), type + ": a body that's nowhere, riding");
            Party.Rides.GetOff(); Check(Till(4, () => !(bool)Party.Rides.Any), type + ": off it"); Check(!Said().TryGetProperty("ride", out _), type + ": still told of");
            // (taken away under you)
            Frames(5); Party.Rides.Click(item); Till(6, () => (bool)Party.Rides.Rides_(me)); Gone(item); Check(Till(4, () => !(bool)Party.Rides.Any), type + ": gone under you"); stands = Stood; Frames(5);
            var a = Up(type, There + new Vector3(.5f, 0, 0), ours: false); Frames(3); key = a.Key; for(var i = 0; i < 60; i++) { Tells($",\"ride\":[\"{key}\",{i / 20}]"); Frame(); } Check((bool)Party.Rides.Rides_(pal), type + ": a pair's on theirs");
            Party.Rides.Click(a); Frames(5); Check(((string)Party.Rides.Mine).Length == 0, type + ": two on one"); Quiet(); Check(Till(4, () => !(bool)Party.Rides.Any), type + ": the pair's off"); Gone(a); Frames(3);
        }
    }

    private static void Sitting() { _ = Party;
        foreach(var type in new[] { "rp_chair", "rp_hottub" }) {
            var item = Up(type, Stood + new Vector3(0, 0, 2.5f)); Frames(5); string key = item.Key; int places = item.P.Rig.Sits.Length;
            Party.Seats.Click(item); Check(Till(9, () => (string)Party.Seats.Mine == key), type + ": over to it and down"); Check(Till(3, () => (bool)Party.Seats.Any && Told("seat", d => d[0].GetString() == key)), type + ": told of", Said());
            Frames(90); Check(Finite(), type + ": a body that's nowhere"); Check((int)Party.Seats.Free(item) == places - 1, type + ": one place less", (int)Party.Seats.Free(item));
            float? water = Party.Seats.Water(me); Check(water != null == (type == "rp_hottub"), type + ": how high the water is", water);
            // (a pair in a tub too: not in your place, but beside you)
            int mineAt = Said().GetProperty("seat")[1].GetInt32(); for(var i = 0; i < 60; i++) { Tells($",\"seat\":[\"{key}\",{mineAt},0]"); Frame(); } Check((int)Party.Seats.Free(item) == places - 1, type + ": two in one place");
            if(places > 1) { for(var i = 0; i < 60; i++) { Tells($",\"seat\":[\"{key}\",{(mineAt + 1) % places},1]"); Frame(); } Check((int)Party.Seats.Free(item) == places - 2, type + ": a pair beside you", (int)Party.Seats.Free(item)); }
            Quiet(); Party.Seats.GetUp(); Check(Till(4, () => !(bool)Party.Seats.Any), type + ": up again"); Party.Seats.Click(item); Till(9, () => ((string)Party.Seats.Mine).Length > 0); Gone(item); Check(Till(4, () => !(bool)Party.Seats.Any), type + ": gone under you"); stands = Stood; Frames(5);
        }
    }

    private static void Grilling() { _ = Party;
        var item = Up("rp_grill", Stood + new Vector3(0, 0, 1.1f)); Frames(3); long id = item.P.Id; string key = item.Key; var act = Headless.Kind("AroundSaid+Turning")!; object A(int n) => Enum.ToObject(act, n);
        dynamic On(int i) { return Party.Grills.Of(item).On[i]; } void I(int what, int spot) => Headless.Kind("Grills")!.GetMethod("I", Headless.Any)!.Invoke(((Open)Party.Grills).It, [((Open)item).It, A(what), spot]);
        scene.SetLit((long)me, id, true); I(1, 2); Check((bool)On(2).There, "a patty put on"); var since = Now; while(Now - since < 2) Frame(); float done = On(2).Down; Check(done is > .05f and < .3f, "it cooks on its lower side", done); I(0, 2); Check(Till(3, () => (bool)On(2).Over), "turned");
        Check(Told("gr", d => d[0].GetString() == key && d[1].GetInt32() == 2 && d[3].GetInt32() == 2), "told of", Said()); string says = Party.Grills.Says(item); Check(says.Length == 18 && says[6] == 'b' && says[0] == 'x', "what lies on it", says);
        // (somebody else at yours: theirs is done here, once each. Nonsense isn't)
        Tells($",\"gr\":[\"{key}\",5,1,0]"); Frames(5); Tells($",\"gr\":[\"{key}\",6,1,4]"); Frames(20); Check((bool)On(4).There, "a pair puts one on yours"); I(2, 4); Frames(20); Check(!(bool)On(4).There, "...once, not again and again");
        foreach(var bad in new[] { "7", "[]", "[1,2,3,4]", $"[\"{key}\",7,1,99]", $"[\"{key}\",8,1,-1]", $"[\"{key}\",9,77,1]" }) { Tells(",\"gr\":" + bad); Frames(3); } Quiet();
        // (and one of theirs, as they say it is)
        var theirs = Up("rp_grill", Stood + new Vector3(3, 0, 1), ours: false); Frames(3); Party.Grills.Hears(theirs, "a30x00b33x00x00x00"); dynamic there = Party.Grills.Of(theirs).On; Check((bool)there[0].There && !(bool)there[1].There && (bool)there[2].Over, "a pair's: as they say"); foreach(var bad in new[] { "", "a30", "zzzzzzzzzzzzzzzzzz", "a99b99a99b99a99b9é" }) Party.Grills.Hears(theirs, bad); Frames(5);
        Gone(theirs); Gone(item); Frames(5);
    }

    private static void Typing() { _ = Party;
        var item = Up("rp_laptop", Stood + new Vector3(0, .8f, .45f)); Frames(5); string key = item.Key; Party.Laptops.Click(item); Frames(60); Check((string)Party.Laptops.Mine == key && Told("lap", d => d.GetString() == key), "typed at, told of", Said());
        Check((bool)Party.Laptops.Holds(me, 0) && (bool)Party.Laptops.Holds(me, 1), "both hands on it"); Check(Finite(), "a body that's nowhere"); stands += new Vector3(0, 0, -1.2f); Check(Till(2, () => !(bool)Party.Laptops.Any), "walked off: no more of it");
        stands = Stood; Frames(3); for(var i = 0; i < 30; i++) { Tells($",\"lap\":\"{key}\""); Frame(); } Check((bool)Party.Laptops.Any, "a pair at it"); Gone(item); Frames(5); Check(!(bool)Party.Laptops.Any, "gone: nobody's at it"); Quiet(); Frames(2);
    }

    private static void Cuffed() { _ = Party;
        var item = props.Equip(me, 1, "rp_handcuffs", 1f); item.Key = "ABCDEF0199"; item.Shown = true; Frames(30); Party.Cuffs.PutOn(item, true); Frames(90); Check((bool)Party.Cuffs.Has(me), "on"); Check(Finite(), "a body that's nowhere"); Check(Told("cuff", d => d[0].GetString() == "ABCDEF0199" && d[1].GetInt32() == 1), "told of", Said());
        Party.Cuffs.TakeOff(); Frames(5); Check(!(bool)Party.Cuffs.Any && !Said().TryGetProperty("cuff", out _), "off again"); Gone(item); Frames(5);
        // (nobody puts them on somebody else: a pair who has yours on, has them on themselves, never you)
        var theirs = Up("rp_handcuffs", There, ours: false); Party.Cuffs.PutOn(theirs, false); Frames(5); Check(!(bool)Party.Cuffs.Has(me), "a pair's aren't put on you"); string key = theirs.Key; for(var i = 0; i < 20; i++) { Tells($",\"cuff\":[\"{key}\",0,0,0,0.5]"); Frame(); }
        Check((bool)Party.Cuffs.Has(pal) && !(bool)Party.Cuffs.Has(me), "theirs, on them alone"); Quiet(); Frames(5); Check(!(bool)Party.Cuffs.Has(pal), "a pair's: off again"); Gone(theirs); Frames(5);
    }

    private static void OnTrays() { _ = Party;
        var tray = Up("rp_tray_wood", Stood + new Vector3(0, .8f, 1)); Frames(10); int seats = tray.P.Rig.Seats.Length; Vector3 at = Open.Kind("Trays").SeatAt(tray, 0);
        var glass = props.Equip(me, 0, "rp_woodmug", 1f); glass.Key = "ABCDEF0188"; glass.Shown = true; Frames(20); scene.Put(glass.P.Id, at, .3f); Frames(10); Check(Party.Trays.On(tray, 0) is not null, "put down on it: it's on it"); Check((int)Party.Trays.FreeSeat(tray) == 1, "one place less", (int)Party.Trays.FreeSeat(tray)); Check(Told("tray", d => d.GetArrayLength() == 1 && d[0][1].GetString() == (string)tray.Key), "told of", Said());
        scene.Put(tray.P.Id, Stood + new Vector3(1, .8f, 1), 0f); Frames(20); Vector3 now = Open.Kind("Trays").SeatAt(tray, 0), stood = glass.P.Grip.At; Check(Vector3.Distance(now with { Y = 0 }, stood with { Y = 0 }) < .03f, "it goes along with it", stood - now);
        Gone(tray); Frames(60); Check(!(bool)Party.Trays.Any && Vector3.Distance((Vector3)glass.P.Grip.At, (Vector3)glass.P.PutAt) < .5f, "its tray's gone: put down there"); Gone(glass); Frames(5);
    }

    /// <summary>Whatever comes over the wire: nothing falls over, nobody's anywhere they shouldn't be.</summary>
    private static void Garbled() { _ = Party;
        var ride = Up("rp_bike", Stood + new Vector3(2, 0, 2)); var tub = Up("rp_hottub", Stood + new Vector3(-3, 0, 3)); Frames(3); string bike = ride.Key;
        foreach(var name in new[] { "ride", "seat", "sitp", "tray", "gr", "lap", "cuff" }) foreach(var value in new[] { "null", "true", "7", "-1", "1e30", "\"\"", "\"x\"", "[]", "{}", "[[]]", "[null,null,null,null,null]", $"[\"{bike}\",1e30,1e30,1e30,1e30]", $"[\"{bike}\",-5,-5,-5,-5]", "[\"" + new string('a', 60) + "\",0,0,0,0]", $"[[1,\"{bike}\",99,1e39]]" }) { try { Tells($",\"{name}\":{value}"); Frames(1); } catch(Exception ex) { Check(false, name + " " + value, Short(ex)); } }
        Check(Finite(), "a body that's nowhere"); Quiet(); Check(Till(4, () => !(bool)Party.Rides.Any && !(bool)Party.Seats.Any && !(bool)Party.Trays.Any && !(bool)Party.Laptops.Any && !(bool)Party.Cuffs.Any), "something's still on"); Gone(ride); Gone(tub); Frames(5);
        // (turned off in the middle of it)
        var chair = Up("rp_chair", Stood + new Vector3(0, 0, 2)); Party.Seats.Click(chair); Till(9, () => ((string)Party.Seats.Mine).Length > 0); Frames(30); h.Call("games.Off"); Check(!(bool)Party.On, "turned off: nobody's at anything"); Frames(5); Gone(chair); stands = Stood; Frames(5);
    }
}
