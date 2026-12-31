namespace GrabbySlappy;

/// <summary>What can be coloured on pools, floats, the sauna, the fire's seats and the table: what each colour's for, some that go together.</summary>
internal static class GardenDyes {
    /// <summary>What its colours are called (as many as it has), and sets of them. Null: nothing to colour on that.</summary>
    internal static (string[] Parts, (string Name, string Dyes)[] Sets)? Words(string type) => type switch {
        "rp_pool_round" or "rp_pool_oval" or "rp_pool_rect" => (["Side", "Rail and posts", "Liner", "Water"], [("Slate", "4a4d52dcd9d0e9f1f22f9fd0"), ("Steel", "cfcdc6e6e4dee9f1f22f9fd0"), ("Stone", "a3988ad8d2c4e9f1f22f9fd0"), ("Lagoon", "8a6a48e8dcc4d8f0e82ac0b0"), ("Pink", "f4d0dcfff6f8fff0f4f07ab8"), ("Night", "1b1c223a3c44c8d4e02a4ad0"), ("Grape", "3a2a4ad8ccecf0e8ff8a4ae0")]),
        "rp_jacuzzi" => (["Wood", "Shell", "Head rests", "Water"], [("Grey", "5a5f66f3f3ef3a3d424fa9ba"), ("Wood", "7a4c2af3f3ef3a3d424fa9ba"), ("Dark", "2a2b305a5e6623252c4a90b8"), ("Party", "26272bf3f3ef3a3d42c65ad8"), ("Rose", "8a5a4af6e6e6b87a88e88aa8")]),
        "rp_plunge" => (["Outside", "Inside", "Hoops", "Water"], [("Oak", "a9743fa9743f8a8d947fc6d8"), ("Dark", "5a3a265a3a262a2b306ab0d0"), ("Birch", "d8b88ad8b88a9aa0a68fd0dc"), ("Blue", "2f5a7ac9a67ac4c8cc7fc6d8")]),
        "rp_ring" => (["Stripes", "Between"], [("Red", "e8434afbfaf5fbfaf5fbfaf5"), ("Blue", "3a8ad8fbfaf5fbfaf5fbfaf5"), ("Pink", "f58ab4fbfaf5fbfaf5fbfaf5"), ("Yellow", "f2c838fbfaf5fbfaf5fbfaf5"), ("Black", "26272bfbfaf5fbfaf5fbfaf5")]),
        "rp_float_donut" => (["Dough", "Icing", "Sprinkles", "More sprinkles"], [("Strawberry", "d99a55f58ab8fff3a87fd8e8"), ("Chocolate", "d99a555a3320fbfaf5f58ab4"), ("Mint", "d99a558fd8bcfbfaf5f2c838"), ("Vanilla", "8a5a34fbf0d8f58ab44fb8c9")]),
        "rp_float_duck" => (["Duck", "Beak", "Eyes"], [("Yellow", "ffd21ff5852a1c1c22fbfaf5"), ("Pink", "f7a0c0f2862a1c1c22fbfaf5"), ("White", "fbfaf5f2a02a1c1c22fbfaf5"), ("Black", "2a2b30e84040fbfaf5fbfaf5")]),
        "rp_float_flamingo" => (["Body", "Beak", "Eyes", "Wings"], [("Pink", "ff7faefbfaf51c1c22ff9cc2"), ("Swan", "fbfaf5f2862a1c1c22fbfaf5"), ("Black swan", "2a2b30e84040fbfaf53a3d42"), ("Coral", "f58a6afbfaf51c1c22f7b08a")]),
        "rp_float_mattress" or "rp_float_lounger" or "rp_float_tray" => (["Colour", "Stripes"], [("Blue", "35a7d8fbfaf5fbfaf5fbfaf5"), ("Orange", "f58a3afbfaf5fbfaf5fbfaf5"), ("Pink", "f58aa8fbfaf5fbfaf5fbfaf5"), ("Turquoise", "2fb5a0fbfaf5fbfaf5fbfaf5"), ("White", "fbfaf54fb8c9fbfaf5fbfaf5"), ("Black", "26272bf2b32afbfaf5fbfaf5")]),
        "rp_float_island" => (["Ring", "Stripes"], [("Turquoise", "fbfaf54fb8c9f58aa8fbfaf5"), ("Pink", "fbfaf5f58aa8f58aa8fbfaf5"), ("Yellow", "fbfaf5f2c838f58aa8fbfaf5"), ("Black", "26272bd9b45af58aa8fbfaf5"), ("Red", "fbfaf5e8434af58aa8fbfaf5")]),
        "rp_sauna" => (["Outside", "Inside", "Benches", "Hoops"], [("Cedar", "a8743ec99a63d9b27c9aa0a6"), ("Dark", "4a3424a87a4cc99a639aa0a6"), ("Pine", "d8b27ae0c090ecd4a88a8d94"), ("Red", "8a2f28c99a63d9b27c2a2b30"), ("Black", "26272ba87a4cc99a63c9a25a")]),
        "rp_log_seat" => (["Wood"], [("Pine", "c79a63c79a63c79a63c79a63"), ("Oak", "a8743ec79a63c79a63c79a63"), ("Birch", "e0ccaac79a63c79a63c79a63"), ("Walnut", "6a4428c79a63c79a63c79a63")]),
        "rp_camp_chair" => (["Cloth", "Arms", "Metal"], [("Red", "c8452f2f31365a5e64fbfaf5"), ("Green", "3f6b4a2f31365a5e64fbfaf5"), ("Blue", "2f5a8a2f31365a5e64fbfaf5"), ("Black", "2a2b301c1d202a2b30fbfaf5"), ("Pink", "f07aa85a5e64c4c8ccfbfaf5")]),
        "rp_sun_lounger" => (["Wood", "Pad", "Pillow", "Metal"], [("Teak", "b98250f4f1ea3f9fb59aa0a6"), ("White", "f1f1eef4f1ea2f4a7ac4c8cc"), ("Dark", "4a3424d8ccb8b0242a9aa0a6"), ("Pink", "e8d0b0fff0f4f07aa8c4c8cc"), ("Black", "26272b3a3d42d9b45a9aa0a6")]),
        "rp_parasol" => (["Pole", "Cloth", "Foot", "Every other"], [("Blue", "b982503f9fb56c7076f4f1ea"), ("Red", "b98250c8402f6c7076f4f1ea"), ("White", "b98250f4f1ea6c7076f4f1ea"), ("Pink", "f1f1eef07aa8c4c8ccfff6f8"), ("Black", "3a3d4226272b2a2b3026272b"), ("Sunny", "b98250f2c02a6c7076f58a3a")]),
        "rp_string_lights" => (["Poles", "Bulbs"], [("Warm", "2f3136ffd5962f31362f3136"), ("White", "2f3136fff4e42f31362f3136"), ("Pink", "2f3136ff9ac82f31362f3136"), ("Blue", "2f31369ac8ff2f31362f3136"), ("Green", "2f3136a8ffb02f31362f3136"), ("Red", "2f3136ff7a6a2f31362f3136")]),
        "rp_dining_table" => (["Wood", "Cushions", "Napkins"], [("Oak", "8a5a34b9433cf6f2eaf6f2ea"), ("Walnut", "4f321f3f6b4af6f2eaf6f2ea"), ("Pine", "c99a632f5a8af6f2eaf6f2ea"), ("White", "eeebe4f0a0b8f6f2eaf6f2ea"), ("Black", "26272bd9b45af6f2eaf6f2ea")]),
        "rp_dining_cloth" => (["Wood", "Cushions", "Napkins", "Tablecloth"], [("White", "8a5a34b9433cf6f2eaf6f2ea"), ("Red", "5a3824e8dcc4f6f2eaa82a2e"), ("Navy", "c99a63e8dcc4d9b45a26365a"), ("Pink", "eeebe4fff6f8f07aa8f6c8d4"), ("Green", "6a4428f6f2eae8dcc43f6b4a"), ("Black", "26272bb0242ad9b45a2a2b30")]),
        "rp_blanket_two" => (["Checks", "Lines", "Inside"], [("Red", "b9433c2b3a52efe6d6efe6d6"), ("Green", "3f6b4a1c2a22efe6d6efe6d6"), ("Blue", "3a5a8aefe6d6dfe6eeefe6d6"), ("Pink", "f0a0b8fff6f8fff0f4efe6d6"), ("Grey", "8a8d943a3d42e6e4deefe6d6"), ("Black", "26272b8a2a2ec9c4bcefe6d6")]),
        _ => null,
    };
}
