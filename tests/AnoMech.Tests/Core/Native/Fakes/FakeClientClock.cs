using AnoMech.Core.Native.Interfaces;

namespace AnoMech.Tests;

internal sealed class FakeClientClock(IZoneControl zone) : IClientClock
{
    private float wanted = 1f;
    private bool applied;
    public List<float> Requests { get; } = [];
    public float Speed => applied ? wanted : 1f;

    public void SetSpeed(float speed)
    {
        if (MathF.Abs(speed - wanted) > 0.001f) Requests.Add(speed);
        wanted = speed;
        Tick();
    }

    public void Tick() => applied = zone.IsActive && MathF.Abs(wanted - 1f) > 0.001f;
}
