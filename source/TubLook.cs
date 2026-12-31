using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using SlappyProps;

namespace GrabbySlappy;

/// <summary>How a tub's set (Prop.Pose): a table in the middle, how much foam.</summary>
internal readonly record struct TubLook(bool Table, int Foam) {
    private const int Most = 2;
    private static readonly string[] Names = ["No foam", "Some foam", "Lots of foam"];

    // (1: the table, as it always was. The foam in twos, over that)
    internal static TubLook Of(int pose) => new((pose & 1) != 0, Math.Clamp(pose >> 1, 0, Most));
    internal int Pose => (Table ? 1 : 0) | Foam << 1;

    /// <summary>In the menu of yours.</summary>
    internal static void Menu(GameParts its, RpItem item, nint me) {
        var now = Of(item.P.Pose); var set = now;
        if(TubShape.Of(item.P.Rig).Bench > .1f) {
            var table = now.Table; if(ImGui.Checkbox("Table in the middle", ref table)) set = set with { Table = table };
            for(var i = 0; i <= Most; i++) { if(i > 0) ImGui.SameLine(); if(ImGui.RadioButton(Names[i], now.Foam == i)) set = set with { Foam = i }; }
        }
        if(set != now) Set(its, item, me, set.Pose);
    }
    /// <summary>Set so, and the next one's the same.</summary>
    internal static void Set(GameParts its, RpItem item, nint me, int pose) { if(!its.Owners.RpAdopt(item)) return; its.Props.Scene?.SetPose(me, item.P.Id, pose); (its.Config.RpPoses ??= new())[item.P.Type] = pose; its.Save(); }
}

/// <summary>The foam in a tub: comes up when it's asked for, sinks away again; a bubble goes up out of it now and then.</summary>
internal sealed class TubFoam(GameParts its) {
    private readonly Dictionary<long, float> much = new();

    /// <summary>How much there is: 0 none, 1 some, 2 a lot.</summary>
    internal float Of(RpItem item) => much.GetValueOrDefault(item.P.Id);
    internal void Clear() => much.Clear();

    /// <summary>(The UI, every frame)</summary>
    internal void Step(RpItem item, float dt) {
        var to = (float)TubLook.Of(item.P.Pose).Foam; if(!much.TryGetValue(item.P.Id, out var now)) now = to; if(to <= 0 && now <= 0) { if(much.Count > 0) much.Remove(item.P.Id); return; }
        now = MathF.Abs(to - now) < .004f ? to : now + (to - now) * (1 - MathF.Exp(-dt * (to > now ? .55f : .9f))); much[item.P.Id] = now;
        if(!item.Shown || !item.P.Placed || !CameraPosition(out var eye) || Vector3.Distance(eye, item.P.Grip.At) > 11) return;
        // (small ones off the foam, more while it's coming up; a drop of light on each: the shader's soap)
        if(Random.Shared.NextSingle() > dt * (.9f * now + 5 * MathF.Max(0, to - now))) return; var tub = TubShape.Of(item.P.Rig);
        var way = WaterFx.Some(0, MathF.Tau); var far = tub.Edge * .92f * MathF.Sqrt(Random.Shared.NextSingle()); var on = tub.On(way, far); var r = WaterFx.Some(.007f, .022f) * item.P.Size;
        its.Effects.Puff(new SmokeAir.Puff { At = PropsSeen.On(item, new Vector3(on, item.P.Rig.Wet + .05f)), Go = new(WaterFx.Some(-.05f, .05f), WaterFx.Some(.05f, .16f), WaterFx.Some(-.05f, .05f)), Life = WaterFx.Some(1.6f, 4.5f), From = r, To = r, Thick = 1, Grow = 1, Stretch = 1, Light = 1, Rise = .02f, Drag = .5f, Sway = .10f, Hot = 7, Own = WaterFx.Some(0, 60) });
    }
}
