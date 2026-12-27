namespace AnoMech.Core.Native.Interfaces;

// The rate of the client's own clock (Framework.FrameDeltaFactor). Everything the client animates or
// counts down runs on it (casts, VFX, statuses, the local player's movement), and so does the sim,
// which ticks on the client's frame time: below 1 it is true slow motion, above 1 fast-forward.
// Takes effect from the next frame. It does not reach the music.
public interface IClientClock
{
    // The rate in effect: 1 outside a stay, whatever was asked for.
    float Speed { get; }

    void SetSpeed(float speed);

    // Every frame: hands the clock back as soon as the stay ends, and keeps it running through a
    // stay in which the client's own game time has stopped.
    void Tick();
}
