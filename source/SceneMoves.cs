#nullable disable
using System.Collections.Generic;
using static SlappyProps.SceneSays;

namespace SlappyProps;

/// <summary>The movements that have a class of their own: which of them something is, and what moves on it.</summary>
internal sealed class SceneMoves(ISceneHands scene,Dictionary<long,Prop> items,Dictionary<long,ActorPose> actors,List<Heard> heard,List<FaceCue> faces,Dictionary<(long,Hand),CapHand> caps,List<Reaching> reaches)
{
    readonly ScenePeels peels=new(scene,caps);
    readonly ScenePhones phones=new(scene,faces,caps);
    /// <summary>What is eaten off, filled and turned with something.</summary>
    internal SceneDishes Dishes {get;}=new(scene,items,actors,heard,faces,caps,reaches);

    /// <summary>One of them, that far on. Null: it goes on; "complete", or why it ended.</summary>
    internal string Run(Use of,ISceneJob j,ActorPose a,float age)=>of switch
    {
        Use.Scroll=>phones.RunScroll(j,a,age),Use.Call=>phones.RunCall(j,a,age),
        Use.Flip=>Dishes.RunFlip(j,a,age),Use.Dine=>Dishes.RunDine(j,a,age),Use.Ladle=>Dishes.RunLadle(j,a,age),
        _=>peels.RunPeel(j,a,age),
    };
    internal void Sample(Prop p)
    {
        switch(p.Rig.Kind){case "dish":Dishes.SampleDish(p);break;case "cutlery":Dishes.SampleCutlery(p);break;case "phone":phones.SamplePhone(p);break;}
    }
}
