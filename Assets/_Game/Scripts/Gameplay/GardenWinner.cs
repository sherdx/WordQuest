using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace WordQuest.Meadow
{
    public sealed class GardenWinner : MonoBehaviour
    {
        [SerializeField] private TMP_Text result;
        [SerializeField] private Button playAgain;
        private bool restarting;

        public static IEnumerator Open(Scene gameScene, string topic, int score, int words, int hearts)
        {
            foreach (var root in gameScene.GetRootGameObjects())
                foreach (var listener in root.GetComponentsInChildren<AudioListener>())
                    listener.enabled = false;
            yield return SceneManager.LoadSceneAsync("WinnerScene", LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByName("WinnerScene");
            SceneManager.SetActiveScene(scene);
            foreach (var root in scene.GetRootGameObjects())
            {
                var winner = root.GetComponentInChildren<GardenWinner>(true);
                if (!winner) continue;
                var title = winner.transform.Find("Victory heading").GetComponent<TMP_Text>();
                title.text = "Game Completed!";
                winner.result.text = $"{topic}\n{score} points   •   {words} matches   •   {hearts} hearts";
                break;
            }
            SceneManager.UnloadSceneAsync(gameScene);
        }

        private void Start()
        {
            var replay = (RectTransform)playAgain.transform;
            TrailView.Place(replay, new Vector2(163f, 318f));
            var games = Instantiate(playAgain, transform);
            games.name = "All games";
            TrailView.Place((RectTransform)games.transform, new Vector2(436f, 318f));
            games.GetComponentInChildren<TMP_Text>().text = "All games";
            games.onClick.AddListener(GoToMenu);
            playAgain.onClick.AddListener(Replay);
            result.textWrappingMode = TextWrappingModes.Normal;
            result.rectTransform.sizeDelta = new Vector2(550f, 75f);
        }
        private void GoToMenu()
        {
            if (restarting) return;
            restarting = true;
            GrammarProgress.ShowMenu();
        }
        private void Update()
        {
            var keys = Keyboard.current;
            if (keys != null && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)) Replay();
        }
        private void Replay()
        {
            if (restarting) return;
            restarting = true;
            GrammarProgress.Replay();
        }
    }
}
