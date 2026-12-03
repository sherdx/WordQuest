using System;
using UnityEngine;

namespace WordQuest.Meadow
{
    public enum TrailPhase { Playing, Paused, RoundClear, Won, Escaped }
    public enum HitResult { Ignore, Mismatch, Inserted, Spelled }

    public sealed class TrailWord
    {
        public readonly string Text;
        public readonly string Clue;
        public readonly int Picture;
        public readonly int Palette;
        public float CenterX { get; internal set; }
        private int blanks;

        public TrailWord(string text, string clue, int picture, int palette, float center, int blanks)
        {
            Text = text;
            Clue = clue;
            Picture = picture;
            Palette = palette;
            CenterX = center;
            this.blanks = blanks;
        }

        public bool IsBlank(int i) => (blanks & (1 << i)) != 0;
        public bool Complete => blanks == 0;
        public int NextGap => IsBlank(0) ? 0 : IsBlank(1) ? 1 : IsBlank(2) ? 2 : -1;
        internal void Fill(int slot) => blanks &= ~(1 << slot);
    }

    public sealed class SpellingTrail
    {
        public const int TotalWords = 6;
        public const float Spacing = 52f;
        public const float TunnelX = 1159f;
        public int Round { get; private set; }
        public int Score { get; private set; }
        public int Spelled { get; private set; }
        public bool Started { get; private set; }
        public TrailPhase Phase { get; private set; }
        public TrailWord[] Words { get; private set; }
        public char Loaded { get; private set; }

        private static TrailWord[] MakeWords(int round)
        {
            switch (round)
            {
                case 1: return new[] {
                    new TrailWord("CAT", "A cat says meow.", 0, 0, 710, 2),
                    new TrailWord("DOG", "A dog says woof.", 1, 1, 356, 2) };
                case 2: return new[] {
                    new TrailWord("SUN", "The sun lights the sky.", 2, 2, 710, 1),
                    new TrailWord("HEN", "A hen lays eggs.", 3, 3, 356, 4) };
                default: return new[] {
                    new TrailWord("PIG", "A pig has a snout.", 4, 3, 710, 5),
                    new TrailWord("FOX", "A fox has a bushy tail.", 5, 2, 356, 3) };
            }
        }

        public SpellingTrail() => Begin(1);

        private void Begin(int round)
        {
            Round = round;
            Words = MakeWords(round);
            Loaded = Words[0].Text[Words[0].NextGap];
            Phase = TrailPhase.Playing;
            Started = false;
        }

        private int scoreAtRoundStart;
        private int wordsAtRoundStart;

        public void Continue()
        {
            if (Phase == TrailPhase.RoundClear)
            {
                scoreAtRoundStart = Score;
                wordsAtRoundStart = Spelled;
                Begin(Round + 1);
            }
            else if (Phase == TrailPhase.Escaped)
            {
                Score = scoreAtRoundStart;
                Spelled = wordsAtRoundStart;
                Begin(Round);
            }
            else if (Phase == TrailPhase.Won)
            {
                Score = scoreAtRoundStart = Spelled = wordsAtRoundStart = 0;
                Begin(1);
            }
            else if (Phase == TrailPhase.Paused)
                Phase = TrailPhase.Playing;
        }

        public void TogglePause()
        {
            if (Phase == TrailPhase.Playing) Phase = TrailPhase.Paused;
            else if (Phase == TrailPhase.Paused) Phase = TrailPhase.Playing;
        }

        public void StartShot()
        {
            if (Phase == TrailPhase.Playing) Started = true;
        }

        public bool Select(char letter)
        {
            if (Phase != TrailPhase.Playing) return false;
            foreach (var word in Words)
                if (!word.Complete && word.Text[word.NextGap] == letter)
                {
                    Loaded = letter;
                    return true;
                }
            return false;
        }

        public void Cycle()
        {
            foreach (var word in Words)
                if (!word.Complete && word.Text[word.NextGap] != Loaded && Select(word.Text[word.NextGap]))
                    return;
        }

        public void Tick(float seconds)
        {
            if (!Started || Phase != TrailPhase.Playing) return;
            foreach (var word in Words)
            {
                if (word.Complete) continue;
                word.CenterX += seconds * (6 + Round * 2);
                if (word.CenterX + Spacing >= TunnelX) Phase = TrailPhase.Escaped;
            }
        }

        public HitResult Hit(int index, int slot, char projectile)
        {
            if (Phase != TrailPhase.Playing || index < 0 || index >= Words.Length) return HitResult.Ignore;
            var word = Words[index];
            if (word.Complete || slot < 0 || slot >= word.Text.Length) return HitResult.Ignore;
            int gap = word.NextGap;
            if (word.Text[gap] != projectile || (word.IsBlank(slot) && slot != gap)) return HitResult.Mismatch;
            word.Fill(gap);
            if (word.Complete)
            {
                Spelled++;
                Score += 100;
            }
            if (!word.Complete) Loaded = word.Text[word.NextGap];
            else
            {
                var remaining = Array.Find(Words, w => !w.Complete);
                if (remaining == null) Phase = Round == 3 ? TrailPhase.Won : TrailPhase.RoundClear;
                else Loaded = remaining.Text[remaining.NextGap];
            }
            return word.Complete ? HitResult.Spelled : HitResult.Inserted;
        }

        // Coordinates follow the painted road, measured on the 1280 x 720 board.
        static readonly Vector2[] Road = {
            new Vector2(0,342), new Vector2(70,342), new Vector2(145,332),
            new Vector2(240,296), new Vector2(323,271), new Vector2(400,264),
            new Vector2(480,270), new Vector2(560,290), new Vector2(652,323),
            new Vector2(748,350), new Vector2(840,361), new Vector2(924,358),
            new Vector2(1015,342), new Vector2(1090,330), new Vector2(TunnelX,319)
        };

        internal static int WaypointCount => Road.Length;
        internal static Vector2 Waypoint(int index) => Road[index];

        public static Vector2 SlotPosition(TrailWord word, int slot)
        {
            float x = word.CenterX + (slot - 1) * Spacing;
            for (int i = 1; i < Road.Length; i++)
                if (x <= Road[i].x)
                    return new Vector2(x, Mathf.Lerp(Road[i-1].y, Road[i].y, Mathf.InverseLerp(Road[i-1].x, Road[i].x, x)));
            return new Vector2(x, Road[Road.Length-1].y);
        }
    }
}
