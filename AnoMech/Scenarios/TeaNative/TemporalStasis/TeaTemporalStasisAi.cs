namespace AnoMech.Scenarios.TeaNative.TemporalStasis;

public sealed class TeaTemporalStasisAi : TeaTemporalStasisFixedSidesAi
{
    public override string Name => "Mana – Fixed positions";
    public override string Group => "Mana";

    protected override float HouseArrestSide => 1f;
}
