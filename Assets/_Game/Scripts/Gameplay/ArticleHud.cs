using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WordQuest.Meadow
{
    public sealed class ArticleHud
    {
        private static readonly Color Ink = new Color32(55, 41, 70, 255);
        private static readonly Color Plum = new Color32(96, 58, 99, 255);
        private static readonly Color Berry = new Color32(167, 39, 88, 255);
        private static readonly Color Pink = new Color32(255, 161, 183, 255);
        private static readonly Color Sky = new Color32(91, 190, 255, 255);
        private static readonly Color Orange = new Color32(255, 166, 81, 255);
        private static readonly Color Lilac = new Color32(213, 191, 246, 255);
        private static readonly Color Mint = new Color32(157, 227, 173, 255);
        private static readonly Color Honey = new Color32(255, 204, 94, 255);
        private static readonly Color Parchment = new Color32(255, 248, 219, 255);
        private static readonly Color Milk = new Color32(255, 253, 241, 255);
        private static readonly Color Shade = new Color32(58, 40, 65, 108);

        private static readonly Vector2 FirstChoice = new Vector2(151, 601);
        private static readonly Vector2 SecondChoice = new Vector2(295, 601);
        private const float ChoiceRadius = 53f;
        private static readonly Rect PauseBounds = new Rect(1202, 20, 56, 56);
        private static readonly Rect ActionBounds = new Rect(480, 448, 320, 64);

        private readonly TrailView ui;
        private readonly RectTransform menu;
        private readonly TextMeshProUGUI level, progress, points, heartCount, feedback;
        private readonly TextMeshProUGUI menuTitle, menuMessage, menuScore, menuButton;
        private readonly ArticleHudShape[] heartFill = new ArticleHudShape[ArticleTrail.HeartsPerRound];
        private static readonly Color[] ChoiceFaces = { Sky, Orange, Mint, Lilac };
        private readonly Choice[] choices = new Choice[4];
        private readonly RectTransform promptPanel;
        private readonly TextMeshProUGUI fullPrompt;
        private int choiceCount;
        private bool isArticleLesson;
        private static readonly Rect GamesBounds = new Rect(520f, 521f, 240f, 41f);
        private int lastRound = -1, lastRemaining = -1, lastPoints = -1, lastHearts = -1;
        private string roundName = "";

        private sealed class Choice
        {
            public RectTransform Root, Ring, Check;
            public TextMeshProUGUI Label;

            public void Select(bool selected)
            {
                Ring.gameObject.SetActive(selected);
                Check.gameObject.SetActive(selected);
            }
        }

        public ArticleHud(RectTransform board, TrailView ui, Sprite mascot, TextMeshProUGUI scoreLabel)
        {
            this.ui = ui;

            var lesson = Sticker(board, "Level sticker", 192, 51, 346, 74, Parchment);
            Flower(lesson, 33, 37, 40);
            level = Text(lesson, "Current level", "", 60, 25, 273, 36, 25, Ink);
            AutoSize(level, 15);
            progress = Text(lesson, "Level progress", "", 61, 54, 259, 24, 17, Plum);

            points = scoreLabel;
            var lives = Sticker(board, "Heart sticker", 1080, 48, 219, 62, Parchment);
            heartCount = ui.Text(lives, "Heart count", "", 109.5f, 15, 192, 21, 15, Plum);
            for (int i = 0; i < heartFill.Length; i++)
            {
                float x = 109.5f + (i - (heartFill.Length - 1) / 2f) * 35f;
                Shape(lives, "Heart outline", ArticleHudShape.Form.Heart, x, 41, 29, 26, Ink);
                Shape(lives, "Empty heart", ArticleHudShape.Form.Heart, x, 41, 23, 20, Milk);
                heartFill[i] = Shape(lives, "Full heart " + (i + 1), ArticleHudShape.Form.Heart, x, 41, 23, 20, Pink);
            }
            var pause = Sticker(board, "Pause", PauseBounds.center.x, PauseBounds.center.y, 56, 56, Lilac);
            Shape(pause, "Pause left", ArticleHudShape.Form.Panel, 22, 28, 7, 23, Ink);
            Shape(pause, "Pause right", ArticleHudShape.Form.Panel, 35, 28, 7, 23, Ink);

            for (int i = 0; i < choices.Length; i++)
                choices[i] = MakeChoice(board, FirstChoice, "Choice " + (i + 1), ChoiceFaces[i], Plum);
            var switchHint = Sticker(board, "Article control", 223, 670, 236, 34, Parchment, false);
            Mouse(switchHint, 22, 17);
            Text(switchHint, "Switching instruction", "Right-click to switch", 43, 17, 184, 29, 17, Ink);

            var bubble = Sticker(board, "Pip's speech bubble", 1103, 583, 285, 100, Milk);
            var tail = Shape(bubble, "Speech tail outline", ArticleHudShape.Form.Diamond, 5, 63, 35, 26, Ink);
            tail.rectTransform.localEulerAngles = new Vector3(0, 0, 13);
            var inside = Shape(bubble, "Speech tail", ArticleHudShape.Form.Diamond, 9, 62, 31, 21, Milk);
            inside.rectTransform.localEulerAngles = tail.rectTransform.localEulerAngles;
            Shape(bubble, "Speech join", ArticleHudShape.Form.Tile, 17, 61, 26, 31, Milk);
            feedback = ui.Text(bubble, "Field feedback", "", 143, 50, 253, 80, 24, Ink);
            feedback.textWrappingMode = TextWrappingModes.Normal;
            AutoSize(feedback, 18);

            promptPanel = Sticker(board, "Prompt preview", 640, 449, 690, 86, Milk);
            fullPrompt = ui.Text(promptPanel, "Complete prompt", "", 345, 43, 655, 72, 23, Ink);
            fullPrompt.textWrappingMode = TextWrappingModes.Normal;
            AutoSize(fullPrompt, 18);
            Preview(null);

            menu = TrailView.Rect(board, "Trail menu", 640, 360, 1280, 720);
            Shape(menu, "Garden shade", ArticleHudShape.Form.Tile, 640, 360, 1280, 720, new Color32(39, 27, 58, 178));
            var card = Sticker(menu, "Pip's story card", 640, 353, 590, 387, Parchment);
            if (mascot != null)
            {
                var greeting = TrailView.Image(card, "Pip's greeting", mascot, 83, 38, 121, 125);
                greeting.preserveAspect = true;
            }
            else Flower(card, 83, 40, 63);
            var tag = Sticker(card, "Storybook label", 331, 40, 299, 45, Lilac, false);
            ui.Text(tag, "Menu garden title", "Pip's Word Garden", 149.5f, 22, 273, 37, 24, Ink);
            menuTitle = ui.Text(card, "Menu heading", "", 295, 108, 535, 64, 43, Ink);
            AutoSize(menuTitle, 30);
            menuMessage = ui.Text(card, "Menu detail", "", 295, 185, 517, 79, 23, Plum);
            menuMessage.textWrappingMode = TextWrappingModes.Normal;
            AutoSize(menuMessage, 18);
            menuScore = ui.Text(card, "Menu points and words", "", 295, 252, 524, 35, 20, Ink);
            AutoSize(menuScore, 17);
            var button = Sticker(card, "Menu action", 295, ActionBounds.center.y - 159.5f, ActionBounds.width, ActionBounds.height, Mint);
            menuButton = ui.Text(button, "Menu action label", "", 160, 32, 293, 50, 26, Ink);
            AutoSize(menuButton, 20);
            var games = Sticker(card, "Game selection", 295, 381.5f, 240, 41, Lilac);
            ui.Text(games, "Game selection label", "All games", 120, 20.5f, 225, 34, 20, Ink);
            menu.gameObject.SetActive(false);
            ResetFeedback();
        }

        public void Refresh(ArticleTrail trail)
        {
            bool newLevel = lastRound != trail.Round;
            if (newLevel)
            {
                lastRound = trail.Round;
                roundName = trail.RoundTitle;
                level.text = trail.Game.Title + "  •  Level " + lastRound;
                isArticleLesson = trail.Game.Id == "articles";
                ResetFeedback();
            }
            int remaining = trail.Pending + trail.Active.Count;
            if (newLevel || lastRemaining != remaining)
            {
                lastRemaining = remaining;
                progress.text = remaining + (remaining == 1 ? " word left" : " words left");
            }
            if (lastPoints != trail.Score)
            {
                lastPoints = trail.Score;
                points.text = lastPoints + " points";
            }
            if (lastHearts != trail.RemainingHearts)
            {
                lastHearts = trail.RemainingHearts;
                heartCount.text = lastHearts + (lastHearts == 1 ? " heart" : " hearts");
                for (int i = 0; i < heartFill.Length; i++) heartFill[i].gameObject.SetActive(i < lastHearts);
            }
        }

        public void SetChoices(System.Collections.Generic.IReadOnlyList<Article> options)
        {
            choiceCount = options.Count;
            for (int i = 0; i < choices.Length; i++)
            {
                var choice = choices[i];
                choice.Root.gameObject.SetActive(i < choiceCount);
                if (i >= choiceCount) continue;
                TrailView.Place(choice.Root, ChoicePosition(i));
                choice.Label.text = GrammarCatalog.Label(options[i]);
            }
            Select(0);
        }

        private Vector2 ChoicePosition(int index) => choiceCount == 2
            ? (index == 0 ? FirstChoice : SecondChoice)
            : new Vector2(89f + index * 116f, FirstChoice.y);

        public int ChoiceAt(Vector2 point)
        {
            for (int i = 0; i < choiceCount; i++)
                if ((point - ChoicePosition(i)).sqrMagnitude <= ChoiceRadius * ChoiceRadius) return i;
            return -1;
        }

        public void Select(int index)
        {
            for (int i = 0; i < choiceCount; i++) choices[i].Select(i == index);
        }

        public void Preview(string text)
        {
            promptPanel.gameObject.SetActive(!string.IsNullOrEmpty(text));
            if (text != null) fullPrompt.text = text;
        }

        public void ResetFeedback()
        {
            feedback.text = isArticleLesson ? "Aim at a word, then left-click!" : "Point at a ball to read it. Then choose and shoot!";
        }

        public void Feedback(bool correct, int streak, Article answer)
        {
            feedback.text = correct ? (streak > 1 ? streak + " in a row! Nice work!" : "You found a match!")
                : "Try " + GrammarCatalog.Label(answer) + ". A new ball joined the trail.";
        }

        public void EscapeFeedback() => feedback.text = "A word reached the tunnel. Keep going!";

        public void Menu(ArticlePhase phase, ArticleTrail trail)
        {
            menu.gameObject.SetActive(phase != ArticlePhase.Playing);
            if (phase == ArticlePhase.Playing) return;
            menu.SetAsLastSibling();
            Preview(null);
            int round = trail.Round;
            int score = trail.Score;
            string current = "Level " + round + " of " + trail.Game.Levels.Count;
            menuScore.text = current + "   •   " + score + " points";
            switch (phase)
            {
                case ArticlePhase.Paused:
                    menuTitle.text = "Paused";
                    menuMessage.text = isArticleLesson
                        ? "Left-click to shoot. Right-click to switch.\nAim at a word and press L to hear it."
                        : "Point to read a prompt. Left-click to shoot.\nRight-click to switch answers.";
                    menuButton.text = "Keep playing";
                    break;
                case ArticlePhase.RoundClear:
                    menuTitle.text = "Victory!";
                    string nextName = trail.Game.Levels[round].Title;
                    menuMessage.text = "Level " + round + " complete!\nNext up is " + nextName + ".";
                    menuButton.text = "Play Level " + (round + 1);
                    break;
                case ArticlePhase.Won:
                    menuTitle.text = "Final Victory!";
                    menuMessage.text = "You finished all " + trail.Game.Levels.Count + " levels with Pip.";
                    menuButton.text = "Play again";
                    break;
                case ArticlePhase.TimeUp:
                    menuTitle.text = "Time is up!";
                    menuMessage.text = "Give this garden another try with a fresh clock.";
                    menuButton.text = "Retry Level " + round;
                    break;
                default:
                    menuTitle.text = "Game Over";
                    menuMessage.text = "Your five hearts are gone.\nTry " + roundName + " again with five fresh hearts.";
                    menuButton.text = "Retry Level " + round;
                    break;
            }
        }

        public static bool PauseAt(Vector2 point) => PauseBounds.Contains(point);
        public static bool ActionAt(Vector2 point) => ActionBounds.Contains(point);
        public static bool SelectAAt(Vector2 point) => (point - FirstChoice).sqrMagnitude <= ChoiceRadius * ChoiceRadius;
        public static bool SelectAnAt(Vector2 point) => (point - SecondChoice).sqrMagnitude <= ChoiceRadius * ChoiceRadius;

        public static bool GamesAt(Vector2 point) => GamesBounds.Contains(point);

        private Choice MakeChoice(Transform parent, Vector2 centre, string article, Color face, Color underside)
        {
            var root = TrailView.Rect(parent, article + " selector", centre.x, centre.y, 106, 106);
            Shape(root, "Ball shadow", ArticleHudShape.Form.Disc, 53, 58, 98, 96, Shade);
            var ring = Shape(root, "Selected halo", ArticleHudShape.Form.Disc, 53, 53, 106, 106, Milk).rectTransform;
            Shape(root, "Ball outline", ArticleHudShape.Form.Disc, 53, 53, 96, 96, Ink);
            Shape(root, "Colour rim", ArticleHudShape.Form.Disc, 53, 53, 90, 90, underside);
            Shape(root, "Glossy centre", ArticleHudShape.Form.Disc, 52, 48, 83, 77, face);
            var gleam = Shape(root, "Glint", ArticleHudShape.Form.Disc, 34, 24, 24, 8, Milk);
            gleam.rectTransform.localEulerAngles = new Vector3(0, 0, 28);
            Shape(root, "Glint dot", ArticleHudShape.Form.Disc, 48, 18, 6, 5, Milk);
            var label = ui.Text(root, "Answer", article, 53, 54, 81, 56, 34, Ink);
            label.textWrappingMode = TextWrappingModes.Normal;
            AutoSize(label, 14);
            var check = Shape(root, "Selected checkmark", ArticleHudShape.Form.Disc, 90, 18, 24, 24, Ink).rectTransform;
            var shortStroke = Shape(check, "Check left", ArticleHudShape.Form.Panel, 8.4f, 13.6f, 4, 8, Milk);
            shortStroke.rectTransform.localEulerAngles = new Vector3(0, 0, 44);
            var longStroke = Shape(check, "Check right", ArticleHudShape.Form.Panel, 14.1f, 11.7f, 4, 12, Milk);
            longStroke.rectTransform.localEulerAngles = new Vector3(0, 0, -44);
            return new Choice { Root = root, Ring = ring, Check = check, Label = label };
        }

        private TextMeshProUGUI Text(Transform parent, string name, string value, float left, float y,
            float width, float height, float size, Color color) =>
            ui.Text(parent, name, value, left + width/2f, y, width, height, size, color, TextAlignmentOptions.Left);

        private static RectTransform Sticker(Transform parent, string name, float x, float y, float w, float h, Color face, bool shadow = true)
        {
            var frame = TrailView.Rect(parent, name, x, y, w, h);
            if (shadow) Shape(frame, "Paper shadow", ArticleHudShape.Form.Panel, w/2, h/2 + 4, w, h, Shade);
            Shape(frame, "Outline", ArticleHudShape.Form.Panel, w/2, h/2, w, h, Ink);
            Shape(frame, "Paper", ArticleHudShape.Form.Panel, w/2, h/2, w - 6, h - 6, face);
            return frame;
        }

        private static void Flower(Transform parent, float x, float y, float size)
        {
            Shape(parent, "Flower outline", ArticleHudShape.Form.Flower, x, y, size, size, Ink);
            Shape(parent, "Flower petals", ArticleHudShape.Form.Flower, x, y, size - 5, size - 5, Milk);
            Shape(parent, "Flower centre outline", ArticleHudShape.Form.Disc, x, y, size*.43f, size*.43f, Ink);
            Shape(parent, "Flower centre", ArticleHudShape.Form.Disc, x, y, size*.32f, size*.32f, Pink);
        }

        private static void Mouse(Transform parent, float x, float y)
        {
            Shape(parent, "Mouse outline", ArticleHudShape.Form.Panel, x, y, 21, 26, Ink);
            Shape(parent, "Mouse", ArticleHudShape.Form.Panel, x, y, 16, 21, Milk);
            Shape(parent, "Right mouse button", ArticleHudShape.Form.Panel, x + 2.8f, y - 4.2f, 5, 8, Berry);
        }

        private static ArticleHudShape Shape(Transform parent, string name, ArticleHudShape.Form form,
            float x, float y, float width, float height, Color color) =>
            ArticleHudShape.Make(parent, name, form, x, y, width, height, color);

        private static void AutoSize(TextMeshProUGUI label, float minimum)
        {
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = minimum;
            label.enableAutoSizing = true;
        }
    }

    [AddComponentMenu("")]
    public sealed class ArticleHudShape : MaskableGraphic
    {
        public enum Form { Tile, Panel, Disc, Diamond, Heart, Star, Flower }
        private Form form;
        private static readonly Vector2[] HeartPoints = {
            new Vector2(.50f,.02f), new Vector2(.36f,.16f), new Vector2(.13f,.39f),
            new Vector2(.02f,.56f), new Vector2(0,.70f), new Vector2(.04f,.85f),
            new Vector2(.14f,.96f), new Vector2(.27f,.99f), new Vector2(.39f,.95f),
            new Vector2(.50f,.82f), new Vector2(.61f,.95f), new Vector2(.73f,.99f),
            new Vector2(.86f,.96f), new Vector2(.96f,.85f), new Vector2(1,.70f),
            new Vector2(.98f,.56f), new Vector2(.87f,.39f), new Vector2(.64f,.16f)
        };

        public static ArticleHudShape Make(Transform parent, string name, Form form, float x, float y,
            float width, float height, Color color)
        {
            var shape = TrailView.Rect(parent, name, x, y, width, height).gameObject.AddComponent<ArticleHudShape>();
            shape.form = form;
            shape.color = color;
            shape.raycastTarget = false;
            return shape;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = rectTransform.rect;
            mesh.AddVert(r.center, color, Vector2.zero);
            switch (form)
            {
                case Form.Heart:
                    foreach (var p in HeartPoints) Add(mesh, r.xMin + p.x * r.width, r.yMin + p.y * r.height);
                    break;
                case Form.Panel:
                    float radius = Mathf.Min(22f, Mathf.Min(r.width, r.height) * .44f);
                    Corner(mesh, r.xMin + radius, r.yMax - radius, radius, 180);
                    Corner(mesh, r.xMax - radius, r.yMax - radius, radius, 90);
                    Corner(mesh, r.xMax - radius, r.yMin + radius, radius, 0);
                    Corner(mesh, r.xMin + radius, r.yMin + radius, radius, -90);
                    break;
                case Form.Tile:
                    Add(mesh, r.xMin, r.yMin); Add(mesh, r.xMin, r.yMax);
                    Add(mesh, r.xMax, r.yMax); Add(mesh, r.xMax, r.yMin);
                    break;
                default:
                    int sides = form == Form.Diamond ? 4 : form == Form.Star ? 10 : form == Form.Flower ? 112 : 48;
                    for (int i = 0; i < sides; i++)
                    {
                        float a = Mathf.PI/2f - i * Mathf.PI * 2f/sides;
                        float scale = form == Form.Star && i % 2 == 1 ? .51f : 1f;
                        if (form == Form.Flower) scale = .86f + .14f * Mathf.Cos(7f * a);
                        Add(mesh, r.center.x + Mathf.Cos(a)*scale*r.width/2f, r.center.y + Mathf.Sin(a)*scale*r.height/2f);
                    }
                    break;
            }
            int count = mesh.currentVertCount - 1;
            for (int i = 1; i <= count; i++) mesh.AddTriangle(0, i, i == count ? 1 : i + 1);
        }

        private void Corner(VertexHelper mesh, float x, float y, float radius, float startDegrees)
        {
            for (int i = 0; i <= 8; i++)
            {
                float a = (startDegrees - 90f*i/8f) * Mathf.Deg2Rad;
                Add(mesh, x + radius * Mathf.Cos(a), y + radius * Mathf.Sin(a));
            }
        }

        private void Add(VertexHelper mesh, float x, float y) => mesh.AddVert(new Vector2(x, y), color, Vector2.zero);
    }
}
