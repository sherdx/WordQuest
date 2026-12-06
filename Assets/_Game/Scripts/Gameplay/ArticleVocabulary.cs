using System;
using System.Collections.Generic;
using System.Linq;

namespace WordQuest.Meadow
{
    public sealed class ArticleVocabularyEntry
    {
        public string Noun { get; }
        public Article Expected { get; }
        public string VoiceKey { get; }
        public string CardLabel { get; }
        public string WordFileName => VoiceKey + "Word.wav";
        public string PhraseFileName => VoiceKey + "Phrase.wav";

        internal ArticleVocabularyEntry(string noun, Article expected, string voiceKey, string cardLabel = null)
        {
            Noun = noun;
            Expected = expected;
            VoiceKey = voiceKey;
            CardLabel = cardLabel ?? noun;
        }
    }

    public sealed class ArticleLevel
    {
        public string Title { get; }
        public string LearningCue { get; }
        public float SpeedMultiplier { get; }
        public IReadOnlyList<ArticleVocabularyEntry> Words { get; }
        public IReadOnlyList<Article> Options { get; }
        public IReadOnlyList<ArticleVocabularyEntry> Penalties { get; }

        internal ArticleLevel(string title, string learningCue, float speedMultiplier, params ArticleVocabularyEntry[] words)
            : this(title, learningCue, speedMultiplier, new[] { Article.A, Article.An }, words, null) { }

        internal ArticleLevel(string title, string learningCue, float speedMultiplier, Article[] options,
            ArticleVocabularyEntry[] words, ArticleVocabularyEntry[] penalties)
        {
            Title = title;
            LearningCue = learningCue;
            SpeedMultiplier = speedMultiplier;
            Words = Array.AsReadOnly(words);
            Options = Array.AsReadOnly(options);
            Penalties = penalties == null ? null : Array.AsReadOnly(penalties);
        }
    }

    public static class ArticleVocabulary
    {
        private static readonly ArticleVocabularyEntry Girl = new ArticleVocabularyEntry("girl", Article.A, "Girl");
        private static readonly ArticleLevel[] Levels =
        {
            new ArticleLevel("Garden Friends", "Say the word, then choose a or an.", 1f,
                new ArticleVocabularyEntry("fan", Article.A, "Fan"),
                new ArticleVocabularyEntry("dog", Article.A, "Dog"),
                new ArticleVocabularyEntry("orange", Article.An, "Orange"),
                new ArticleVocabularyEntry("book", Article.A, "Book"),
                new ArticleVocabularyEntry("apple", Article.An, "Apple"),
                new ArticleVocabularyEntry("hen", Article.A, "Hen"),
                new ArticleVocabularyEntry("egg", Article.An, "Egg")),
            new ArticleLevel("Around the House", "Listen for the first sound.", 1.2f,
                new ArticleVocabularyEntry("elephant", Article.An, "Elephant"),
                new ArticleVocabularyEntry("umbrella", Article.An, "Umbrella"),
                new ArticleVocabularyEntry("window", Article.A, "Window"),
                new ArticleVocabularyEntry("door", Article.A, "Door"),
                new ArticleVocabularyEntry("table", Article.A, "Table"),
                new ArticleVocabularyEntry("pencil", Article.A, "Pencil"),
                new ArticleVocabularyEntry("ant", Article.An, "Ant"),
                Girl,
                new ArticleVocabularyEntry("cup", Article.A, "Cup"),
                new ArticleVocabularyEntry("star", Article.A, "Star")),
            new ArticleLevel("Out and About", "A word can sound different from its first letter.", 1.5f,
                new ArticleVocabularyEntry("uniform", Article.A, "Uniform"),
                new ArticleVocabularyEntry("ruler", Article.A, "Ruler"),
                new ArticleVocabularyEntry("insect", Article.An, "Insect"),
                new ArticleVocabularyEntry("bowl", Article.A, "Bowl"),
                new ArticleVocabularyEntry("stove", Article.A, "Stove"),
                new ArticleVocabularyEntry("fork", Article.A, "Fork"),
                new ArticleVocabularyEntry("plate", Article.A, "Plate"),
                new ArticleVocabularyEntry("beach", Article.A, "Beach"),
                new ArticleVocabularyEntry("teacher", Article.A, "Teacher"),
                new ArticleVocabularyEntry("flower", Article.A, "Flower"),
                new ArticleVocabularyEntry("class", Article.A, "Class"),
                new ArticleVocabularyEntry("ostrich", Article.An, "Ostrich"))
        };

        public static IReadOnlyList<ArticleVocabularyEntry> PenaltyPool { get; } = Array.AsReadOnly(new[]
        {
            new ArticleVocabularyEntry("boy", Article.A, "Boy"),
            new ArticleVocabularyEntry("eye", Article.An, "Eye"),
            Girl,
            new ArticleVocabularyEntry("arm", Article.An, "Arm"),
            new ArticleVocabularyEntry("tree", Article.A, "Tree"),
            new ArticleVocabularyEntry("owl", Article.An, "Owl"),
            new ArticleVocabularyEntry("fish", Article.A, "Fish"),
            new ArticleVocabularyEntry("onion", Article.An, "Onion"),
            new ArticleVocabularyEntry("hat", Article.A, "Hat")
        });

        private static readonly IReadOnlyList<ArticleVocabularyEntry> SecondPenalties =
            Array.AsReadOnly(new[] { PenaltyPool[2], PenaltyPool[3], PenaltyPool[4], PenaltyPool[5] });
        private static readonly IReadOnlyList<ArticleVocabularyEntry> ThirdPenalties =
            Array.AsReadOnly(new[] { PenaltyPool[6], PenaltyPool[7], PenaltyPool[8], PenaltyPool[0] });

        public static IReadOnlyList<ArticleVocabularyEntry> PenaltiesForRound(int round)
        {
            if (round == 2) return SecondPenalties;
            if (round == 3) return ThirdPenalties;
            return PenaltyPool;
        }

        public static int RoundCount => Levels.Length;
        public static IReadOnlyList<ArticleVocabularyEntry> All { get; } =
            Levels.SelectMany(level => level.Words).Concat(PenaltyPool).Distinct().ToList().AsReadOnly();

        public static ArticleLevel GetLevel(int round)
        {
            if (round < 1 || round > Levels.Length)
                throw new ArgumentOutOfRangeException(nameof(round));
            return Levels[round - 1];
        }

        public static IReadOnlyList<ArticleVocabularyEntry> ForRound(int round) => GetLevel(round).Words;
    }
}
