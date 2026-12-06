using System;
using AnoMech.Core.Game;

namespace AnoMech.Scenarios.FruNative.Apocalypse;

public sealed class FruApocalypseElementalAi : FruApocalypseAi
{
    public override string Name => "Elemental – Evansith (permaswap)";
    public override string Group => "Elemental";
    protected override ApocalypseManaAssignments Assignments(FruApocalypseState state) => new EvansithAssignments(state);

    // Supports start west and DPS east; each half takes the safe spot on its side, the west half north on a tie.
    private sealed class EvansithAssignments(FruApocalypseState state) : ApocalypseManaAssignments(state)
    {
        protected override float HomeRotation => -3f * MathF.PI / 8f;
        protected override float Safe
        {
            get
            {
                var octant = ((int)MathF.Round(ManaSafe / (MathF.PI / 4)) % 8 + 8) % 8;
                return octant is 5 or 6 or 7 or 0 ? ManaSafe : ManaSafe + MathF.PI;
            }
        }
    }
}
