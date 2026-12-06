namespace GrabbySlappy;

// Keys that do what a command does: the carry key (/slappy carry - your target picked up, or put down) and the leash
// key (/slappy leash - the leash menu). Once per press.
public sealed partial class Plugin {
    private bool carryKeyWas, leashKeyWas, hugKeyWas;

    private void UpdateCommandKeys() {
        var carry = config.CarryKey != 0 && CapturingKey == 0 && ComboDown(config.CarryKey);
        var leash = config.LeashKey != 0 && CapturingKey == 0 && ComboDown(config.LeashKey);
        var carryPressed = carry && !carryKeyWas;
        var leashPressed = leash && !leashKeyWas;
        var hug = config.HugKey != 0 && CapturingKey == 0 && ComboDown(config.HugKey);
        var hugPressed = hug && !hugKeyWas;
        hugKeyWas = hug;
        carryKeyWas = carry;
        leashKeyWas = leash;
        if(!config.Enabled || Objects.LocalPlayer == null) return;
        if(carryPressed) CarryCommand();
        if(leashPressed) LeashCommand(null);
        if(hugPressed) HugCommand();
    }
}
