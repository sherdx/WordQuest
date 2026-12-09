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

        public static IEnumerator Open(Scene gameScene, int score, int words, int hearts)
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
                winner.result.text = $"{score} points   •   {words} words   •   {hearts} hearts";
                break;
            }
            SceneManager.UnloadSceneAsync(gameScene);
        }

        private void Start() => playAgain.onClick.AddListener(Replay);
        private void Update()
        {
            var keys = Keyboard.current;
            if (keys != null && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)) Replay();
        }
        private void Replay()
        {
            if (restarting) return;
            restarting = true;
            SceneManager.LoadSceneAsync("ArticleTrail");
        }
    }
}
