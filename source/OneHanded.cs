using System;

namespace SlappyProps;

/// <summary>What a hand does all by itself. Two of those go on at once, one in each hand: a ball bounced, and a drink had meanwhile. Not two that want the same lips.</summary>
internal static class OneHanded
{
    static bool Aside(Use use)=>use is Use.Dribble or Use.Juggle or Use.Fan or Use.Wave or Use.Curl or Use.Press or Use.Scroll or Use.Shake or Use.Present or Use.Film or Use.Photo or Use.Flick or Use.Tap or Use.ShakeOut or Use.PutDown or Use.RestOn or Use.Toss;
    static bool AtLips(Use use)=>use is Use.Sip or Use.Finish or Use.Puff or Use.Bite or Use.Eat or Use.Smell or Use.Taste or Use.Talk or Use.Call;
    /// <param name="with">...and something else with it, in the other hand or standing there: that takes both.</param>
    internal static bool Together(Use use,Prop p,bool with,Use other,Prop q,bool withToo)=>
        !with&&!withToo&&p.Side is {} one&&q.Side is {} two&&one!=two&&!p.Mouth&&!q.Mouth&&(Aside(use)&&(Aside(other)||AtLips(other))||AtLips(use)&&Aside(other));
}
