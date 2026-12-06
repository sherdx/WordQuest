using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace WordQuest.Meadow
{
    public sealed class GardenMenu : MonoBehaviour
    {
        [SerializeField] private Sprite garden, pip;
        [SerializeField] private TMP_FontAsset font;
        private static readonly Color Paper = new Color32(255, 248, 223, 255);
        private static readonly Color[] CardColors =
        {
            new Color32(254, 202, 110, 255), new Color32(152, 221, 180, 255),
            new Color32(129, 218, 247, 255), new Color32(248, 183, 194, 255),
            new Color32(212, 189, 246, 255)
        };

        private RectTransform board, page;
        private TrailView text;
        private int gameIndex = -1;
        private bool opening;
        private int width, height;

        private void Awake()
        {
            text = new TrailView(font, null, null);
            var canvas = GetComponentInParent<Canvas>();
            board = TrailView.Rect(canvas.transform, "Garden layout", 0, 0, 1280, 720);
            board.anchorMin = board.anchorMax = new Vector2(.5f, .5f);
            Resize();
            TrailView.Image(board, "Garden panorama", garden, 640, 360, 1280, 720);
            TrailView.Image(board, "Soft shade", null, 640, 360, 1280, 720).color = new Color32(29, 43, 48, 86);
            Show(GrammarProgress.MenuGame);
        }

        private void Resize()
        {
            width = Screen.width;
            height = Screen.height;
            board.localScale = Vector3.one * Mathf.Min(width / 1280f, height / 720f);
        }

        private void Update()
        {
            if (Screen.width != width || Screen.height != height) Resize();
            if (!opening && gameIndex >= 0 && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                Show(-1);
        }

        private void Show(int index)
        {
            gameIndex = index;
            if (page)
            {
                page.gameObject.SetActive(false);
                Destroy(page.gameObject);
            }
            page = TrailView.Rect(board, "Garden selection", 640, 360, 1280, 720);
            Card(page, "Heading paper", 640, 116, 660, 150, Paper);
            var greeting = TrailView.Image(page, "Pip", pip, 333, 104, 128, 132);
            greeting.preserveAspect = true;
            if (index < 0)
            {
                text.Text(page, "Title", "Pip's Word Garden", 664, 95, 520, 54, 44, TrailView.Ink);
                text.Text(page, "Instruction", "Choose a grammar game", 664, 151, 520, 33, 24, TrailView.Ink);
                for (int i = 0; i < GrammarCatalog.Games.Count; i++) GameCard(i);
                Debug.Log("GRAMMAR MENU TOPICS");
                return;
            }

            var game = GrammarCatalog.Games[index];
            text.Text(page, "Title", game.Title, 667, 94, 520, 54, 39, TrailView.Ink);
            text.Text(page, "Instruction", game.Description, 667, 151, 520, 33, 24, TrailView.Ink);
            Button(page, "All games", 153, 89, 194, 59, Paper, () => Show(-1));
            for (int i = 0; i < game.Levels.Count; i++) LevelCard(game, i + 1);
            Debug.Log($"GRAMMAR MENU LEVELS {game.Id} completed={GrammarProgress.Completed(game)}");
        }

        private void GameCard(int index)
        {
            var game = GrammarCatalog.Games[index];
            float x = index < 3 ? 249 + 391 * index : 444 + 391 * (index - 3);
            float y = index < 3 ? 323 : 539;
            var card = Card(page, game.Title, x, y, 351, 187, Paper);
            var badge = ArticleHudShape.Make(card, "Topic icon", ArticleHudShape.Form.Panel, 175.5f, 37, 128, 41, CardColors[index]);
            text.Text(badge.transform, "Icon", game.Icon, 64, 20.5f, 112, 36, 20, TrailView.Ink);
            text.Text(card, "Topic", game.Title, 175.5f, 84, 325, 41, 28, TrailView.Ink);
            text.Text(card, "Goal", game.Description, 175.5f, 121, 333, 30, 17, TrailView.Ink);
            int completed = GrammarProgress.Completed(game);
            text.Text(card, "Progress", $"{completed} / 3 complete", 175.5f, 157, 320, 34, 19, TrailView.Ink);
            Wire(card, () => Show(index));
        }

        private void LevelCard(GrammarGame game, int level)
        {
            bool unlocked = GrammarProgress.IsUnlocked(game, level);
            bool completed = GrammarProgress.Completed(game) >= level;
            Color art = unlocked ? CardColors[gameIndex] : (Color)new Color32(225, 228, 223, 255);
            var card = Card(page, "Level " + level, 263 + (level - 1) * 377, 390, 335, 285, art);
            text.Text(card, "Level", "Level " + level, 167.5f, 55, 304, 55, 37, TrailView.Ink);
            text.Text(card, "Difficulty", level == 1 ? "Easy" : level == 2 ? "Medium" : "Hard",
                167.5f, 106, 305, 35, 25, TrailView.Ink);
            var title = text.Text(card, "Lesson", game.Levels[level - 1].Title, 167.5f, 158, 293, 55, 22, TrailView.Ink);
            title.textWrappingMode = TextWrappingModes.Normal;
            if (unlocked)
            {
                Button(card, completed ? "Play again" : "Play", 167.5f, 229, 203, 56, Paper, () =>
                {
                    if (opening) return;
                    opening = true;
                    GrammarProgress.StartGame(gameIndex, level);
                });
            }
            else text.Text(card, "Locked", "Unlocks after Level " + (level - 1), 167.5f, 229, 305, 54, 20, TrailView.Ink);
        }

        private static RectTransform Card(Transform parent, string name, float x, float y, float width, float height, Color color)
        {
            var root = TrailView.Rect(parent, name, x, y, width, height);
            ArticleHudShape.Make(root, "Shadow", ArticleHudShape.Form.Panel, width / 2, height / 2 + 5, width, height, new Color32(38, 37, 56, 125));
            ArticleHudShape.Make(root, "Outline", ArticleHudShape.Form.Panel, width / 2, height / 2, width, height, TrailView.Ink);
            var face = ArticleHudShape.Make(root, "Paper", ArticleHudShape.Form.Panel, width / 2,
                height / 2, width - 6, height - 6, color);
            face.raycastTarget = false;
            return root;
        }

        private void Button(Transform parent, string label, float x, float y, float width, float height,
            Color color, UnityEngine.Events.UnityAction click)
        {
            var card = Card(parent, label, x, y, width, height, color);
            text.Text(card, "Label", label, width / 2, height / 2, width - 12, height - 8, 25, TrailView.Ink);
            Wire(card, click);
        }

        private static void Wire(RectTransform card, UnityEngine.Events.UnityAction click)
        {
            var hitArea = card.gameObject.AddComponent<Image>();
            hitArea.color = Color.clear;
            var button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = card.Find("Paper").GetComponent<Graphic>();
            button.onClick.AddListener(click);
        }
    }
}
