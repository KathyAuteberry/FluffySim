using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.TeaNative.TeaConstants;
using static AnoMech.Core.Game.Planar;

namespace AnoMech.Scenarios.TeaNative.BjCc;

public abstract class TeaBjCcPartyAi : IScenarioAi<TeaBjCcState>
{
    public abstract string Name { get; }
    public abstract string Group { get; }

    protected abstract IReadOnlyList<PartyRole> FinalSupportLine { get; }
    protected abstract (float From, float Until, Vector2 Spot)[] SettlingTornadoes { get; }
    protected abstract Vector2 LineupSide { get; }

    protected abstract void PlanTheFight();
    protected abstract Vector2 ClockSpot(PartyRole role);
    protected abstract float EdgeBearing(int axis, PartyRole role);
    protected abstract Vector2 SlotFromGaol(int index);

    private const float EdgeRadius = 17.5f;
    private const float ClearOfDash = 7.5f;
    private const float EdgeGap = 3f;
    private const float Clearance = 1.9f;
    private const float PuddleMargin = 1f;
    private const float Touching = 1f;
    protected const float RobotReach = 1f;
    private const float LineupStaging = 3.4f;
    protected const float ArenaEdge = 18.8f;
    protected const float TornadoClearance = 11f;
    protected static readonly PartyRole[] Dps = [MeleeDpsA, PhysRangedDps, MeleeDpsB, CasterDps];
    protected static readonly PartyRole[] Supports = [MainTank, OffTank, RegenHealer, ShieldHealer];
    protected TeaBjCcState state = null!;
    protected SimWorld world = null!;
    protected AiManager ai = null!;
    private readonly Dictionary<PartyRole, Vector2> edgeSpots = [];
    private readonly Dictionary<PartyRole, int> walks = [];
    private readonly Dictionary<PartyRole, int> orders = [];
    private readonly Dictionary<PartyRole, Plan> plans = [];
    private readonly Dictionary<PartyRole, (PartyRole Partner, float Until)> passContacts = [];
    private readonly Dictionary<PartyRole, ObstacleField> personalObstacles = [];
    private const float MaxWait = 2.5f;
    private const float Cell = 0.5f;
    private static readonly int Cells = (int)(2f * ArenaEdge / Cell) + 1;

    public void Run(TeaBjCcState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        ai = new AiManager(world);
        edgeSpots.Clear();
        walks.Clear();
        orders.Clear();
        plans.Clear();
        passContacts.Clear();
        personalObstacles.Clear();
        foreach (var role in PerRole.All) Member(role)?.SetMovementObstacles(null);
        PlanTheFight();
    }

    protected void MitigateHiddenMine(float at, PartyRole tank)
    {
        ai.UseAction(at, tank, 7531);
        ai.UseAction(at + 0.1f, tank, job => (JobId)job switch
        {
            JobId.Paladin or JobId.Gladiator => 17u,
            JobId.Warrior or JobId.Marauder => 44u,
            JobId.DarkKnight => 3636u,
            JobId.Gunbreaker => 16148u,
            _ => 0u,
        });
    }

    protected void MitigateDoubleRocketPunch(float at)
    {
        foreach (var tank in new[] { MainTank, OffTank })
            ai.UseAction(at, tank, job => (JobId)job switch
            {
                JobId.Paladin or JobId.Gladiator => 3542u,
                JobId.Warrior or JobId.Marauder => 3551u,
                JobId.DarkKnight => 7393u,
                JobId.Gunbreaker => 16161u,
                _ => 0u,
            });
    }

    protected static PartyRole PartnerOf(PartyRole dps) => TeaManaP2Assignments.FirstPairSupport(dps);

    protected static PartyRole OtherHealer(PartyRole healer) => healer == RegenHealer ? ShieldHealer : RegenHealer;

    protected IAiMove TakeClockSpots() => AiMove.ByRole(PerRole.All.Select(r => (r, ClockSpot(r))).ToArray());

    protected Vector2 LureSpot(SimEnemy? boss, PartyRole tank, Vector2 bossTo)
    {
        if (boss is null || Member(tank) is not { } member) return ClockSpot(tank);
        var away = bossTo - Flat(boss.Position);
        return away.LengthSquared() < 0.01f
            ? ClockSpot(tank)
            : bossTo + Vector2.Normalize(away) * (boss.HitboxRadius + member.HitboxRadius + RobotReach);
    }

