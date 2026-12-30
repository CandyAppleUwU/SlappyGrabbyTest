#nullable disable
namespace SlappyProps;

/// <summary>Something that is being done with a prop, as far as a movement of its own has to know: with what, since when, how far on it is.</summary>
internal interface ISceneJob
{
    Prop P {get;}
    Prop T {get;}
    float Hold {get;}
    /// <summary>With the hand that has it alone.</summary>
    bool Quick {get;}
    int Bit {get;set;}
    float From {get;set;}
    float EndAt {get;set;}
    bool Ends {get;set;}
    int Heard {get;set;}
}
