using NUnit.Framework;
using WordQuest.Meadow;

namespace WordQuest.Tests
{
    public sealed class SpellingTrailTests
    {
        [Test]
        public void FirstAimIsUntimedAndWrongLetterLeavesGapOpen()
        {
            var game = new SpellingTrail();
            game.Tick(200);
            Assert.That(game.Words[0].CenterX,Is.EqualTo(710));
            Assert.That(game.Select('Z'),Is.False);
            game.Cycle();
            Assert.That(game.Loaded,Is.EqualTo('O'));
            Assert.That(game.Hit(0,1,game.Loaded),Is.EqualTo(HitResult.Mismatch));
            Assert.That(game.Words[0].IsBlank(1),Is.True);
            Assert.That(game.Score,Is.Zero);
        }

        [Test]
        public void CompletedWordsOnlyCountOnceAndPauseFreezesTravel()
        {
            var game = new SpellingTrail();
            game.StartShot();
            game.TogglePause();
            game.Tick(60);
            Assert.That(game.Words[0].CenterX,Is.EqualTo(710));
            Assert.That(game.Hit(0,1,'A'),Is.EqualTo(HitResult.Ignore));
            game.TogglePause();
            Assert.That(game.Hit(0,1,'A'),Is.EqualTo(HitResult.Spelled));
            Assert.That(game.Hit(0,1,'A'),Is.EqualTo(HitResult.Ignore));
            Assert.That(game.Score,Is.EqualTo(100));
        }

        [Test]
        public void EscapingRetriesOnlyCurrentRoundWithItsStartingScore()
        {
            var game = new SpellingTrail();
            game.Hit(0,1,'A'); game.Hit(1,1,'O'); game.Continue();
            game.Hit(1,2,'N'); game.StartShot(); game.Tick(120);
            Assert.That(game.Phase,Is.EqualTo(TrailPhase.Escaped));
            game.Continue();
            Assert.That(game.Round,Is.EqualTo(2));
            Assert.That(game.Score,Is.EqualTo(200));
            Assert.That(game.Spelled,Is.EqualTo(2));
            Assert.That(game.Words[1].Complete,Is.False);
        }

        [Test]
        public void DoubleGapsRequireTwoLettersAndSixWordsWinTheGame()
        {
            var game = new SpellingTrail();
            game.Hit(0,1,'A'); game.Hit(1,1,'O'); game.Continue();
            game.Hit(0,0,'S'); game.Hit(1,2,'N'); game.Continue();
            Assert.That(game.Hit(0,2,'P'),Is.EqualTo(HitResult.Mismatch));
            Assert.That(game.Hit(0,0,'P'),Is.EqualTo(HitResult.Inserted));
            Assert.That(game.Loaded,Is.EqualTo('G'));
            game.Hit(0,2,'G'); game.Hit(1,0,'F'); game.Hit(1,1,'O');
            Assert.That(game.Score,Is.EqualTo(600));
            Assert.That(game.Phase,Is.EqualTo(TrailPhase.Won));
            game.Continue();
            Assert.That(game.Spelled,Is.Zero);
            Assert.That(game.Round,Is.EqualTo(1));
        }
    }
}