    protected void PickEdgeSpots()
    {
        edgeSpots.Clear();
        var axis = ChakramAxisSeen();
        var dashes = state.Objects.Chakrams.Where(c => c.IsActive).Select(c => (From: Flat(c.Position), Along: Forward(c.Rotation))).ToList();
        var taken = new List<Vector2>();
        foreach (var role in PerRole.All)
        {
            var spot = EdgeSpotClearOfDashes(EdgeBearing(axis, role), dashes, taken);
            edgeSpots[role] = spot;
            taken.Add(spot);
        }
    }

    protected void KeepEdgeSpotsInOrder()
    {
        var axis = ChakramAxisSeen();
        var roles = PerRole.All.OrderBy(r => EdgeBearing(axis, r)).ToArray();
        var spots = edgeSpots.Values.OrderBy(s => (float.RadiansToDegrees(MathF.Atan2(s.X, -s.Y)) + 360f) % 360f).ToArray();
        var shift = Enumerable.Range(0, roles.Length)
            .MinBy(k => roles.Select((r, i) => Vector2.Distance(Geometry.Polar(EdgeBearing(axis, r), EdgeRadius), spots[(i + k) % spots.Length])).Sum());
        for (var i = 0; i < roles.Length; i++) edgeSpots[roles[i]] = spots[(i + shift) % spots.Length];
    }

    private int ChakramAxisSeen()
    {
        if (state.Objects.Chakrams.FirstOrDefault(c => c.IsActive) is not { } chakram) return state.ChakramAxis;
        var at = Flat(chakram.Position);
        var bearing = (float.RadiansToDegrees(MathF.Atan2(at.X, -at.Y)) % 180f + 180f) % 180f;
        return (int)MathF.Round(bearing / 45f) % 4;
    }

    private static Vector2 EdgeSpotClearOfDashes(float bearing, List<(Vector2 From, Vector2 Along)> dashes, List<Vector2> taken)
    {
        for (var step = 0; step <= 40; step++)
        {
            var offset = (step + 1) / 2 * 2f * (step % 2 == 0 ? 1f : -1f);
            var spot = Geometry.Polar(bearing + offset, EdgeRadius);
            if (dashes.All(d => MathF.Abs(Cross(d.Along, spot - d.From)) >= ClearOfDash) && taken.All(t => Vector2.Distance(t, spot) >= EdgeGap))
                return spot;
        }
        return Geometry.Polar(bearing, EdgeRadius);
    }

    protected void RunToEdgeSpots()
    {
        foreach (var role in PerRole.All)
            Go(role, edgeSpots.TryGetValue(role, out var spot) ? spot : ClockSpot(role));
    }

    protected void ReturnToClockSpots()
    {
        foreach (var role in PerRole.All.OrderBy(r => Vector2.Distance(At(r), ClockSpot(r))))
            Go(role, ClockSpot(role));
    }

    protected bool PairHasPassed(PartyRole dps)
        => NisiOf(dps) is { } letter && NisiOf(PartnerOf(dps)) == letter;

    protected PartyRole? PassThreePartner(PartyRole dps)
    {
        if (state.NisiOnDps)
            return NisiOf(dps) is { } held ? Supports.Where(s => JudgmentOf(s) == held).Cast<PartyRole?>().FirstOrDefault() : null;
        return JudgmentOf(dps) is { } own ? Supports.Where(s => NisiOf(s) == own).Cast<PartyRole?>().FirstOrDefault() : null;
    }

    protected Vector2 SideOf(PartyRole support, float side) => At(support) + new Vector2(side, 0f);

    protected PartyRole? Vulnerable() => Dps
        .Where(r => Member(r) is { } m && m.ShowsStatus(StatusId.WaterResistanceDownIIP2)).Cast<PartyRole?>().FirstOrDefault();

    protected Vector2 GaolSpot()
        => state.Objects.GelidGaol is { IsActive: true } gaol ? Flat(gaol.Position)
            : state.Objects.Tornadoes.FirstOrDefault() is { IsActive: true } first ? Flat(first.Position)
            : SettlingTornadoes[0].Spot;

    protected Vector2 LineSlot(PartyRole role)
    {
        var support = role.IsDps()
            ? FinalSupportLine.FirstOrDefault(s => JudgmentOf(s) == JudgmentOf(role))
            : role;
        var index = FinalSupportLine.ToList().IndexOf(support);
        return GaolSpot() + SlotFromGaol(index);
    }

