namespace AnoMech.Scenarios;

public static class PhaseMusic
{
    public const ushort Heroes = 921;

    // The director's null track: some phases open on it.
    public const ushort Silence = 1;

    public static ushort TrackFor(IScenario scenario) => scenario.EnablePhaseBgm ? scenario.Bgm ?? scenario.Phase.Bgm : (ushort)0;
}
