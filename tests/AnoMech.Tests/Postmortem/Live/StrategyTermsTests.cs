using AnoMech.Postmortem;
using AnoMech.Postmortem.Live;

namespace AnoMech.Tests.Postmortem.Live;

public class StrategyTermsTests
{
    private const uint Dmu = ReviewDuties.DancingMad, Fru = ReviewDuties.FuturesRewritten;

    [TestCase("P1安定～P2ミッシング練習　D1〆　ヤーン（旧トライン）０バ　マーカー持ってないです；；")]
    [TestCase("P3 クリ目　ヤーン優先ピレン/旧トライン/TLB3　１飯RC")]
    [TestCase("《P4クリ目～P5最初から練習》ヤーン(0バ/近接内/優先順/ぴれん/旧トライン/TLB/2から90°)　ギブでるまで！よろしくお願いします！")]
    public void ReadsRealDancingMadDescriptions(string description)
        => Assert.That(StrategyTerms.Read(Dmu, description), Is.EqualTo(new Described("Mana", TrineVersion.Old)));

    [TestCase("P3安定、P4最初から練習　いつもの　アポ基　MT・D1〆　ギブ解散")]
    [TestCase("P4竜詩～時間結晶　P123リリドP45ぬけ アポ基 D1〆")]
    [TestCase("P５光塵の剣から　ST〆　ギブで終了　P123リリド45ぬけまる　(ｱﾎﾟ基/扇前/1:7/赤爆/Y字ｱﾑﾚﾝ)")]
    [TestCase("１周 いつもの ST〆")]
    [TestCase("1周さくっと いつもの (アポ基/扇前/1:7/赤爆/Y字) D2〆　P5前3滅解散")]
    [TestCase("P5 パラリゲから練習　123りりど45ぬけ(アポ基/扇前/1:7/赤爆/Y字)　D1〆")]
    [TestCase("P3時間圧縮～練習。攻略リリドさん。ギブ出たら解散。お気軽に！ST〆")]
    [TestCase("1周　リリドアポ基　PH後から来ます")]
    [TestCase("ﾘﾘﾄﾞ")]
    public void ReadsRealFuturesRewrittenDescriptions(string description)
        => Assert.That(StrategyTerms.Read(Fru, description), Is.EqualTo(new Described("Mana", null)));

    [TestCase(Dmu, "ﾔｰﾝ P2", "Mana")]
    [TestCase(Dmu, "Ｙａｎ/練習", "Mana")]
    [TestCase(Dmu, "MegaBin P1", "Elemental")]
    [TestCase(Fru, "ｋａｎａｂｉｎ P3", "Elemental")]
    public void SpellingAndWidthDoNotMatter(uint duty, string description, string group)
        => Assert.That(StrategyTerms.Read(duty, description), Is.EqualTo(new Described(group, null)));

    [TestCase("旧 P2から")]
    [TestCase("P2練習　旧トラ")]
    public void OldAloneNamesTheTrineButNoStrategy(string description)
        => Assert.That(StrategyTerms.Read(Dmu, description), Is.EqualTo(new Described(null, TrineVersion.Old)));

    [TestCase(Dmu, "")]
    [TestCase(Dmu, "P2から練習 TLB3 D1〆")]
    [TestCase(Dmu, "いつもの")]
    [TestCase(Dmu, "リリド")]
    [TestCase(Dmu, "Ryan's group")]
    [TestCase(Fru, "ヤーン 旧")]
    [TestCase(Fru, "アポ基/扇前/1:7/赤爆/Y字")]
    public void FindsNothingWhereNoStrategyIsNamed(uint duty, string description)
        => Assert.That(StrategyTerms.Read(duty, description), Is.EqualTo(default(Described)));

    [TestCase(Dmu, "ヤーン or Megabin")]
    [TestCase(Dmu, "megabin 旧")]
    [TestCase(Dmu, "ヤーン以外")]
    [TestCase(Dmu, "ヤーン 旧トライン不可")]
    [TestCase(Dmu, "ヤーン 新旧どちらでも")]
    [TestCase(Dmu, "ヤーン 旧/新")]
    [TestCase(Fru, "リリド kanabin")]
    [TestCase(Fru, "kanabinじゃない")]
    public void TakesNothingFromAnUnclearDescription(uint duty, string description)
        => Assert.That(StrategyTerms.Read(duty, description), Is.EqualTo(new Described(null, null, true)));
}
