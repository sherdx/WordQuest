using System;
using System.Collections.Generic;
using System.Linq;

namespace WordQuest.Meadow
{
    public enum Article
    {
        A, An, Singular, Plural, He, She, It, They, I, You, We,
        In, On, Under, Behind, NextTo, Between, InFrontOf, Am, Is, Are
    }
    public enum ArticlePhase { Playing, Paused, RoundClear, Won, Escaped, TimeUp }
    public enum ArticleHit { Ignore, Correct, Wrong }

    public sealed class ArticleWord
    {
        public int Id { get; }
        public string Noun { get; }
        public Article Expected { get; }
        public string CardLabel { get; }
        public float Distance { get; internal set; }

        internal ArticleWord(int id, ArticleVocabularyEntry entry, float distance)
        {
            Id = id;
            Noun = entry.Noun;
            Expected = entry.Expected;
            CardLabel = entry.CardLabel;
            Distance = distance;
        }
    }

    public sealed class ArticleTrail
    {
        public const int StartingHearts = 5;
        public const int HeartsPerRound = StartingHearts;
        public const int TotalWords = 29;
        public const float MinimumSpacing = 112f;
        private const float SpawnInterval = 1.2f;
        private static readonly int[] FirstFormation = { 0, 2, 4 };
        private static readonly int[] LaterFormation = { 0, 1, 3, 4 };

        private readonly List<ArticleWord> words = new List<ArticleWord>();
        private readonly Queue<ArticleVocabularyEntry> queue = new Queue<ArticleVocabularyEntry>();
        private int nextId;
        private int penaltyIndex;
        private int scoreCheckpoint;
        private int clearedCheckpoint;
        private float spawnDelay;
        private ArticleLevel level;
        public GrammarGame Game { get; }
        public IReadOnlyList<Article> Options => level.Options;
        public IReadOnlyList<ArticleVocabularyEntry> Penalties => level.Penalties ?? ArticleVocabulary.PenaltiesForRound(Round);

        public float BaseSpeed { get; }
        public float CurrentSpeed => BaseSpeed * level.SpeedMultiplier;
        public IReadOnlyList<ArticleWord> Active { get; }
        public int Pending => queue.Count;
        public int Round { get; private set; }
        public string RoundTitle => level.Title;
        public string RoundLearningCue => level.LearningCue;
        public int RoundPenaltyWords { get; private set; }
        public int RoundEscaped { get; private set; }
        public int RoundTotal => level.Words.Count + RoundPenaltyWords;
        public int RoundCleared => RoundTotal - words.Count - queue.Count;
        public int Score { get; private set; }
        public int Cleared { get; private set; }
        public int RemainingHearts { get; private set; }
        public int Streak { get; private set; }
        public int LastAward { get; private set; }
        public bool Started { get; private set; }
        public ArticlePhase Phase { get; private set; }

        public ArticleTrail(float baseSpeed = 7f)
            : this(GrammarCatalog.Games[0], 1, baseSpeed) { }

        public ArticleTrail(GrammarGame game, int startingLevel = 1, float baseSpeed = 7f)
        {
            Game = game ?? throw new ArgumentNullException(nameof(game));
            if (startingLevel < 1 || startingLevel > Game.Levels.Count)
                throw new ArgumentOutOfRangeException(nameof(startingLevel));
            if (baseSpeed <= 0f || float.IsNaN(baseSpeed) || float.IsInfinity(baseSpeed))
                throw new ArgumentOutOfRangeException(nameof(baseSpeed));
            BaseSpeed = baseSpeed;
            Active = words.AsReadOnly();
            RemainingHearts = StartingHearts;
            Begin(startingLevel);
        }

        private void Begin(int round)
        {
            Round = round;
            level = Game.Levels[round - 1];
            RemainingHearts = StartingHearts;
            words.Clear();
            queue.Clear();
            foreach (var entry in level.Words)
                queue.Enqueue(entry);
            foreach (int marker in round == 1 ? FirstFormation : LaterFormation)
                Spawn(ArticleRoad.OpeningDistance(marker));
            scoreCheckpoint = Score;
            clearedCheckpoint = Cleared;
            penaltyIndex = 0;
            spawnDelay = SpawnInterval;
            RoundPenaltyWords = 0;
            RoundEscaped = 0;
            Streak = 0;
            LastAward = 0;
            Phase = ArticlePhase.Playing;
            Started = true;
        }

        private void Spawn(float distance)
        {
            words.Add(new ArticleWord(++nextId, queue.Dequeue(), distance));
        }

