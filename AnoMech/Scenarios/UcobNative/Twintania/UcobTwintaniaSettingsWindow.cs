using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UcobNative.Twintania;

public sealed class UcobTwintaniaSettingsWindow
{
    private static readonly (PartyRole, string)[] Dps = UcobNativeSettings.Named(UcobTwintaniaState.Dps);
    private static readonly (PartyRole, string)[] NonTanks = UcobNativeSettings.Named(UcobTwintaniaState.NonTanks);

    public UcobTwintaniaStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##ucobtwintania")) return;
        SettingsGrid.ChoiceRow("First Fireball:", "##ucobtwinfb1", Overrides.FirstFireball, v => Overrides.FirstFireball = v, NonTanks);
        SettingsGrid.ChoiceRow("First Hatch:", "##ucobtwinh1", Overrides.FirstHatch, v => Overrides.FirstHatch = v, Dps);
        SettingsGrid.ChoiceRow("Second Hatch:", "##ucobtwinh2", Overrides.SecondHatch, v => Overrides.SecondHatch = v, Dps);
        SettingsGrid.ChoiceRow("Second push:", "##ucobtwinpush", Overrides.SecondPush, v => Overrides.SecondPush = v,
            [(UcobSecondPush.BeforeTheHatch, "before the second Hatch"), (UcobSecondPush.BeforeTheTwister, "before the second Twister"), (UcobSecondPush.AfterTheTwister, "after the second Twister")]);
        SettingsGrid.ChoiceRow("Second Fireball:", "##ucobtwinfb2", Overrides.SecondFireball, v => Overrides.SecondFireball = v, NonTanks);
        SettingsGrid.ChoiceRow("Random Liquid Hell:", "##ucobtwinlh", Overrides.RandomLiquidHell, v => Overrides.RandomLiquidHell = v, NonTanks);
        SettingsGrid.End();
    }
}