    protected Vector2 SlotApproach(PartyRole role) => LineSlot(role) + LineupSide * LineupStaging;

    protected Vector2 SlotStaging(PartyRole role) => LineSlot(role) + LineupSide * LineupStaging * 2f;

    protected Vector2 TornadoSpot(int k) => state.Objects.Tornadoes.ElementAtOrDefault(k) is { } rage ? Flat(rage.Position) : SettlingTornadoes[k].Spot;

    protected void StageJoiners()
    {
        foreach (var role in Dps)
            Go(role, SlotStaging(role));
    }

    protected void JoinSlot(int order)
    {
        var support = FinalSupportLine[order];
        foreach (var role in Dps)
            if (JudgmentOf(role) == JudgmentOf(support)) Go(role, LineSlot(role));
    }

    private sealed record Plan(Vector2 From, float Start, List<(Vector2 At, float Eta)> Points)
    {
        public float End => Points.Count > 0 ? Points[^1].Eta : Start;
        public Vector2 Destination => Points.Count > 0 ? Points[^1].At : From;

        public Vector2 PositionAt(float time)
        {
            if (time <= Start) return From;
            var (previous, previousTime) = (From, Start);
            foreach (var (at, eta) in Points)
            {
                if (time <= eta) return eta - previousTime < 1e-4f ? at : Vector2.Lerp(previous, at, (time - previousTime) / (eta - previousTime));
                (previous, previousTime) = (at, eta);
            }
            return previous;
        }
    }

    protected void Pass(float time, PartyRole role, Func<PartyRole?> partner, float side = 0f)
        => world.Events.Add(time, () =>
        {
            if (partner() is { } other) PassNow(role, other, side, null);
        });

    protected void PassNow(PartyRole role, PartyRole other, float side, Func<Vector2>? backTo)
    {
        if (Member(other) is not { } target) return;
        passContacts[role] = (other, world.Events.Elapsed + 8f);
        var at = Flat(target.Position);
        var stops = side != 0f ? new[] { at + new Vector2(side, 0f), at } : new[] { at };
        GoAvoiding(role, stops, other, MaxWait, seconds =>
        {
            if (backTo is null) return;
            var order = orders.GetValueOrDefault(role);
            world.Events.Add(seconds + 0.5f, () =>
            {
                if (orders.GetValueOrDefault(role) == order) Go(role, backTo());
            });
        });
    }

    protected void KeepNisiClearance()
    {
        var now = world.Events.Elapsed;
        foreach (var (role, contact) in passContacts.ToArray())
            if (contact.Until <= now || NisiOf(role) is { } held && held == NisiOf(contact.Partner)) passContacts.Remove(role);
        foreach (var role in PerRole.All)
        {
            if (Member(role) is not { } member)
            {
                personalObstacles.Remove(role);
                continue;
            }
            if (!world.Party.IsBotDriven(member) || now >= 134f)
            {
                member.SetMovementObstacles(null);
                personalObstacles.Remove(role);
                continue;
            }
            if (!personalObstacles.TryGetValue(role, out var field)) personalObstacles[role] = field = new ObstacleField();
            field.Clear();
            field.Add(new ArenaBoundary());
            foreach (var obstacle in world.Obstacles.All) field.Add(obstacle);
            var mine = NisiOf(role);
            foreach (var other in PerRole.All)
            {
                if (other == role || Member(other) is not { } neighbour || !neighbour.IsAlive()) continue;
                var theirs = NisiOf(other);
                if (mine == theirs || CanTouch(role, other, now) || CanTouch(other, role, now)) continue;
                field.Add(new CircleObstacle(At(other), member.HitboxRadius + neighbour.HitboxRadius + .45f));
            }
            member.SetMovementObstacles(field);
        }
        if (now < 134f) world.Events.Add(.02f, KeepNisiClearance);
    }

    private sealed class ArenaBoundary : IObstacle
    {
        public float SignedDistance(Vector2 p) => ArenaEdge - p.Length();
        public Vector2 Normal(Vector2 p) => p.LengthSquared() > .001f ? -Vector2.Normalize(p) : Vector2.UnitY;
    }

    private bool CanTouch(PartyRole role, PartyRole other, float now)
    {
        if (NisiOf(role) is { } mine && NisiOf(other) is { } theirs && mine != theirs) return false;
        return passContacts.TryGetValue(role, out var contact) && contact.Partner == other && contact.Until > now
            || now >= 119f && JudgmentOf(role) is { } wanted && wanted == JudgmentOf(other);
    }

