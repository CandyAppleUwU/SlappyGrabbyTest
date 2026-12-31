namespace GrabbySlappy;

/// <summary>Somebody with a marshmallow over a fire: at which, since when, since when they eat it (0: they don't). When: tenths of a second into the day, so it's said once and stays true.</summary>
internal readonly record struct RoastSaid(string Key, int Since, int Eats) {
    private const int Day = 864000;
    /// <summary>That moment, as it's told.</summary>
    internal static int Told(double at) => 1 + (int)((long)(at * 10) % Day);
    /// <summary>How long ago that was (seconds). A clock that's off: it's only just begun.</summary>
    internal static float Ago(int told, double now, float most) { var ago = ((Told(now) - told) % Day + Day) % Day / 10f; return ago <= most ? ago : 0; }
}
