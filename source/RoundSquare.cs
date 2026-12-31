using System;

namespace SlappyProps;

/// <summary>A square with round sides (a jacuzzi): how much further out it goes that way than straight ahead.</summary>
public static class RoundSquare {
    /// <param name="square">How sharp its corners are. 0: it's round.</param>
    public static float Far(float way, float square) { if(square <= 0) return 1; var (sin, cos) = MathF.SinCos(way); return MathF.Pow(MathF.Pow(MathF.Abs(cos), square) + MathF.Pow(MathF.Abs(sin), square), -1 / square); }
}