    protected void Go(PartyRole role, params Vector2[] stops) => GoAvoiding(role, stops, null, NearASettlingTornado(role) ? 0f : MaxWait, null);

    private bool NearASettlingTornado(PartyRole role)
        => Member(role) is { } m && Enumerable.Range(0, SettlingTornadoes.Length).Any(k => world.Events.Elapsed >= SettlingTornadoes[k].From - 0.5f
            && world.Events.Elapsed <= SettlingTornadoes[k].Until && Vector2.Distance(Flat(m.Position), TornadoSpot(k)) < TornadoClearance);

    private BotReaction ReactsWhileNisisAreOut()
        => PerRole.All.Any(r => NisiOf(r) is not null) ? BotReaction.None : BotReaction.Prepared;

    protected void GoAvoiding(PartyRole role, Vector2[] stops, PartyRole? partner, float maxWait, Action<float>? walking)
    {
        if (Member(role) is not { } member || stops.Length == 0) return;
        var order = orders[role] = orders.GetValueOrDefault(role) + 1;
        var now = world.Events.Elapsed;
        var from = Flat(member.Position);
        var puddles = Puddles();
        stops = stops.Select(s => OutOf(puddles, s)).ToArray();
        var path = Route(from, stops, StandingSpots(role, partner, now), puddles);
        var reacts = world.BotMovement.React(member, ReactsWhileNisisAreOut());
        for (var wait = reacts; wait <= reacts + maxWait; wait += 0.25f)
        {
            if (CrossesWalkers(role, partner, from, path, now + wait)) continue;
            if (wait <= reacts)
            {
                var seconds = WalkPath(role, path, reacts);
                walking?.Invoke(seconds);
            }
            else
            {
                plans[role] = new Plan(from, now + wait, Timed(from, path, now + wait));
                world.Events.Add(wait, () =>
                {
                    if (orders.GetValueOrDefault(role) != order || Member(role) is not { } later) return;
                    var seconds = WalkPath(role, Route(Flat(later.Position), stops, StandingSpots(role, partner, world.Events.Elapsed), Puddles()));
                    walking?.Invoke(seconds);
                });
            }
            return;
        }
        var anyway = WalkPath(role, path, reacts);
        walking?.Invoke(anyway);
    }

    private List<Vector2> StandingSpots(PartyRole role, PartyRole? except, float now)
    {
        var spots = new List<Vector2>();
        foreach (var other in PerRole.All)
        {
            if (other == role || other == except || Member(other) is not { } member) continue;
            if (plans.TryGetValue(other, out var plan) && plan.End > now)
            {
                if (plan.Start > now) spots.Add(Flat(member.Position));
                spots.Add(plan.Destination);
            }
            else spots.Add(Flat(member.Position));
        }
        return spots;
    }

    private bool CrossesWalkers(PartyRole role, PartyRole? except, Vector2 from, IReadOnlyList<Vector2> path, float start)
    {
        var now = world.Events.Elapsed;
        var mine = new Plan(from, start, Timed(from, path, start));
        foreach (var other in PerRole.All)
        {
            if (other == role || other == except || !plans.TryGetValue(other, out var plan) || plan.End <= now || Member(other) is null) continue;
            var until = MathF.Max(mine.End, plan.End);
            for (var t = MathF.Max(now, start); t <= until; t += 0.1f)
                if (Vector2.Distance(mine.PositionAt(t), plan.PositionAt(t)) < Clearance) return true;
        }
        return false;
    }

    private static List<(Vector2 At, float Eta)> Timed(Vector2 from, IReadOnlyList<Vector2> path, float start)
    {
        var timed = new List<(Vector2 At, float Eta)>();
        var eta = start;
        foreach (var point in path)
        {
            eta += Vector2.Distance(from, point) / AiManager.RunSpeed;
            timed.Add((point, eta));
            from = point;
        }
        return timed;
    }

