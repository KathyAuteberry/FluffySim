using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.UwuNative.Midruda.UwuMidrudaScenario;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UwuNative.Midruda;

public sealed class UwuMidrudaAi : IScenarioAi<UwuMidrudaState>
{
    public string Name => "Elemental – Standard";
    public string Group => "Elemental";

    private static readonly Vector2 SouthBait = new(0f, 4.2f);
    private static readonly Vector2 SouthEastStack = new(7.3f, 7.3f);
    private static readonly Vector2 MainTankOnGaruda = new(0f, -2.5f);
    private static readonly Vector2 MainTankBesideGaruda = TankDrag.Hold(Vector2.Zero, float.DegreesToRadians(93f), Geometry.GarudaTankDistance);
    private const float BlockingRadius = 10f;
    private static readonly int[] MainTankOrder = [0, 270, 180];
    private static readonly int[] OffTankOrder = [90, 180, 270];
    private static readonly PartyRole[] NonTanks = [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    private AiManager ai = null!;
    private UwuMidrudaState state = null!;

    public void Run(UwuMidrudaState stateParam, SimWorld world)
    {
        state = stateParam;
        ai = new AiManager(world, BotReaction.Read);
        BaitTheFirstFeatherRainsSouth();
        DodgeIntoTheSouthEastStack();
        TanksInterceptTheirSisters();
        EveryoneToTheCentreAfterWickedWheel();
        SpreadAwayFromTheTornadoesForTheSisterFeatherRains();
    }

    private void BaitTheFirstFeatherRainsSouth() => ai.Move(0f, () => AiMove.ByRole(
        NonTanks.Select(r => (r, SouthBait)).Append((OffTank, SouthBait)).Append((MainTank, MainTankOnGaruda)).ToArray()),
        arrivalTime: FirstScreechAt - 0.3f);

    private void DodgeIntoTheSouthEastStack() => ai.Move(FirstFeatherRainAt - 1.4f, () => AiMove.ByRole(
        NonTanks.Select(r => (r, SouthEastStack)).Append((OffTank, SouthEastStack)).Append((MainTank, MainTankBesideGaruda)).ToArray()),
        jitter: 0.2f, reaction: BotReaction.Prepared);

    private void TanksInterceptTheirSisters()
    {
        ai.Move(SistersLandAt + 0.1f, () => AiMove.ByRole((OffTank, BlockingSpot(FirstSister(OffTankOrder)))), jitter: 0f);
        ai.Move(WickedWheelAt + 0.05f, () => AiMove.ByRole((MainTank, BlockingSpot(FirstSister(MainTankOrder)))), jitter: 0f, sprint: true, reaction: BotReaction.Quick);
    }

    private int FirstSister(int[] order) => order.First(b => b == state.Sisters.Chirada || b == state.Sisters.Suparna);

    private static Vector2 BlockingSpot(int sisterBearing)
    {
        var p = UwuSpawn.Polar(sisterBearing, BlockingRadius);
        return new Vector2(p.X, p.Z);
    }

    private void EveryoneToTheCentreAfterWickedWheel()
    {
        ai.Move(WickedWheelHitAt + 0.1f, () => AiMove.ByRole(NonTanks.Select(r => (r, Vector2.Zero)).ToArray()), jitter: 0.2f, sprint: true, reaction: BotReaction.Quick);
        ai.Move(WickedWheelHitAt + 1.4f, () => AiMove.ByRole((MainTank, Vector2.Zero), (OffTank, Vector2.Zero)), jitter: 0.2f, reaction: BotReaction.Quick);
    }

    private void SpreadAwayFromTheTornadoesForTheSisterFeatherRains() => ai.Move(SecondFeatherRainAt - 1.2f, () => AiMove.ByRole(
        PerRole.All.Zip(SpotsAwayFromTheTornadoes()).ToArray()), jitter: 0f, reaction: BotReaction.Prepared);

    private Vector2[] SpotsAwayFromTheTornadoes()
    {
        var towardsSisters = Towards(state.Sisters.Chirada) + Towards(state.Sisters.Suparna);
        if (towardsSisters.Length() > 0.1f)
        {
            var away = float.RadiansToDegrees(float.Atan2(-towardsSisters.X, towardsSisters.Y));
            return Enumerable.Range(0, 8).Select(i => Around(away + 17f * (i - 3.5f), 4.5f)).ToArray();
        }
        var across = state.Sisters.Chirada + 90f;
        float[] radii = [3.8f, 5.5f, 7.2f, 8.9f];
        return radii.Select(r => Around(across, r)).Concat(radii.Select(r => Around(across + 180f, r))).ToArray();
    }

    private static Vector2 Towards(int bearing) => Around(bearing, 1f);

    private static Vector2 Around(float bearing, float radius)
    {
        var p = UwuSpawn.Polar(bearing, radius);
        return new Vector2(p.X, p.Z);
    }
}
