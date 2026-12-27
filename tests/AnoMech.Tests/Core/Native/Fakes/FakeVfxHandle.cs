using AnoMech.Core.Native.Interfaces;

namespace AnoMech.Tests;

internal sealed class FakeVfxHandle(Action? removed = null) : IActorVfxProxy, IStaticVfxProxy
{
    public int RemoveCalls { get; private set; }
    public void Remove()
    {
        ++RemoveCalls;
        removed?.Invoke();
    }
}
