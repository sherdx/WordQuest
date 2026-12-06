using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using WordQuest.Meadow;

namespace WordQuest.Tests
{
    public sealed class GrammarCurriculumTests
    {
        [TestCase(0, 1, "A A An A An A An")]
        [TestCase(0, 2, "An An A A A A An A A A")]
        [TestCase(0, 3, "A A An A A A A A A A A An")]
        [TestCase(1, 1, "Singular Plural Singular Plural Singular Plural Singular Plural")]
        [TestCase(1, 2, "Singular Plural Singular Plural Singular Plural Singular Plural Singular Plural")]
        [TestCase(1, 3, "Singular Plural Singular Plural Singular Plural Singular Plural Singular Plural")]
        [TestCase(2, 1, "He She He She He She He She")]
        [TestCase(2, 2, "It It It It They They They They")]
        [TestCase(2, 3, "I You We They We They You We They I You We")]
        [TestCase(3, 1, "In On In On In On In On")]
        [TestCase(3, 2, "Under Behind Under Behind Under Behind Under Behind")]
        [TestCase(3, 3, "Between NextTo InFrontOf Between NextTo InFrontOf Between NextTo InFrontOf")]
        [TestCase(4, 1, "Am Is Is Is Am Is Is Is")]
        [TestCase(4, 2, "Are Are Is Are Are Is Are Is Are Are")]
        [TestCase(4, 3, "Am Is Are Are Is Are Is Are Is Am Are Is")]
        public void AllPromptsHaveCorrectAnswersAndTopicSpecificPenalties(int gameIndex, int round, string answers)
        {
            Assert.That(GrammarCatalog.Games.Count, Is.EqualTo(5));
            Assert.That(GrammarCatalog.Games.Sum(x => x.Levels.Count), Is.EqualTo(15));
            var game = GrammarCatalog.Games[gameIndex];
            var trail = new ArticleTrail(game, round);
            var level = game.Levels[round - 1];
            var expected = answers.Split(' ').Select(Enum.Parse<Article>).ToArray();
            CollectionAssert.AreEqual(expected, level.Words.Select(x => x.Expected));
            CollectionAssert.AreEquivalent(expected.Distinct(), level.Options);
            Assert.That(trail.RemainingHearts, Is.EqualTo(5));
            Assert.That(level.SpeedMultiplier, Is.EqualTo(new[] { 1f, 1.2f, 1.5f }[round - 1]));
            Assert.That(trail.Penalties, Is.Not.Empty);
            Assert.That(trail.Penalties.All(x => level.Options.Contains(x.Expected)), Is.True);
            Assert.That(trail.Hit(trail.Active[0].Id, level.Options.Contains(Article.A) ? Article.He : Article.A),
                Is.EqualTo(ArticleHit.Ignore));

            var first = trail.Active[0];
            int active = trail.Active.Count;
            int pending = trail.Pending;
            Assert.That(trail.Hit(first.Id, level.Options.First(x => x != first.Expected)), Is.EqualTo(ArticleHit.Wrong));
            Assert.That(trail.Active.Count, Is.EqualTo(active + 1));
            Assert.That(trail.Active, Does.Contain(first));
            Assert.That(trail.Pending, Is.EqualTo(pending));
            Assert.That(trail.RemainingHearts, Is.EqualTo(4));

            for (int i = 0; i < expected.Length + 1; i++)
            {
                var target = trail.Active[0];
                Assert.That(trail.Hit(target.Id, target.Expected), Is.EqualTo(ArticleHit.Correct));
            }
            Assert.That(trail.Cleared, Is.EqualTo(expected.Length + 1));
            Assert.That(trail.Phase, Is.EqualTo(round == 3 ? ArticlePhase.Won : ArticlePhase.RoundClear));
            trail.Continue();
            Assert.That(trail.RemainingHearts, Is.EqualTo(5));
            if (round < 3) Assert.That(trail.Round, Is.EqualTo(round + 1));
        }

        [Test]
        public void ProgressUnlocksOnlyTheNextLevelOfTheSameTopic()
        {
            var all = GrammarCatalog.Games;
            var keys = all.Select(game => "wordquest.grammar." + game.Id + ".completed").ToArray();
            var backups = keys.Select(key => PlayerPrefs.GetInt(key, -1)).ToArray();
            try
            {
                foreach (var key in keys) PlayerPrefs.DeleteKey(key);
                Assert.That(all.All(game => GrammarProgress.IsUnlocked(game, 1)), Is.True);
                Assert.That(all.Any(game => GrammarProgress.IsUnlocked(game, 2)), Is.False);
                var nouns = all[1];
                GrammarProgress.MarkComplete(nouns, 3);
                Assert.That(GrammarProgress.Completed(nouns), Is.Zero);
                GrammarProgress.MarkComplete(nouns, 1);
                Assert.That(GrammarProgress.IsUnlocked(nouns, 2), Is.True);
                Assert.That(GrammarProgress.IsUnlocked(nouns, 3), Is.False);
                Assert.That(GrammarProgress.IsUnlocked(all[2], 2), Is.False);
                GrammarProgress.MarkComplete(nouns, 2);
                GrammarProgress.MarkComplete(nouns, 3);
                Assert.That(GrammarProgress.Completed(nouns), Is.EqualTo(3));
                Assert.That(GrammarProgress.Completed(all[0]), Is.Zero);
            }
            finally
            {
                for (int i = 0; i < keys.Length; i++)
                {
                    if (backups[i] < 0) PlayerPrefs.DeleteKey(keys[i]);
                    else PlayerPrefs.SetInt(keys[i], backups[i]);
                }
                PlayerPrefs.Save();
            }
        }
    }
}