    private float WalkPath(PartyRole role, IReadOnlyList<Vector2> points, float leave = 0f)
    {
        if (Member(role) is not { } member) return 0f;
        var walk = walks[role] = walks.GetValueOrDefault(role) + 1;
        var now = world.Events.Elapsed;
        var from = Flat(member.Position);
        var timed = Timed(from, points, now + leave);
        plans[role] = new Plan(from, now + leave, timed);
        for (var k = 0; k < timed.Count; k++)
        {
            var to = new Vector3(timed[k].At.X, 0f, timed[k].At.Y);
            var legStart = k == 0 ? leave : timed[k - 1].Eta - now;
            if (legStart <= 0f) member.MoveTo(to, speed: AiManager.RunSpeed);
            else
                world.BotMovement.Later(legStart, () =>
                {
                    if (member.IsAlive() && walks.GetValueOrDefault(role) == walk) member.MoveTo(to, speed: AiManager.RunSpeed);
                });
        }
        return timed.Count > 0 ? timed[^1].Eta - now : 0f;
    }

    private static List<Vector2> Route(Vector2 from, IReadOnlyList<Vector2> stops, IReadOnlyList<Vector2> obstacles, IReadOnlyList<Obstacle> puddles)
    {
        var path = new List<Vector2>();
        var at = from;
        if (OutOf(puddles, from) is var exit && exit != from)
        {
            path.Add(exit);
            at = exit;
        }
        foreach (var stop in stops)
        {
            path.AddRange(PlanLeg(at, stop, obstacles, puddles));
            at = stop;
        }
        return path;
    }

    private List<Obstacle> Puddles()
        => world.Children.OfType<SimEventObject>().Where(o => o.IsActive)
            .Select(o => new Obstacle(Flat(o.Position), PuddleRadius(o.EObjRowId) + PuddleMargin))
            .Where(p => p.Radius > PuddleMargin).ToList();

    private static float PuddleRadius(uint eobjId) => eobjId switch
    {
        EObjId.VoidzoneEarthMissile => Geometry.MissilePuddleRadius,
        EObjId.VoidzoneIceSmall or EObjId.VoidzoneIceLarge => Geometry.LargeIceRadius,
        _ => 0f,
    };

    private static Vector2 OutOf(IReadOnlyList<Obstacle> puddles, Vector2 spot)
    {
        foreach (var puddle in puddles)
        {
            var away = spot - puddle.At;
            var distance = away.Length();
            if (distance >= puddle.Radius) continue;
            spot = puddle.At + (distance > 0.01f ? away / distance : Vector2.UnitX) * puddle.Radius;
        }
        return spot;
    }

    protected void StepOutOfPuddles()
    {
        var puddles = Puddles();
        if (puddles.Count == 0) return;
        var now = world.Events.Elapsed;
        foreach (var role in PerRole.All)
        {
            if (Member(role) is not { } member || !world.Party.IsBotDriven(member)) continue;
            var at = Flat(member.Position);
            if (OutOf(puddles, at) == at) continue;
            var stops = plans.TryGetValue(role, out var plan) ? plan.Points.Where(p => p.Eta > now).Select(p => p.At).ToList() : [];
            if (stops.Count > 0 && ClearOf(puddles, OutOf(puddles, at), stops)) continue;
            Go(role, stops.Count > 0 ? [.. stops] : [at]);
        }
    }

    private static bool ClearOf(IReadOnlyList<Obstacle> puddles, Vector2 from, IReadOnlyList<Vector2> stops)
    {
        foreach (var stop in stops)
        {
            if (OutOf(puddles, stop) != stop || !SegmentClear(from, stop, puddles)) return false;
            from = stop;
        }
        return true;
    }

