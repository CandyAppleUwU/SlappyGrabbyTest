using System;

namespace GrabbySlappy;

/// <summary>What can be coloured on the party pack's things, and on the cups and cans there were: what each colour's for, some that go together.</summary>
internal static class PartyDyes {
    /// <summary>What its colours are called (as many as it has), and sets of them. Null: nothing to colour on that.</summary>
    internal static (string[] Parts, (string Name, string Dyes)[] Sets)? Words(string type) => type switch {
        "rp_ladle" or "rp_fork" or "rp_soupspoon" => (["Metal"], [("Steel", "c4c8ccc4c8ccc4c8ccc4c8cc"), ("Gold", "d9b45ac4c8ccc4c8ccc4c8cc"), ("Rose gold", "d99a8ac4c8ccc4c8ccc4c8cc"), ("Black", "2a2b30c4c8ccc4c8ccc4c8cc"), ("Copper", "b8703ec4c8ccc4c8ccc4c8cc")]),
        "rp_spatula" => (["Metal", "Handle"], [("Steel", "c4c8cc3a2618c4c8cc3a2618"), ("Red", "c9ccd0b0242ac4c8cc3a2618"), ("Black", "2a2b302a2b30c4c8cc3a2618"), ("Gold", "d9b45a4a3020c4c8cc3a2618"), ("Pink", "c9ccd0f0a0b8c4c8cc3a2618")]),
        "rp_chopsticks" => (["Sticks", "Ends", "Rings"], [("Bamboo", "d9b07aa32626e7c14bd9b07a"), ("Black", "26272bb0242ad9b45ad9b07a"), ("Red", "b0242a2a1a18e7c14bd9b07a"), ("Jade", "8fc4a43f6b4ae7c14bd9b07a"), ("Pink", "f4b6ccd0406afff3f8d9b07a")]),
        "rp_stein" => (["Glass", "Handle"], [("Clear", "c4d2d0a9bcb9c4d2d0a9bcb9"), ("Green", "7fae8c5f9470c4d2d0a9bcb9"), ("Blue", "8fb4d86a93bfc4d2d0a9bcb9"), ("Pink", "eab6c8d48aa4c4d2d0a9bcb9"), ("Amber", "d9a860b8803ac4d2d0a9bcb9")]),
        "rp_tankard" => (["Metal", "Bands", "Handle"], [("Pewter", "b9bcc0c9ccd0b9bcc0b9bcc0"), ("Brass", "c9a25a8a6428c9a25ab9bcc0"), ("Black iron", "3b3d426a6d74383940b9bcc0"), ("Copper", "b8703e7a4322b8703eb9bcc0")]),
        "rp_woodmug" => (["Wood", "Hoops", "Handle"], [("Oak", "9c63356d6a688a52299c6335"), ("Dark oak", "5a3a263a3c405a3a269c6335"), ("Cherry", "7c33224a4c527c33229c6335"), ("Birch", "d8b88a55585ed8b88a9c6335"), ("Gold hoops", "8a5229d9b45a6e3f1e9c6335")]),
        "rp_pot" => (["Pot", "Rim", "Grip", "Handle"], [("Red", "b3262b23262b8a5229aeb2b6"), ("Black", "26272b55585e8a52298a8d94"), ("Copper", "b8703ed9a0704a3020c9a25a"), ("Mint", "a9dcc92f6b4a8a5229aeb2b6"), ("Steel", "a8adb4c4c8cc2a2b30aeb2b6")]),
        "rp_bowl" => (["Bowl", "Rim"], [("White", "f3f1ea3f6f9ef3f1eaf3f1ea"), ("Red", "b0242af3e6c8f3f1eaf3f1ea"), ("Black", "26272bb0242af3f1eaf3f1ea"), ("Mint", "a9dcc9f3f1eaf3f1eaf3f1ea"), ("Blue", "2f4a7af3f1eaf3f1eaf3f1ea"), ("Pink", "f4b6ccfff3f8f3f1eaf3f1ea")]),
        "rp_plate" => (["Plate", "Rim"], [("White", "f6f5f1d9b25af6f5f1d9b25a"), ("Black", "26272bd9b45af6f5f1d9b25a"), ("Pink", "f4b6ccfff3f8f6f5f1d9b25a"), ("Blue", "f3f1ea2f66b0f6f5f1d9b25a"), ("Mint", "a9dcc9f3f1eaf6f5f1d9b25a")]),
        "rp_tray_round" => (["Tray", "Rim"], [("Silver", "d3d7dbd3d7dbd3d7dbd3d7db"), ("Gold", "d9b45ae8cd86d3d7dbd3d7db"), ("Black", "2a2b3055585ed3d7dbd3d7db"), ("Rose gold", "e0a898f0c8bcd3d7dbd3d7db"), ("Copper", "b8703ed9a070d3d7dbd3d7db")]),
        "rp_tray_wood" => (["Tray", "Rim", "Handles"], [("Oak", "8f5a2e6e3f1ed2a24a8f5a2e"), ("Walnut", "5a38243a2418c9a25a8f5a2e"), ("White", "f3f1eae2ded2b98a5a8f5a2e"), ("Black", "2a2b301b1c20d9b45a8f5a2e"), ("Pine", "d8b27ab98a4e55585e8f5a2e")]),
        "rp_tomato" => (["Skin", "Inside", "Leaves"], [("Red", "c81e14e8892a3f7a24c81e14"), ("Yellow", "f2c01ef4d86a3f7a24c81e14"), ("Green", "7fae2cc8d86a3f7a24c81e14"), ("Dark", "4a141ea83a3a3a5a24c81e14"), ("Pink", "f27ab0ffc8dc4f9a2cc81e14")]),
        "rp_carrot" => (["Carrot", "Greens"], [("Orange", "ee7b1a4f9a2cee7b1aee7b1a"), ("Purple", "6a2a6e4f9a2cee7b1aee7b1a"), ("Yellow", "f2c8384f9a2cee7b1aee7b1a"), ("White", "f0e8d05fa83aee7b1aee7b1a"), ("Red", "b8301e3f7a24ee7b1aee7b1a")]),
        "rp_banana" => (["Peel", "Inside", "Spots"], [("Yellow", "f4c61cf7ecc45a3a1cf4c61c"), ("Green", "9cc23cf3efd04a5a20f4c61c"), ("Very ripe", "d9a01ef4e4b02e1c0ef4c61c"), ("Red", "a83a2af7e0c43a1a14f4c61c"), ("Pink", "f27ab0ffeef68a2f5af4c61c"), ("Blue", "4a8ae0f3f6ff20304af4c61c")]),
        "rp_cake_choc" or "rp_cake_berry" or "rp_cake_lemon" => (["Cake", "Cream", "Icing", "Plate"], [("Strawberry", "f0c8a0fff3f0f08aa4f4f1ea"), ("Matcha", "8fae5af6f3e0a8c878f4f1ea"), ("Blueberry", "e8d8a8f1effa6a68b8f4f1ea"), ("Red velvet", "a4242cfbf4eafbf4eaf4f1ea"), ("Midnight", "2a1c1af4f1ea2a2b3026272b")]),
        "rp_nuggets" => (["Box", "Print", "Inside"], [("Red", "d8342bfff3dcf3e6cfd8342b"), ("Blue", "2f66b0fffffff4f1ead8342b"), ("Yellow", "f2c01eb0242afff3dcd8342b"), ("Pink", "f0a0b8fffffffff3f8d8342b"), ("Black", "1c1c20f2b32a55585ed8342b")]),
        "rp_noodles" => (["Cup", "Print", "Stripes", "Lid"], [("Red", "c8281efff1d6f2b32ad9dadd"), ("Green", "1f6b4afff1d6f2d04ad9dadd"), ("Purple", "4b3f9af6d24af08ab4d9dadd"), ("Black", "1c1c20e84a2af2b32a8a8d94"), ("Blue", "2458b0f4f1eaf2b32ad9dadd")]),
        "rp_bike" => (["Frame", "Trim", "Leather", "Metal"], [("Red", "8e1f2423252a6e4424c6cace"), ("Black", "1b1c208e1f242a2320a8adb4"), ("Mint", "8fd3bcf4f1ea8a5a34d5d8de"), ("Pink", "f2a6bdf4f1eab98a6ad5d8de"), ("Navy", "22365ec9a25a5a3824c9a25a"), ("Lime", "a6d23a23252c23252cc9cdd4")]),
        "rp_skateboard" => (["Deck", "Print", "Wheels", "Trucks"], [("Blue", "2f6fd0ffd23ff4f1eab9bdc2"), ("Pink", "f07aa8fff3f8fff3f8c9cdd4"), ("Black", "1b1c20e8402a2c2d32c9cdd4"), ("Purple", "6a3fb890e84af4f1ea55585e"), ("Wood", "c99a64533322f4f1eab9bdc2")]),
        "rp_scooter" => (["Body", "Stem", "Grips", "Metal"], [("Teal", "23262b39c6b42a2c30b9bdc2"), ("Pink", "2a2b30f07aa82a2b30c9cdd4"), ("White", "f1f1eef1f1ee2a2b30c9cdd4"), ("Lime", "23252ca6d23a23252c8a8d94"), ("Red", "1b1c20c4282e1b1c20a8adb4")]),
        "rp_grill" => (["Lid", "Wood", "Metal"], [("Red", "b3262b8f5a2e9ea3a8b3262b"), ("Black", "2a2b306a44288a8d94b3262b"), ("Green", "2f6b4a8f5a2ea8adb4b3262b"), ("Steel", "c4c8cc55585ec4c8ccb3262b"), ("Blue", "2f66b0b98a5aa8adb4b3262b"), ("Pink", "f07aa8f4e6d8c9cdd4b3262b")]),
        "rp_chair" => (["Plastic"], [("White", "f1f1eef1f1eef1f1eef1f1ee"), ("Green", "2f7a4af1f1eef1f1eef1f1ee"), ("Red", "c2342cf1f1eef1f1eef1f1ee"), ("Blue", "2f66b0f1f1eef1f1eef1f1ee"), ("Pink", "f2a6bdf1f1eef1f1eef1f1ee"), ("Black", "2a2b30f1f1eef1f1eef1f1ee"), ("Yellow", "f2c838f1f1eef1f1eef1f1ee")]),
        "rp_hottub" => (["Wood", "Shell", "Head rests", "Water"], [("Wood", "7a4c2af3f3ef3a3d424fa9ba"), ("Dark", "3a2a225a5e6623252c4a90b8"), ("Party", "26272bf3f3ef3a3d42c65ad8"), ("Green", "7a4c2af3f3ef3a3d425ab89a"), ("Rose", "8a5a4af6e6e6b87a88e88aa8")]),
        "rp_laptop" => (["Case", "Logo", "Screen", "Letters"], [("Grey", "9da2a8f266a66f8fc9e8f0ff"), ("Pink", "f2b6c8fff3f8d86aa8fff3f8"), ("Black", "1f20245aff8a2f7a4ad8ffe4"), ("Gold", "e0c8a0fff3dc6a5a8af4f6fa"), ("White", "f1f1ee9da2a86f8fc9e8f0ff")]),
        "rp_phone" => (["Case", "Cards", "Page", "Letters"], [("Pink", "f0b8d026324a121826f4f6fa"), ("Black", "1b1c2026324a121826f4f6fa"), ("White", "f1f1eee6e9f0fafbfd22262e"), ("Mint", "a9dcc91f4038101c1ae6fff4"), ("Purple", "8a6ad83a2a60181026f4e8ff"), ("Red", "b0242a4a1a201a0e10ffe4d8")]),
        "rp_flipphone" => (["Shell", "Keys", "Ring and charm", "Screen"], [("Pink", "f27fb4f6f2ee6a2c55bfe9ff"), ("Silver", "c4c8ccf4f6fa2a4a7acfe6ff"), ("Black", "1b1c208a8d94b0242a8ad8ff"), ("Red", "b0242af4e0d83a1414ffcf8a"), ("Blue", "5a8ad8f4f6fa1f2f5ad8ffe8")]),
        "rp_handcuffs" => (["Metal", "Inside"], [("Steel", "cfd3d823242acfd3d823242a"), ("Pink", "f07aa8fff3f8cfd3d823242a"), ("Black", "2a2b3055585ecfd3d823242a"), ("Gold", "d9b45a4a3020cfd3d823242a"), ("Red", "b0242a23242acfd3d823242a")]),
        "rp_rose" => (["Petals", "Inner petals", "Stem and leaves"], [("Red", "c4122a6e07164b8a34c4122a"), ("Pink", "f08ab4d85a8a4b8a34c4122a"), ("White", "f6f1e8e8dcc84b8a34c4122a"), ("Yellow", "f2c838e09a1e4b8a34c4122a"), ("Black", "2a141c1a0a102a3a24c4122a"), ("Blue", "3a5ad8243a9a4b8a34c4122a")]),
        "rp_candle" => (["Wax", "Holder"], [("White", "f4ecd8c99a3cf4ecd8c99a3c"), ("Red", "b0242ac9a25af4ecd8c99a3c"), ("Black", "2a2b308a8d94f4ecd8c99a3c"), ("Pink", "f4b6ccd5d8def4ecd8c99a3c"), ("Blue", "3a5a9ac4c8ccf4ecd8c99a3c")]),
        "rp_candles" => (["Wax", "Plate", "Petals"], [("White", "f4ecd8c99a3cb3101ff4ecd8"), ("Red", "b0242ac9a25af4ecd8f4ecd8"), ("Black", "2a2b3055585e8a1a2af4ecd8"), ("Pink", "f4b6ccd5d8def07aa8f4ecd8"), ("Blue", "8fb4e0c4c8ccf4f6faf4ecd8")]),
        "rp_partyballoon" or "rp_heartballoon" => (["Balloon", "String"], [("Red", "d8202af4f1eae0263cf4f1ea"), ("Pink", "f27ab0f4f1eae0263cf4f1ea"), ("Gold", "e0b040f4f1eae0263cf4f1ea"), ("Blue", "3a7ae0f4f1eae0263cf4f1ea"), ("Purple", "8a4ad8f4f1eae0263cf4f1ea"), ("Silver", "c9cdd48a8d94e0263cf4f1ea")]),
        "rp_snowball" => (["Snow", "Shadows"], [("White", "f7fbffc9dcf0f7fbffc9dcf0"), ("Ice", "cfe8ff8fc0eaf7fbffc9dcf0"), ("Pink", "ffd6e6f0a0c0f7fbffc9dcf0")]),
        "rp_tennisball" => (["Felt", "Seam"], [("Yellow", "c9e83af4f4eec9e83af4f4ee"), ("Pink", "f27ab0f4f4eec9e83af4f4ee"), ("Blue", "4aa0f0f4f4eec9e83af4f4ee"), ("Orange", "f0802af4f4eec9e83af4f4ee")]),
        "rp_greenscreen" => (["Screen", "Frame"], [("Green", "00b83fb4b8bc00b83fb4b8bc"), ("Blue", "1a48e0b4b8bc00b83fb4b8bc"), ("Magenta", "e018b8b4b8bc00b83fb4b8bc"), ("Black", "0a0a0c2a2b3000b83fb4b8bc"), ("White", "fafafab4b8bc00b83fb4b8bc"), ("Grey", "8084882a2b3000b83fb4b8bc")]),
        "rp_mug" or "rp_cup" or "rp_espresso" or "rp_teacup" => (["Cup"], cups),
        "rp_teapot" => (["Pot", "Lid"], cups),
        "rp_togo" => (["Cup", "Lid", "Sleeve"], paper),
        "rp_can_cola" or "rp_can_citrus" or "rp_can_energy" => (["Can", "Print", "Stripe", "Tab"], cans),
        _ => null,
    };
    private static readonly (string Name, string Dyes)[]
        cups = [("White", "f4f3eff4f3eff4f3eff4f3ef"), ("Pink", "f4b6ccf4b6ccf4b6ccf4b6cc"), ("Mint", "a9dcc9a9dcc9a9dcc9a9dcc9"), ("Sky", "8fbfea8fbfea8fbfea8fbfea"), ("Black", "26272b26272b26272b26272b"), ("Red", "b0242ab0242ab0242ab0242a"), ("Butter", "f6e2a0f6e2a0f6e2a0f6e2a0"), ("Lilac", "bfaee6bfaee6bfaee6bfaee6")],
        paper = [("White", "f5f4f0f7f6f3f4f3eff5f4f0"), ("Brown sleeve", "f5f4f02a2320b98a5af5f4f0"), ("Pink", "f4b6ccfff3f8f08ab4f5f4f0"), ("Black", "26272b26272bb98a5af5f4f0"), ("Green", "f5f4f0f7f6f32f6b4af5f4f0")],
        cans = [("Red", "c4242cf4f1eaf4f1ead7d9dc"), ("Blue", "2458b0f4f1ea8fbfead7d9dc"), ("Green", "2f8a4af4f1eab6e03ad7d9dc"), ("Pink", "f27ab0fff3f8d0406ad7d9dc"), ("Black", "1b1c2090e84a90e84a90e84a"), ("Purple", "6a3fb8f6d24af6d24ad7d9dc")];
}
