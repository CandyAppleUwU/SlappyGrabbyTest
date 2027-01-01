using System;
using System.Collections.Generic;
using System.Linq;
using System.Collections;
using System.Numerics;
using System.Text.Json;

namespace GrabbySlappy.Tests;

internal static unsafe partial class Program {
    /// <summary>What one hand does by itself goes on while the other does something else: a ball bounced and a drink had. Not two at the lips, nor what takes both hands.</summary>
    private static void BothHands() {
        _ = Party; stands = Stood; var first = props.Equip(me, 0, "rp_mug", 1f); Frames(5); Gone(first); Frames(5); bool Does(dynamic item, string use, long with = 0, bool hold = false) {
            var request = Headless.Dll.GetType("SlappyProps.Request")!.GetConstructors().MaxBy(c => c.GetParameters().Length)!;
            var asks = request.Invoke(request.GetParameters().Select(p => p.Name switch { "Actor" => (object?)(long)me, "Item" => (long)item.P.Id, "Action" => Enum.Parse(Headless.Dll.GetType("SlappyProps.Use")!, use), "Target" => with, "Hold" => hold, _ => p.HasDefaultValue && !(p.DefaultValue is null && p.ParameterType.IsValueType) ? p.DefaultValue : p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType) : null }).ToArray());
            return (bool)props.Scene.Start(asks);
        }
        dynamic Has(string type, int side) { var item = props.Equip(me, side, type, 1f) ?? throw new Exception(type); item.Key = $"ABCDEF03{side}{type.Length:00}"[..10]; item.Shown = true; Frames(90); return item; } string Doing(dynamic item) => props.Scene.Doing((long)item.P.Id) is { } does ? does.Item1.ToString() : "";
        var ball = Has("rp_basketball", 0); var mug = Has("rp_mug", 1); Check(Does(ball, "Dribble", hold: true), "a ball can't be bounced", (string)props.Scene.Reason); Frames(60); float full = mug.P.Fill;
        Check(Does(mug, "Sip"), "bouncing a ball, and no drink", (string)props.Scene.Reason); float low = 99, high = -99, near = 9; for(var i = 0; i < 150; i++) { Frame(); if(i < 60) Check(Doing(ball) == "Dribble", "the ball's stopped for a sip"); low = MathF.Min(low, ((Vector3)ball.P.Grip.At).Y); high = MathF.Max(high, ((Vector3)ball.P.Grip.At).Y); near = MathF.Min(near, Vector3.Distance((Vector3)mug.P.Grip.At, Drawn("j_kao"))); }
        if(looks) Console.WriteLine($"     the ball goes {(high - low) * 100:0} cm up and down, the mug {near * 100:0} cm from the head, {full:0.00} in it and {(float)mug.P.Fill:0.00} after"); Check(high - low > .15f, "the ball isn't bounced meanwhile", high - low); Check(near < .25f, "the mug never gets to the lips", near); Check((float)mug.P.Fill < full, "nothing's drunk", (float)mug.P.Fill); Frames(200); Check(Doing(ball) == "Dribble" && Doing(mug) == "", "the ball stops as the sip's over", (Doing(ball), Doing(mug))); Check(Finite(), "a body that's nowhere");
        // put down meanwhile, too; what takes both hands waits
        Check((bool)props.Scene.Place((long)me, (long)mug.P.Id, Stood + new Vector3(-.3f, .8f, .4f), 0f), "bouncing a ball, and the mug can't be put down", (string)props.Scene.Reason); Frames(150); Check((bool)mug.P.Placed && Doing(ball) == "Dribble", "put down, and the ball's stopped"); Gone(ball); Gone(mug); Frames(5);
        var smoke = Has("rp_cigarette", 0); props.Scene.SetLit((long)me, (long)smoke.P.Id, true); var wine = Has("rp_wine", 1); Check(Does(smoke, "Puff"), "a puff", (string)props.Scene.Reason); Frames(20); Check(!Does(wine, "Sip"), "a puff and a sip at once"); Frames(400); Gone(smoke); Gone(wine); Frames(5);
        var fan = Has("rp_fan", 0); var bottle = Has("rp_winebottle", 1); var glass = Up("rp_wine", Stood + new Vector3(-.3f, .8f, .4f)); Frames(5); glass.P.Fill = .1f; Check(Does(fan, "Fan", hold: true), "a fan", (string)props.Scene.Reason); Frames(30); Check(!Does(bottle, "Pour", (long)glass.P.Id), "poured with one hand, fanned with the other"); Gone(fan); Gone(bottle); Gone(glass); Frames(5);
    }

    /// <summary>A throw as pairs see it: the arm back while it's aimed, however often the same ball's been thrown before, and one swing for one throw.</summary>
    private static void Throws() {
        Open throwing = Open.Of(h.Get("throwing")!); dynamic throws = throwing; var ball = props.Equip(me, 1, "rp_basketball", 1f); if(((string)ball.Key).Length == 0) ball.Key = "ABCDEF0999"; Frames(90);
        void Goes(int frames) { for(var i = 0; i < frames; i++) { Frame(); h.Call("throwing.UpdateRpTumble"); } }
        // (what's said of the throw: 1 aimed, 2 on its way out of the hand)
        string Told() { string said = h.Call("propWords.RpState", 0)!.ToString()!; var at = said.IndexOf(";w", StringComparison.Ordinal); return at < 0 ? "" : said.Substring(at + 2, 1); }
        for(var go = 1; go <= 2; go++) {
            throws.RpAimThrow(((Open)ball).It!); Goes(50); Check(Told() == "1", $"throw {go}: aimed, and told as something else", Told()); Check((float)ball.P.Swung <= 0, $"throw {go}: aimed, and the arm's already thrown it", ball.P.Swung);
            throws.RpThrowTo(((Open)ball).It!, Stood + new Vector3(0, 0, 5), 0f, false); Goes(4); Check(Told() == "2", $"throw {go}: not told as thrown", Told());
            Check(Till(3, () => { h.Call("throwing.UpdateRpTumble"); return (bool)ball.P.Placed; }), $"throw {go}: never out of the hand");
            // (caught up with beside you, there's no floor here, and taken up again)
            scene = props.Scene; scene.Put(ball.P.Id, Stood + new Vector3(-.2f, 1, .2f), 0f); Open.Of(h.Get("propDoings")!).RpTakeUp(((Open)ball).It!, 1); Check(ball.P.Side is not null, $"throw {go}: not to be had again", h.Get("propDoings.rpSaid")); Goes(90); 
        }
        Gone(ball); Frames(30);
        // (a pair's, told by an older plugin: thrown, for as long as they aim. One swing, and back)
        var theirs = props.Equip(pal, 1, "rp_basketball", 1f); theirs.Whose.Is("TESTAPAL22", 7); Till(3, () => false);
        Open messages = Open.Of(h.Get("propMessages")!); void Hears(string word) { Headless.Set(((Open)((dynamic)messages).HeardOf(theirs.P.Id)).It!, "tells", Headless.Dll.GetType("GrabbySlappy.PropWords")!.GetMethod("RpReadMore", Headless.Any)!.Invoke(null, [word])); }
        (int Swings, float Most) Sees(double seconds) { var (n, most, was, up) = (0, 0f, (float)theirs.P.Swung, false); Till(seconds, () => { h.Call("throwing.UpdateRpTumble"); var now = (float)theirs.P.Swung; if(now > was && now > 0 && !up) n++; up = now > was; most = MathF.Max(most, now); was = now; return false; }); return (n, most); }
        Hears("w1:0.25:0"); var aims = Sees(1.5); Check((float)theirs.P.Wind > .97f && aims.Swings == 0, "a pair aims: the arm isn't back, or it's thrown", $"{theirs.P.Wind}, {aims}");
        Hears("w2:0.25:0"); var thrown = Sees(4); Check(thrown.Swings == 1 && thrown.Most > .1f, "a pair's throw: not one swing", thrown); Check((float)theirs.P.Swung < .02f, "...and never back from it", theirs.P.Swung);
        Hears("w1:0.5:0"); Sees(.3); Hears("w2:0.5:0"); var again = Sees(1); Check(again.Swings == 1, "their next throw: not one swing", again);
        Gone(theirs); Till(3, () => !AnyLeft());
    }

    // one prop, as it's told of: its number, what it is, where it is (0 and 1 a hand, -1 put down), more
    private static string One(int number, string type, int side, string more = "", float x = 0, float z = 0) { var v = new string[35]; Array.Fill(v, "0"); (v[0], v[1], v[2], v[3], v[6], v[24], v[26]) = (number.ToString(), $"\"{type}\"", side.ToString(), "1", "-1", "1", "-1"); if(side < 0) (v[12], v[13], v[14]) = (FormattableString.Invariant($"{Stood.X + x}"), FormattableString.Invariant($"{Stood.Y}"), FormattableString.Invariant($"{Stood.Z + z}")); return "[" + string.Join(",", v.Take((int)Headless.Dll.GetType("GrabbySlappy.PropWords")!.GetField("RpSentNow", Headless.Any)!.GetRawConstantValue()!)) + $",\"\",\"~{more}\"]"; }
    private static void PairSays(string props) { Headless.Dll.GetType("GrabbySlappy.PropWords")!.GetMethod("ReceiveRpProps", Headless.Any)!.Invoke(null, [remote, System.Text.Json.JsonDocument.Parse("{\"v\":1" + props + "}").RootElement]); h.Call("propWords.UpdateRpPairs"); }
    /// <summary>A pair throws something, and takes something else in that hand. The word that the first one's out of it never comes: with more than eight things about only its number's said. What they have now is in the hand, and there.</summary>
    private static void TwoInAHand() {
        _ = Party; foreach(var how in new[] { "listed", "both", "taken up" }) {
            var about = string.Join(",", Enumerable.Range(0, 7).Select(i => One(20 + i, "rp_beer", -1, "", 1 + i * .3f, 2))); string Rest() => about;
            void For(double seconds, string all) { Till(seconds, () => { PairSays(all); h.Call("throwing.UpdateRpTumble"); return false; }); }
            For(2, $",\"rpp\":[{(how == "taken up" ? One(12, "rp_apple", -1, "", .4f, .5f) + "," : "")}{One(11, "rp_basketball", 1)},{Rest()}]"); var ball = props.Held(pal, 1); Check(ball != null && ball.P.Type == "rp_basketball", how + ": the pair's ball isn't in the hand");
            For(.6, $",\"rpp\":[{(how == "taken up" ? One(12, "rp_apple", -1, "", .4f, .5f) + "," : "")}{One(11, "rp_basketball", 1, "w1:0.25:0")},{Rest()}]"); For(.4, $",\"rpp\":[{(how == "taken up" ? One(12, "rp_apple", -1, "", .4f, .5f) + "," : "")}{One(11, "rp_basketball", 1, "w2:0.25:0")},{Rest()}]");
            // (from here on the ball's as it was last said: thrown, in the hand)
            var after = how == "listed" ? $",\"rpp\":[{One(12, "rp_apple", 1)},{Rest()}],\"rps\":[11]" : $",\"rpp\":[{One(11, "rp_basketball", 1, "w2:0.25:0")},{One(12, "rp_apple", 1)},{Rest()}]"; var made = new HashSet<long>(); var had = 0; var frames = 0;
            For(1.5, after); Till(1.5, () => { PairSays(after); h.Call("throwing.UpdateRpTumble"); frames++; if(props.Held(pal, 1) is { } now && (string)now.P.Type == "rp_apple") { had++; made.Add((long)now.P.Id); } return false; });
            var has = props.Held(pal, 1); if(looks) Console.WriteLine($"     {how}: the apple in the hand in {had} of {frames} frames, made {made.Count} times, shown {has?.Shown}"); Check(had == frames && made.Count == 1, how + ": what they have now isn't in the hand, or anew every frame", $"{had} of {frames}, {made.Count}"); Check(has != null && (bool)has.Shown && (float?)h.Get("propHands").GetType().GetMethod("RpArmWeight", Headless.Any)!.Invoke(h.Get("propHands"), [pal, 1]) > .95f, how + ": the hand isn't up with it");
            For(2, ""); Check(props.Held(pal, 1) == null, how + ": still something in the hand");
        }
        PairSays("");
    }
}
