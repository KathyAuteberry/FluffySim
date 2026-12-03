using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UcobNative.HeavensfallTrio;

public sealed class UcobHeavensfallTrioSettingsWindow
{
    public UcobHeavensfallTrioStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##ucobheavensfalltrio")) return;
        UwuSettings.ChoiceRow("Bosses:", "##ucobheavensfalltriob", Overrides.MiddleBearing, v => Overrides.MiddleBearing = v, UcobNativeSettings.Bearings);
        UwuSettings.ChoiceRow("Middle boss:", "##ucobheavensfalltriom", Overrides.Middle, v => Overrides.Middle = v,
            [(UcobBoss.Nael, "Nael"), (UcobBoss.Bahamut, "Bahamut"), (UcobBoss.Twintania, "Twintania")]);
        UwuSettings.ChoiceRow("Cones:", "##ucobheavensfalltrioc", Overrides.ClockwiseBursts, v => Overrides.ClockwiseBursts = v,
            [(true, "Clockwise"), (false, "Counter-clockwise")]);
        SettingsGrid.End();
    }
}
