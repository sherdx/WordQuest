using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace WordQuest.Meadow.Tests
{
    public sealed class ArticleTrailTests
    {
        private static Article Other(Article article) => article == Article.A ? Article.An : Article.A;

        private static void Solve(ArticleTrail game, ArticleWord word)
        {
            Assert.That(game.Hit(word.Id, word.Expected), Is.EqualTo(ArticleHit.Correct));
        }

        private static void Miss(ArticleTrail game, ArticleWord word)
        {
            Assert.That(game.Hit(word.Id, Other(word.Expected)), Is.EqualTo(ArticleHit.Wrong));
        }

        private static List<string> ClearLevel(ArticleTrail game)
        {
            var seen = new List<string>();
            while (game.Phase == ArticlePhase.Playing)
            {
                Assert.That(game.Active.Count, Is.GreaterThan(0), "Never wait on an empty board.");
                var word = game.Active[0];
                seen.Add(word.Noun);
                Solve(game, word);
                Assert.That(seen.Count, Is.LessThan(50));
            }
            return seen;
        }

        private static void LetFrontEscape(ArticleTrail game)
        {
            float distance = ArticleRoad.Length - game.Active[0].Distance;
            game.Tick(distance / game.CurrentSpeed + .08f);
        }

        [Test]
        public void ArticleListsAndPenaltySequenceMatchTheRulesIncludingEgg()
        {
            string[][] nouns =
            {
                new[] { "fan", "dog", "orange", "book", "apple", "hen", "egg" },
                new[] { "elephant", "umbrella", "window", "door", "table", "pencil", "ant", "girl", "cup", "star" },
                new[] { "uniform", "ruler", "insect", "bowl", "stove", "fork", "plate", "beach", "teacher", "flower", "class", "ostrich" }
            };
            string[] extras = { "boy", "eye", "girl", "arm", "tree", "owl", "fish", "onion", "hat" };
            string[] vowelSounds = { "orange", "apple", "egg", "elephant", "umbrella", "ant", "insect", "ostrich", "eye", "arm", "owl", "onion" };
            Assert.That(ArticleVocabulary.RoundCount, Is.EqualTo(nouns.Length));
            for (int level = 1; level <= nouns.Length; level++)
                Assert.That(ArticleVocabulary.ForRound(level).Select(w => w.Noun), Is.EqualTo(nouns[level - 1]));
            Assert.That(ArticleVocabulary.PenaltyPool.Select(w => w.Noun), Is.EqualTo(extras));
            Assert.That(ArticleVocabulary.All.Select(w => w.Noun), Is.EquivalentTo(nouns.SelectMany(n => n).Concat(extras).Distinct()));
            Assert.That(ArticleVocabulary.All.Count, Is.EqualTo(37));
            Assert.That(ArticleVocabulary.All.Select(w => w.VoiceKey).Distinct().Count(), Is.EqualTo(37));
            foreach (var word in ArticleVocabulary.All)
            {
                Assert.That(word.Expected, Is.EqualTo(vowelSounds.Contains(word.Noun) ? Article.An : Article.A), word.Noun);
                Assert.That(word.WordFileName, Is.EqualTo(word.VoiceKey + "Word.wav"));
                Assert.That(word.PhraseFileName, Is.EqualTo(word.VoiceKey + "Phrase.wav"));
            }
        }

        [Test]
        public void EveryLevelStartsMovingAutomaticallyAtItsConfiguredMultiplier()
        {
            var game = new ArticleTrail(8f);
            float[] factors = { 1f, 1.2f, 1.5f };
            for (int round = 1; round <= 3; round++)
            {
                Assert.That(game.Active.Count, Is.InRange(3, 4));
                Assert.That(ArticleVocabulary.GetLevel(round).SpeedMultiplier, Is.EqualTo(factors[round - 1]));
                Assert.That(game.CurrentSpeed, Is.EqualTo(8f * factors[round - 1]).Within(.001f));
                var head = game.Active[0];
                float start = head.Distance;
                game.Tick(1f);
                Assert.That(head.Distance - start, Is.EqualTo(game.CurrentSpeed).Within(.02f));
                ClearLevel(game);
                if (round != 3) game.Continue();
            }
        }

        [Test]
        public void WrongAnswersKeepTargetAndSpawnOneLivePoolWordInOrder()
        {
            var game = new ArticleTrail();
            var target = game.Active[0];
            int pending = game.Pending;
            Miss(game, target);
            Miss(game, target);
            Assert.That(game.Active, Does.Contain(target));
            Assert.That(game.Pending, Is.EqualTo(pending));
            Assert.That(game.RoundTotal, Is.EqualTo(9));
            Assert.That(game.RoundCleared, Is.Zero);
            Assert.That(game.RoundPenaltyWords, Is.EqualTo(2));
            Assert.That(game.RemainingHearts, Is.EqualTo(3));
            var solved = ClearLevel(game);
            Assert.That(solved, Is.EquivalentTo(ArticleVocabulary.ForRound(1).Select(w => w.Noun).Concat(new[] { "boy", "eye" })));
            Assert.That(game.RoundCleared, Is.EqualTo(9));
            Assert.That(game.Phase, Is.EqualTo(ArticlePhase.RoundClear));
            game.Continue();
            Assert.That(game.RemainingHearts, Is.EqualTo(5));
            Miss(game, game.Active[0]);
            Assert.That(ClearLevel(game), Does.Contain("girl"));
        }

        [Test]
        public void TerminalMistakeSpawnsItsPenaltyAndRetryRestoresOnlyCurrentLevelScore()
        {
            var game = new ArticleTrail();
            Miss(game, game.Active[0]);
            ClearLevel(game);
            int checkpoint = game.Score;
            int cleared = game.Cleared;
            game.Continue();
            Solve(game, game.Active[0]);
            var target = game.Active[0];
            int pending = game.Pending;
            for (int i = 0; i < 5; i++) Miss(game, target);
            Assert.That(game.RemainingHearts, Is.Zero);
            Assert.That(game.Phase, Is.EqualTo(ArticlePhase.Escaped));
            Assert.That(game.Pending, Is.EqualTo(pending));
            Assert.That(game.Active, Does.Contain(target));
            Assert.That(game.Hit(target.Id, target.Expected), Is.EqualTo(ArticleHit.Ignore));
            game.Continue();
            Assert.That(game.Round, Is.EqualTo(2));
            Assert.That(game.RemainingHearts, Is.EqualTo(5));
            Assert.That(game.Score, Is.EqualTo(checkpoint));
            Assert.That(game.Cleared, Is.EqualTo(cleared));
            Assert.That(game.Streak, Is.Zero);
            Assert.That(game.RoundEscaped, Is.Zero);
            Assert.That(game.RoundCleared, Is.Zero);
            Assert.That(game.RoundTotal, Is.EqualTo(10));
            Assert.That(game.Hit(target.Id, target.Expected), Is.EqualTo(ArticleHit.Ignore));
        }

        [Test]
        public void OneEscapeCostsOneHeartRemovesThatTargetAndContinues()
        {
            var game = new ArticleTrail();
            var front = game.Active[0];
            LetFrontEscape(game);
            Assert.That(game.Phase, Is.EqualTo(ArticlePhase.Playing));
            Assert.That(game.Active.Any(w => w.Id == front.Id), Is.False);
            Assert.That(game.RemainingHearts, Is.EqualTo(4));
            Assert.That(game.RoundEscaped, Is.EqualTo(1));
            Assert.That(game.RoundCleared, Is.EqualTo(1));
            Assert.That(game.Cleared, Is.Zero);
            Assert.That(game.Score, Is.Zero);
        }

        [Test]
        public void FinalEscapeCompletesTheLevelWithHeartsRemaining()
        {
            var game = new ArticleTrail();
            while (game.Pending + game.Active.Count > 1) Solve(game, game.Active[0]);
            LetFrontEscape(game);
            Assert.That(game.RemainingHearts, Is.EqualTo(4));
            Assert.That(game.RoundCleared, Is.EqualTo(game.RoundTotal));
            Assert.That(game.Phase, Is.EqualTo(ArticlePhase.RoundClear));
            game.Continue();
            Assert.That(game.Round, Is.EqualTo(2));
            Assert.That(game.RemainingHearts, Is.EqualTo(5));
        }

        [Test]
        public void ZeroHeartsTakesPrecedenceWhenFinalPenaltyWordEscapes()
        {
            var game = new ArticleTrail();
            while (game.Pending + game.Active.Count > 1) Solve(game, game.Active[0]);
            var lastBaseWord = game.Active[0];
            for (int i = 0; i < 4; i++) Miss(game, lastBaseWord);
            foreach (var word in game.Active.Where(word => word.Noun != "arm").ToArray()) Solve(game, word);
            Assert.That(game.Active.Single().Noun, Is.EqualTo("arm"));
            LetFrontEscape(game);
            Assert.That(game.RemainingHearts, Is.Zero);
            Assert.That(game.Phase, Is.EqualTo(ArticlePhase.Escaped));
        }

        [Test]
        public void PauseFreezesMovementAndMistakesResetACappedStreak()
        {
            var game = new ArticleTrail();
            var original = game.Active[0];
            float position = original.Distance;
            game.TogglePause();
            game.Tick(300f);
            Assert.That(original.Distance, Is.EqualTo(position));
            Assert.That(game.Hit(original.Id, original.Expected), Is.EqualTo(ArticleHit.Ignore));
            game.Continue();
            int[] awards = { 100, 125, 150, 175, 200, 200 };
            foreach (int expected in awards)
            {
                Solve(game, game.Active[0]);
                Assert.That(game.LastAward, Is.EqualTo(expected));
            }
            Miss(game, game.Active[0]);
            Assert.That(game.Streak, Is.Zero);
            Assert.That(game.LastAward, Is.Zero);
            Solve(game, game.Active[0]);
            Assert.That(game.LastAward, Is.EqualTo(100));
        }

        [Test]
        public void PerfectRunClears29BaseWordsThenReplayStartsFresh()
        {
            var game = new ArticleTrail();
            int startId = game.Active[0].Id;
            for (int round = 1; round <= 3; round++)
            {
                Assert.That(game.Round, Is.EqualTo(round));
                Assert.That(game.RoundCleared, Is.Zero);
                Assert.That(game.RoundTitle, Is.Not.Empty);
                Assert.That(game.RoundLearningCue, Is.Not.Empty);
                Assert.That(ClearLevel(game), Is.EqualTo(ArticleVocabulary.ForRound(round).Select(w => w.Noun)));
                Assert.That(game.Phase, Is.EqualTo(round == 3 ? ArticlePhase.Won : ArticlePhase.RoundClear));
                if (round < 3) game.Continue();
            }
            Assert.That(game.Cleared, Is.EqualTo(ArticleTrail.TotalWords));
            Assert.That(game.Score, Is.EqualTo(5050));
            game.Continue();
            Assert.That(game.Round, Is.EqualTo(1));
            Assert.That(game.Active[0].Id, Is.Not.EqualTo(startId));
            Assert.That(game.Score, Is.Zero);
            Assert.That(game.Cleared, Is.Zero);
            Assert.That(game.RemainingHearts, Is.EqualTo(5));
        }
    }
}
