using System;
using System.Globalization;

namespace GrabbySlappy;

/// <summary>What pairs are told of somebody who sits: on what, on which place of it, how. (An older one reads the first three, and has them down on that place)</summary>
internal readonly record struct SeatSaid(string Key, int Seat, bool Arms, SeatWay Way = SeatWay.In, SeatNudge By = default, bool Free = false) {
    // (centimetres, degrees)
    internal string Say() {
        var more = Way == SeatWay.In && !By.Any && !Free ? string.Empty : string.Create(CultureInfo.InvariantCulture, $",{(int)Way},{By.Left * 100:0},{By.Up * 100:0},{By.Ahead * 100:0},{By.Turn * 180 / MathF.PI:0}{(Free ? ",1" : "")}");
        return $",\"seat\":[\"{Key}\",{Seat},{(Arms ? 1 : 0)}{more}]";
    }
}
