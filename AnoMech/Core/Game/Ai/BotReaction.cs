namespace AnoMech.Core.Game.Ai;

// How long a bot takes to act on a cue, in seconds, rolled per bot and order. A seat a human plays never waits.
public readonly record struct BotReaction(float EasyMin, float EasyMax, float HardMin, float HardMax)
{
    // The next step of a route the bot is already walking.
    public static readonly BotReaction None = default;
    // A step that leaves too little time for a full reaction.
    public static readonly BotReaction Tight = new(.15f, .35f, .3f, .6f);
    // Barely noticeable, for a dodge with a second or so to spare.
    public static readonly BotReaction Quick = new(.1f, .2f, .2f, .3f);
    // A dodge or follow-up the bot is ready for.
    public static readonly BotReaction Prepared = new(.3f, .8f, .6f, 1.2f);
    // Something to read first: a debuff, a marker, a safe spot. Half of all retail players take 0.6 to 1.7 s.
    public static readonly BotReaction Read = new(.6f, 1.2f, 1f, 1.7f);

    // With an arrival time: how long before the last possible moment the bot leaves.
    public static readonly BotReaction EarlyDeparture = new(.6f, 1.4f, 0f, .4f);

    public float At(BotDifficulty difficulty, float roll)
    {
        var (min, max) = difficulty == BotDifficulty.Hard ? (HardMin, HardMax) : (EasyMin, EasyMax);
        return min + (max - min) * roll;
    }
}
