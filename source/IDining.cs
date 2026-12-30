using SlappyProps;

namespace GrabbySlappy;

/// <summary>What takes both hands, as those who only ask for it know it: Dining does it.</summary>
internal interface IDining {
    /// <summary>Eaten, with the fork or the spoon there is, or one lent for it.</summary>
    void Dine(RpItem held);
    /// <summary>A bowl filled out of a pot.</summary>
    void Ladle(RpItem held);
    /// <summary>One lent to work at something that stands there.</summary>
    void WithTool(nint me, RpItem on, string tool, Use use);
}
