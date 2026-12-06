using UnityEngine;
using UnityEngine.SceneManagement;

namespace WordQuest.Meadow
{
    public static class GrammarProgress
    {
        public const string MenuScene = "GardenMenu";
        public const string PlayScene = "ArticleTrail";
        private static int selectedGame;
        private static int startingLevel = 1;
        private static bool startRequested;
        public static int MenuGame { get; private set; } = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSelection()
        {
            selectedGame = 0;
            startingLevel = 1;
            startRequested = false;
            MenuGame = -1;
        }

        private static string Key(GrammarGame game) => "wordquest.grammar." + game.Id + ".completed";
        public static int Completed(GrammarGame game) => Mathf.Clamp(PlayerPrefs.GetInt(Key(game)), 0, game.Levels.Count);
        public static bool IsUnlocked(GrammarGame game, int level) =>
            level >= 1 && level <= game.Levels.Count && level <= Completed(game) + 1;

        public static void MarkComplete(GrammarGame game, int level)
        {
            if (!IsUnlocked(game, level) || level <= Completed(game)) return;
            PlayerPrefs.SetInt(Key(game), level);
            PlayerPrefs.Save();
        }

        public static void StartGame(int game, int level)
        {
            if (startRequested || game < 0 || game >= GrammarCatalog.Games.Count
                || !IsUnlocked(GrammarCatalog.Games[game], level)) return;
            selectedGame = game;
            startingLevel = level;
            startRequested = true;
            SceneManager.LoadSceneAsync(PlayScene);
        }

        public static ArticleTrail CreateTrail()
        {
            if (!startRequested)
            {
                selectedGame = 0;
                return new ArticleTrail();
            }
            startRequested = false;
            return new ArticleTrail(GrammarCatalog.Games[selectedGame], startingLevel);
        }

        public static void ShowMenu(int game = -1)
        {
            MenuGame = game;
            SceneManager.LoadSceneAsync(MenuScene);
        }

        public static void Replay()
        {
            StartGame(selectedGame, 1);
        }
    }
}
