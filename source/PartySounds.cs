using System;

namespace GrabbySlappy;

/// <summary>What the party props have to be heard: eaten with something, ladled, peeled, a phone snapped shut.</summary>
internal static class PartySounds {
    internal static (string Name, float Loud, float Far)? Of(string what, string of, Random chance) => what switch {
        "fork" => ("rp_fork", .16f, 6), "scoop" => ("rp_scoop", .18f, 6.5f), "noodles" => ("rp_noodles", .14f, 6), "ladle" => ("rp_ladle", .22f, 7),
        "slurp" => ("rp_slurp", .20f, 6.5f), "munch" => ("rp_munch", .12f, 5), "peel" => ("rp_peel", .16f, 6), "flip" => ("rp_flip", .15f, 6), "flap" => ("rp_flap", .17f, 6.5f),
        "bite" => of switch { "rp_carrot" => ("rp_bite_apple", .15f, 6), "rp_nugget" => ($"rp_bite_crunchy_{chance.Next(1, 12)}", .07f, 5), "rp_banana" or "rp_tomato" => ("rp_munch", .10f, 5), _ => null },
        _ => null,
    };
}
