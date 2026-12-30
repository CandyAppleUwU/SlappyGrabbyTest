using System;
using System.Collections;
using System.Numerics;
using System.Text.Json;

namespace GrabbySlappy.Tests;

internal static unsafe partial class Program {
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
}