    private static List<Vector2> PlanLeg(Vector2 from, Vector2 to, IReadOnlyList<Vector2> obstacles, IReadOnlyList<Obstacle> puddles)
    {
        var blocking = obstacles.Where(o => Vector2.Distance(o, to) >= Clearance && Vector2.Distance(o, from) > Touching)
            .Select(o => new Obstacle(o, Math.Clamp(Vector2.Distance(o, from) - Cell, Touching, Clearance)))
            .Concat(puddles)
            .ToList();
        if (SegmentClear(from, to, blocking)) return [to];
        var blocked = new bool[Cells, Cells];
        for (var i = 0; i < Cells; i++)
        for (var j = 0; j < Cells; j++)
            blocked[i, j] = CellPoint(i, j).Length() > ArenaEdge;
        foreach (var o in blocking)
        {
            var reach = (int)MathF.Ceiling(o.Radius / Cell);
            var (ci, cj) = CellOf(o.At);
            for (var i = Math.Max(0, ci - reach); i <= Math.Min(Cells - 1, ci + reach); i++)
            for (var j = Math.Max(0, cj - reach); j <= Math.Min(Cells - 1, cj + reach); j++)
                if (Vector2.Distance(CellPoint(i, j), o.At) < o.Radius) blocked[i, j] = true;
        }
        var start = CellOf(from);
        var goal = CellOf(to);
        blocked[start.I, start.J] = false;
        blocked[goal.I, goal.J] = false;
        var cost = new Dictionary<(int I, int J), float> { [start] = 0f };
        var came = new Dictionary<(int I, int J), (int I, int J)>();
        var open = new PriorityQueue<(int I, int J), float>();
        open.Enqueue(start, 0f);
        var found = false;
        while (open.TryDequeue(out var cell, out _))
        {
            if (cell == goal)
            {
                found = true;
                break;
            }
            for (var di = -1; di <= 1; di++)
            for (var dj = -1; dj <= 1; dj++)
            {
                if (di == 0 && dj == 0) continue;
                var next = (I: cell.I + di, J: cell.J + dj);
                if (next.I < 0 || next.J < 0 || next.I >= Cells || next.J >= Cells || blocked[next.I, next.J]) continue;
                var step = cost[cell] + (di != 0 && dj != 0 ? 1.4142f : 1f) * Cell;
                if (cost.TryGetValue(next, out var known) && known <= step) continue;
                cost[next] = step;
                came[next] = cell;
                open.Enqueue(next, step + Vector2.Distance(CellPoint(next.I, next.J), to));
            }
        }
        if (!found || start == goal) return [to];
        var cells = new List<Vector2>();
        for (var c = goal; c != start; c = came[c]) cells.Add(CellPoint(c.I, c.J));
        cells.Reverse();
        cells[^1] = to;
        var path = new List<Vector2>();
        var anchor = from;
        var k = 0;
        while (k < cells.Count)
        {
            var farthest = k;
            for (var m = cells.Count - 1; m > k; m--)
                if (SegmentClear(anchor, cells[m], blocking))
                {
                    farthest = m;
                    break;
                }
            path.Add(cells[farthest]);
            anchor = cells[farthest];
            k = farthest + 1;
        }
        return path;
    }

    private static (int I, int J) CellOf(Vector2 p)
        => (Math.Clamp((int)MathF.Round((p.X + ArenaEdge) / Cell), 0, Cells - 1), Math.Clamp((int)MathF.Round((p.Y + ArenaEdge) / Cell), 0, Cells - 1));

    private static Vector2 CellPoint(int i, int j) => new(i * Cell - ArenaEdge, j * Cell - ArenaEdge);

    private sealed record Obstacle(Vector2 At, float Radius);

    private static bool SegmentClear(Vector2 from, Vector2 to, IReadOnlyList<Obstacle> obstacles)
    {
        var leg = to - from;
        var lengthSquared = leg.LengthSquared();
        foreach (var o in obstacles)
        {
            var t = lengthSquared < 1e-6f ? 0f : Math.Clamp(Vector2.Dot(o.At - from, leg) / lengthSquared, 0f, 1f);
            if (Vector2.Distance(from + leg * t, o.At) < o.Radius) return false;
        }
        return true;
    }

    protected SimCharacter? Member(PartyRole role) => world.Party.Get(role) is { } member && member.IsAlive() ? member : null;

    protected Vector2 At(PartyRole role) => Member(role) is { } member ? Flat(member.Position) : Vector2.Zero;

    protected PartyRole? Holder(ushort statusId)
        => PerRole.All.Where(r => Member(r) is { } m && m.ShowsStatus(statusId)).Cast<PartyRole?>().FirstOrDefault();

    protected NisiLetter? NisiOf(PartyRole role)
        => Member(role) is { } member ? Enum.GetValues<NisiLetter>().Where(l => member.ShowsStatus(StatusId.FinalDecreeNisi(l))).Cast<NisiLetter?>().FirstOrDefault() : null;

    protected NisiLetter? JudgmentOf(PartyRole role)
        => Member(role) is { } member ? Enum.GetValues<NisiLetter>().Where(l => member.ShowsStatus(StatusId.FinalJudgment(l))).Cast<NisiLetter?>().FirstOrDefault() : null;

    protected static Vector2 Rotate(Vector2 v, float degrees)
    {
        var r = float.DegreesToRadians(degrees);
        var (sin, cos) = MathF.SinCos(r);
        return new Vector2(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
    }

    private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;
}
