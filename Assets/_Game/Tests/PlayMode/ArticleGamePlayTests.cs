using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using WordQuest.Meadow;

namespace WordQuest.Tests
{
    public sealed class ArticleGamePlayTests
    {
        private Mouse mouse;
        private Keyboard keyboard;
        private ArticleGame game;
        private string[] progressKeys;
        private int[] savedProgress;
        private InputSettings.BackgroundBehavior background;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode editorRouting;
#endif

        [UnitySetUp]
        public IEnumerator OpenArticleTrail()
        {
            progressKeys = GrammarCatalog.Games.Select(x => "wordquest.grammar." + x.Id + ".completed").ToArray();
            savedProgress = progressKeys.Select(key => PlayerPrefs.GetInt(key, -1)).ToArray();
            foreach (var key in progressKeys) PlayerPrefs.DeleteKey(key);
            background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            editorRouting = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            yield return SceneManager.LoadSceneAsync("ArticleTrail");
            yield return null;
            game = UnityEngine.Object.FindFirstObjectByType<ArticleGame>();
            Assert.That(game, Is.Not.Null);
            mouse = InputSystem.AddDevice<Mouse>();
            keyboard = InputSystem.AddDevice<Keyboard>();
        }

        [UnityTearDown]
        public IEnumerator RestoreInput()
        {
            for (int i = 0; i < progressKeys.Length; i++)
            {
                if (savedProgress[i] < 0) PlayerPrefs.DeleteKey(progressKeys[i]);
                else PlayerPrefs.SetInt(progressKeys[i], savedProgress[i]);
            }
            PlayerPrefs.Save();
            if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = background;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = editorRouting;
#endif
            yield return null;
        }

