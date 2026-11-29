using AnoMech.SafetyTests.Harness;
using Xunit;
using Assert = Xunit.Assert;

namespace AnoMech.SafetyTests.Firewall;

// A duty with a fixed time of day pins the client's Eorzea clock for the stay. It is cosmetic and
// client-local: it must put back whatever override was there before, and a clock that fails must
// never stop a stay, a revert or the firewall coming down.
public class FixedTimeOfDayTests : FirewallTestBase
{
    private const long EarlierOverride = 12345;
    private const long DutyTime = (VirtualGame.DutyFixedTime / 100 * 60 + VirtualGame.DutyFixedTime % 100) * 60L;

    [Fact]
    public void ADutyWithAFixedTime_PinsTheClock_AndLeaveRestoresTheEarlierOverride()
    {
        Game.EorzeaTimeOverride = EarlierOverride;
        Game.IsEorzeaTimeOverridden = true;
        Enter(SimZone.Top);
        AssertClean();
        Assert.True(Game.IsEorzeaTimeOverridden);
        Assert.Equal(DutyTime, Game.EorzeaTimeOverride);
        Leave();
        AssertBackInTheInnWithTheFirewallDown();
        Assert.True(Game.IsEorzeaTimeOverridden);
        Assert.Equal(EarlierOverride, Game.EorzeaTimeOverride);
    }

    [Fact]
    public void ADutyWithoutAFixedTime_LeavesTheClockAlone()
    {
        Enter(SimZone.Umad);
        Assert.False(Game.IsEorzeaTimeOverridden);
        Leave();
        AssertBackInTheInnWithTheFirewallDown();
        Assert.False(Game.IsEorzeaTimeOverridden);
    }

    [Fact]
    public void AClockThatFailsOnEntry_NeitherStopsTheStayNorTheRevert()
    {
        Game.ClockThrows = true;
        Enter(SimZone.Top);
        AssertClean();
        Leave();
        AssertBackInTheInnWithTheFirewallDown();
    }

    [Fact]
    public void AClockThatFailsOnlyAtTheRevert_StillReachesTheInnWithTheFirewallDown()
    {
        Enter(SimZone.Top);
        Game.ClockThrows = true;
        Leave();
        AssertBackInTheInnWithTheFirewallDown();
    }
}