        // Existing input drivers may signal the first shot. The trail already moves at level start.
        public void StartShot()
        {
            if (Phase == ArticlePhase.Playing)
                Started = true;
        }

        public void Tick(float dt)
        {
            if (Phase != ArticlePhase.Playing || dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt))
                return;
            while (dt > 0f && Phase == ArticlePhase.Playing)
            {
                float step = Math.Min(dt, .125f);
                dt -= step;
                float speed = CurrentSpeed;
                for (int i = 0; i < words.Count; i++)
                {
                    var word = words[i];
                    word.Distance += speed * step;
                    if (i == 0) continue;
                    float gap = Math.Max(0f, words[i - 1].Distance - word.Distance - MinimumSpacing);
                    float catchUp = Math.Min(speed * .35f, gap * .06f);
                    word.Distance += Math.Min(gap, catchUp * step);
                }

                while (words.Count > 0 && words[0].Distance >= ArticleRoad.Length)
                {
                    words.RemoveAt(0);
                    RoundEscaped++;
                    LoseHeart();
                    if (Phase == ArticlePhase.Escaped) return;
                }
                ResolveEmptyTrail();
                if (Phase != ArticlePhase.Playing) return;
                spawnDelay = Math.Max(0f, spawnDelay - step);
                if (queue.Count > 0 && words.Count < 3 + Round && spawnDelay <= 0f &&
                    words[words.Count - 1].Distance >= MinimumSpacing)
                {
                    Spawn(0f);
                    spawnDelay = SpawnInterval;
                }
            }
        }

        private void LoseHeart()
        {
            Streak = 0;
            LastAward = 0;
            RemainingHearts--;
            if (RemainingHearts == 0)
                Phase = ArticlePhase.Escaped;
        }

        private void ResolveEmptyTrail()
        {
            if (words.Count != 0) return;
            if (queue.Count > 0)
            {
                Spawn(0f);
                spawnDelay = SpawnInterval;
                return;
            }
            Phase = Round == Game.Levels.Count ? ArticlePhase.Won : ArticlePhase.RoundClear;
        }

        public ArticleHit Hit(int id, Article shot)
        {
            if (Phase != ArticlePhase.Playing || !Options.Contains(shot))
                return ArticleHit.Ignore;
            for (int i = 0; i < words.Count; i++)
            {
                var word = words[i];
                if (word.Id != id) continue;
                if (word.Expected != shot)
                {
                    var pool = Penalties;
                    int slot = words.Count;
                    float distance = words[slot - 1].Distance - MinimumSpacing;
                    if (distance < 0)
                    {
                        do
                        {
                            slot--;
                            distance = words[slot].Distance + MinimumSpacing;
                        } while (slot > 0 && words[slot - 1].Distance < distance + MinimumSpacing);
                    }
                    words.Insert(slot, new ArticleWord(++nextId, pool[penaltyIndex], distance));
                    penaltyIndex = (penaltyIndex + 1) % pool.Count;
                    RoundPenaltyWords++;
                    LoseHeart();
                    return ArticleHit.Wrong;
                }

                words.RemoveAt(i);
                Streak++;
                LastAward = 100 + 25 * Math.Min(Streak - 1, 4);
                Score += LastAward;
                Cleared++;
                ResolveEmptyTrail();
                return ArticleHit.Correct;
            }
            return ArticleHit.Ignore;
        }

        public void Expire()
        {
            if (Phase == ArticlePhase.Playing) Phase = ArticlePhase.TimeUp;
        }

        public void TogglePause()
        {
            if (Phase == ArticlePhase.Playing) Phase = ArticlePhase.Paused;
            else if (Phase == ArticlePhase.Paused) Phase = ArticlePhase.Playing;
        }

        public void Continue()
        {
            switch (Phase)
            {
                case ArticlePhase.Paused:
                    Phase = ArticlePhase.Playing;
                    break;
                case ArticlePhase.RoundClear:
                    Begin(Round + 1);
                    break;
                case ArticlePhase.TimeUp:
                case ArticlePhase.Escaped:
                    Score = scoreCheckpoint;
                    Cleared = clearedCheckpoint;
                    RemainingHearts = StartingHearts;
                    Begin(Round);
                    break;
                case ArticlePhase.Won:
                    Score = 0;
                    Cleared = 0;
                    penaltyIndex = 0;
                    RemainingHearts = StartingHearts;
                    Begin(1);
                    break;
            }
        }
    }
}