        private IEnumerator Click(Vector2 board, ushort buttons = 1)
        {
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            var position = new Vector2(Screen.width * .5f + (board.x - 640f) * scale,
                                       Screen.height * .5f - (board.y - 360f) * scale);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position, buttons = buttons });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
            yield return null;
        }

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private static IEnumerator Await(Func<bool> condition, string message)
        {
            float deadline = Time.realtimeSinceStartup + 6f;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(condition(), Is.True, message);
        }

        private TMP_Text VisibleText(string name) =>
            game.GetComponentsInChildren<TMP_Text>().SingleOrDefault(text => text.name == name);

        private IEnumerator WaitForMenu()
        {
            yield return Await(() => VisibleText("Menu action label") != null, "The level menu never appeared");
        }


        private ArticleWord NearestWord()
        {
            var launcher = new Vector2(634f, 576f);
            return game.Session.Active.OrderBy(word =>
                (ArticleRoad.Position(word.Distance) - launcher).sqrMagnitude).First();
        }

        private void CheckSpeech(ArticleWord word, bool phrase)
        {
            var entry = ArticleVocabulary.All.Single(item => item.Noun == word.Noun);
            string clipName = entry.VoiceKey + (phrase ? "Phrase" : "Word");
            Assert.That(game.LastHeard, Is.EqualTo(word.Noun));
            Assert.That(game.GetComponentsInChildren<AudioSource>().Any(source =>
                source.clip && source.clip.name == clipName && source.clip.length > 0f),
                Is.True, "Expected speech clip " + clipName);
        }

        private IEnumerator Shoot(ArticleWord word, Article choice)
        {
            int index = game.Session.Options.ToList().IndexOf(choice);
            var keys = new[] { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };
            yield return Press(keys[index]);
            Assert.That(game.Selected, Is.EqualTo(choice));
            yield return Click(ArticleRoad.Position(word.Distance));
        }

        private IEnumerator AnswerCorrectly(ArticleWord word)
        {
            var trail = game.Session;
            int cleared = trail.Cleared, score = trail.Score, streak = trail.Streak, hearts = trail.RemainingHearts;
            yield return Shoot(word, word.Expected);
            yield return Await(() => trail.Cleared == cleared + 1, "Shot did not clear " + word.Noun);
            Assert.That(trail.Active.Any(item => item.Id == word.Id), Is.False, "Shot cleared a different word");
            Assert.That(trail.Score, Is.EqualTo(score + 100 + 25 * Math.Min(streak, 4)));
            Assert.That(trail.Streak, Is.EqualTo(streak + 1));
            Assert.That(trail.RemainingHearts, Is.EqualTo(hearts));
            if (trail.Game.Id == "articles") CheckSpeech(word, true);
        }

        private IEnumerator AnswerIncorrectly()
        {
            var trail = game.Session;
            var word = NearestWord();
            int score = trail.Score, cleared = trail.Cleared, hearts = trail.RemainingHearts;
            int pendingAndActive = trail.Pending + trail.Active.Count, penalties = trail.RoundPenaltyWords;
            yield return Shoot(word, trail.Options.First(x => x != word.Expected));
            yield return Await(() => trail.RemainingHearts != hearts, "Wrong shot did not hit " + word.Noun);
            Assert.That(trail.RemainingHearts, Is.EqualTo(hearts - 1));
            Assert.That(trail.Active.Any(item => item.Id == word.Id), Is.True, "Wrong answer removed the word");
            Assert.That(trail.RoundPenaltyWords, Is.EqualTo(penalties + 1));
            Assert.That(trail.Pending + trail.Active.Count, Is.EqualTo(pendingAndActive + 1));
            Assert.That(trail.Score, Is.EqualTo(score));
            Assert.That(trail.Cleared, Is.EqualTo(cleared));
            Assert.That(trail.Streak, Is.Zero);
            if (trail.Game.Id == "articles") CheckSpeech(word, false);
            if (hearts > 1)
            {
                Assert.That(trail.Phase, Is.EqualTo(ArticlePhase.Playing));
                Assert.That(VisibleText("Field feedback").text, Does.StartWith("Try " + GrammarCatalog.Label(word.Expected)).IgnoreCase);
                string answer = (word.Expected == Article.A ? "a " : "an ") + word.Noun;
                foreach (var label in game.GetComponentsInChildren<TMP_Text>())
                    Assert.That(label.text, Does.Not.Contain(answer).IgnoreCase, "Answer revealed by " + label.name);
            }
        }

        private IEnumerator WaitForNextWord()
        {
            var trail = game.Session;
            if (trail.Active.Count > 0) yield break;
            Assert.That(trail.Pending, Is.GreaterThan(0));
            // Advance only an empty track; live projectiles still clear every word.
            for (int seconds = 0; trail.Active.Count == 0 && seconds < 60; seconds++)
                trail.Tick(1f);
            yield return null;
            Assert.That(trail.Active.Count, Is.GreaterThan(0), "Next scheduled word did not arrive");
        }

        private IEnumerator ClearWords(int count, List<string> matched = null)
        {
            for (int index = 0; index < count; index++)
            {
                Assert.That(game.Session.Phase, Is.EqualTo(ArticlePhase.Playing));
                yield return WaitForNextWord();
                var word = NearestWord();
                matched?.Add(word.Noun);
                yield return AnswerCorrectly(word);
            }
        }

        private IEnumerator AdvanceFromVictory()
        {
            yield return WaitForMenu();
            Assert.That(VisibleText("Menu heading").text, Is.EqualTo("Victory!"));
            yield return Click(new Vector2(640f, 480f));
            Assert.That(game.Session.Phase, Is.EqualTo(ArticlePhase.Playing));
        }

        [UnityTest, Timeout(140000)]
        public IEnumerator EachNewTopicCanBeSelectedAndItsThreeLevelsClearedWithShots()
        {
            for (int topic = 1; topic < GrammarCatalog.Games.Count; topic++)
            {
                var rules = GrammarCatalog.Games[topic];
                GrammarProgress.ShowMenu();
                yield return Await(() => SceneManager.GetActiveScene().name == "GardenMenu", "Game menu did not open");
                yield return null;
                var topicButton = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                    .Single(button => button.name == rules.Title);
                topicButton.onClick.Invoke();
                var start = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                    .Single(button => button.name == "Play");
                Assert.That(start.transform.parent.name, Is.EqualTo("Level 1"));
                start.onClick.Invoke();
                yield return Await(() => SceneManager.GetActiveScene().name == "ArticleTrail", "Topic did not start");
                game = UnityEngine.Object.FindFirstObjectByType<ArticleGame>();
                Assert.That(game.Session.Game, Is.SameAs(rules));
                for (int level = 1; level <= 3; level++)
                {
                    var trail = game.Session;
                    Assert.That(trail.Round, Is.EqualTo(level));
                    Assert.That(trail.RemainingHearts, Is.EqualTo(5));
                    if (rules.Id == "places" && level == 1)
                    {
                        var word = trail.Active[0];
                        var board = ArticleRoad.Position(word.Distance);
                        float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
                        var pointer = new Vector2(Screen.width * .5f + (board.x - 640f) * scale,
                            Screen.height * .5f - (board.y - 360f) * scale);
                        InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer });
                        yield return Await(() => VisibleText("Complete prompt")?.text == word.Noun,
                            "Pointing at a place ball did not reveal its full prompt");
                        yield return Click(new Vector2(151f, 601f));
                        Assert.That(VisibleText("Complete prompt").text, Is.EqualTo(word.Noun));
                    }
                    var matched = new List<string>();
                    yield return ClearWords(trail.RoundTotal, matched);
                    CollectionAssert.AreEquivalent(rules.Levels[level - 1].Words.Select(word => word.Noun), matched);
                    if (level < 3)
                    {
                        yield return AdvanceFromVictory();
                        Assert.That(GrammarProgress.IsUnlocked(rules, level + 1), Is.True);
                    }
                    else
                    {
                        yield return Await(() => SceneManager.GetActiveScene().name == "WinnerScene", "Winner did not open");
                        Assert.That(GrammarProgress.Completed(rules), Is.EqualTo(3));
                        Assert.That(UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                            .Any(button => button.name == "All games"), Is.True);
                    }
                }
            }
            Assert.That(GrammarProgress.Completed(GrammarCatalog.Games[0]), Is.Zero);
        }

        [UnityTest]
        public IEnumerator CountdownPausesTimesOutAndRestartsWithAFullClock()
        {
            var clock = game.GetComponentInChildren<RoundClock>();
            var animator = game.GetComponentInChildren<Animator>();
            Assert.That(animator.runtimeAnimatorController, Is.Not.Null);
            Assert.That(game.GetComponentsInChildren<AudioSource>().Any(a => a.loop && a.playOnAwake && a.clip != null), Is.True);
            yield return Press(Key.Escape);
            float remaining = clock.Remaining;
            yield return new WaitForSecondsRealtime(.12f);
            Assert.That(clock.Remaining, Is.EqualTo(remaining));
            yield return Press(Key.Escape);
            clock.Tick(clock.Remaining - .04f);
            yield return Await(() => game.Session.Phase == ArticlePhase.TimeUp, "Clock did not end the level");
            Assert.That(VisibleText("Menu heading").text, Is.EqualTo("Time is up!"));
            yield return Press(Key.Enter);
            Assert.That(game.Session.Phase, Is.EqualTo(ArticlePhase.Playing));
            Assert.That(clock.Remaining, Is.GreaterThan(118f));
        }

        [UnityTest]
        public IEnumerator AllThreeMovingLevelsCanBeClearedWithRealShotsAndReplayed()
        {
            var trail = game.Session;
            int[] levelSizes = { 7, 10, 12 };
            float[] multipliers = { 1f, 1.2f, 1.5f };
            float firstSpeed = 0f;
            Assert.That(ArticleVocabulary.RoundCount, Is.EqualTo(levelSizes.Length));
            for (int round = 1; round <= ArticleVocabulary.RoundCount; round++)
            {
                Assert.That(trail.Round, Is.EqualTo(round));
                Assert.That(trail.RoundTotal, Is.EqualTo(levelSizes[round - 1]));
                Assert.That(trail.RoundCleared, Is.Zero);
                Assert.That(trail.RemainingHearts, Is.EqualTo(5));
                var lead = trail.Active[0];
                float before = lead.Distance;
                trail.Tick(1f);
                float travel = lead.Distance - before;
                Assert.That(travel, Is.GreaterThan(0), "Chain must move before the first shot");
                if (round == 1) firstSpeed = travel;
                Assert.That(travel / firstSpeed, Is.EqualTo(multipliers[round - 1]).Within(.005f));
                yield return null;
                var matched = new List<string>();
                yield return ClearWords(trail.RoundTotal, matched);
                Assert.That(matched, Is.EquivalentTo(ArticleVocabulary.ForRound(round).Select(entry => entry.Noun)));
                Assert.That(trail.Active.Count + trail.Pending, Is.Zero);
                Assert.That(trail.RoundCleared, Is.EqualTo(levelSizes[round - 1]));
                Assert.That(trail.RoundEscaped, Is.Zero);
                if (round < ArticleVocabulary.RoundCount)
                {
                    Assert.That(trail.Phase, Is.EqualTo(ArticlePhase.RoundClear));
                    yield return AdvanceFromVictory();
                }
                else
                {
                    Assert.That(trail.Phase, Is.EqualTo(ArticlePhase.Won));
                    Assert.That(trail.Cleared, Is.EqualTo(29));
                    yield return Await(() => SceneManager.GetActiveScene().name == "WinnerScene", "Winner scene did not open");
                    var final = UnityEngine.Object.FindFirstObjectByType<GardenWinner>();
                    Assert.That(final.GetComponentsInChildren<TMP_Text>().Any(t => t.text.Contains(trail.Score + " points")), Is.True);
                    yield return Press(Key.Enter);
                    yield return Await(() => SceneManager.GetActiveScene().name == "ArticleTrail", "Replay did not return to the garden");
                    game = UnityEngine.Object.FindFirstObjectByType<ArticleGame>();
                }
            }
            trail = game.Session;
            Assert.That(trail.Round, Is.EqualTo(1));
            Assert.That(trail.Phase, Is.EqualTo(ArticlePhase.Playing));
            Assert.That(trail.Cleared, Is.Zero);
            Assert.That(trail.Score, Is.Zero);
            Assert.That(trail.RemainingHearts, Is.EqualTo(5));
        }

        [UnityTest]
        public IEnumerator RightClickSwitchesOnFieldAndOnWordWhileLPlaysBareNoun()
        {
            var trail = game.Session;
            var word = NearestWord();
            Assert.That(game.Selected, Is.EqualTo(Article.A));
            yield return Click(new Vector2(85f, 275f), 2);
            Assert.That(game.Selected, Is.EqualTo(Article.An));
            yield return Click(ArticleRoad.Position(word.Distance), 2);
            Assert.That(game.Selected, Is.EqualTo(Article.A));
            Assert.That(game.LastHeard, Is.Null.Or.Empty);
            yield return Press(Key.L);
            if (trail.Game.Id == "articles") CheckSpeech(word, false);
            Assert.That(trail.RemainingHearts, Is.EqualTo(5));
            Assert.That(trail.RoundCleared, Is.Zero);
            yield return Click(new Vector2(295f, 601f));
            Assert.That(game.Selected, Is.EqualTo(Article.An));
            yield return Click(new Vector2(151f, 601f));
            Assert.That(game.Selected, Is.EqualTo(Article.A));

            yield return Click(new Vector2(1230f, 48f));
            Assert.That(trail.Phase, Is.EqualTo(ArticlePhase.Paused));
            float pausedAt = word.Distance;
            trail.Tick(15f);
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(word.Distance, Is.EqualTo(pausedAt));
            yield return Press(Key.Enter);
            Assert.That(trail.Phase, Is.EqualTo(ArticlePhase.Playing));
            yield return AnswerCorrectly(NearestWord());
        }

        [UnityTest]
        public IEnumerator WrongAnswerAddsPoolWordAndNextLevelStartsWithFiveHearts()
        {
            var trail = game.Session;
            yield return AnswerIncorrectly();
            Assert.That(trail.RoundTotal, Is.EqualTo(8));
            var matched = new List<string>();
            yield return ClearWords(7, matched);
            Assert.That(trail.Phase, Is.EqualTo(ArticlePhase.Playing));
            Assert.That(trail.Active.Count + trail.Pending, Is.EqualTo(1), "Victory skipped the penalty");
            yield return ClearWords(1, matched);
            var baseNouns = ArticleVocabulary.ForRound(1).Select(entry => entry.Noun);
            var extraNouns = matched.Except(baseNouns).ToList();
            Assert.That(extraNouns.Count, Is.EqualTo(1));
            Assert.That(ArticleVocabulary.PenaltyPool.Any(entry => entry.Noun == extraNouns[0]), Is.True);
            Assert.That(trail.Phase, Is.EqualTo(ArticlePhase.RoundClear));
            yield return WaitForMenu();
            yield return Click(new Vector2(80f, 255f));
            Assert.That(trail.Round, Is.EqualTo(1));
            Assert.That(trail.Phase, Is.EqualTo(ArticlePhase.RoundClear));
            yield return AdvanceFromVictory();
            Assert.That(trail.Round, Is.EqualTo(2));
            Assert.That(trail.RoundPenaltyWords, Is.Zero);
            Assert.That(trail.RemainingHearts, Is.EqualTo(5));
        }

        [UnityTest]
        public IEnumerator GateCostsOneHeartAndZeroHeartsRetriesCurrentLevel()
        {
            var trail = game.Session;
            yield return ClearWords(trail.RoundTotal);
            yield return AdvanceFromVictory();
            int checkpoint = trail.Score;
            int checkpointCleared = trail.Cleared;
            var escaping = trail.Active[0];
            int remaining = trail.Active.Count + trail.Pending;
            for (int step = 0; trail.RoundEscaped == 0 && step < 4000; step++) trail.Tick(.25f);
            yield return null;
            Assert.That(trail.RoundEscaped, Is.EqualTo(1));
            Assert.That(trail.RemainingHearts, Is.EqualTo(4));
            Assert.That(trail.Phase, Is.EqualTo(ArticlePhase.Playing));
            Assert.That(trail.Active.Any(word => word.Id == escaping.Id), Is.False);
            Assert.That(trail.Active.Count + trail.Pending, Is.EqualTo(remaining - 1));
            Assert.That(trail.Score, Is.EqualTo(checkpoint));
            yield return AnswerCorrectly(NearestWord());
            for (int mistake = 0; mistake < 4; mistake++) yield return AnswerIncorrectly();
            Assert.That(trail.RemainingHearts, Is.Zero);
            Assert.That(trail.Phase, Is.EqualTo(ArticlePhase.Escaped));
            yield return WaitForMenu();
            Assert.That(VisibleText("Menu heading").text, Is.EqualTo("Game Over"));
            yield return Click(new Vector2(640f, 480f));
            Assert.That(trail.Phase, Is.EqualTo(ArticlePhase.Playing));
            Assert.That(trail.Round, Is.EqualTo(2));
            Assert.That(trail.RemainingHearts, Is.EqualTo(5));
            Assert.That(trail.RoundPenaltyWords, Is.Zero);
            Assert.That(trail.RoundEscaped, Is.Zero);
            Assert.That(trail.Score, Is.EqualTo(checkpoint));
            Assert.That(trail.Cleared, Is.EqualTo(checkpointCleared));
        }
    }
}
