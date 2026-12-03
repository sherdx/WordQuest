using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WordQuest.Meadow
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class ArticleCardView : MonoBehaviour
    {
        public const float Radius = 46f;
        [SerializeField] private Image illustration;
        [SerializeField] private Image pictureClue;
        [SerializeField] private TextMeshProUGUI wordLabel;
        private ArticleHudShape fallback;
        private static readonly Color Blush = new Color32(255, 167, 136, 255);

        public void Bind(string noun, Sprite sprite, Sprite clue = null)
        {
            illustration.sprite = sprite;
            illustration.enabled = sprite != null;
            if (sprite == null && fallback == null)
            {
                RectTransform root = (RectTransform)transform;
                fallback = ArticleHudShape.Make(root, "Enamel orb", ArticleHudShape.Form.Disc,
                    root.rect.width/2, root.rect.height/2, 92, 92, new Color32(46, 114, 108, 255));
                fallback.transform.SetAsFirstSibling();
            }
            if (fallback != null) fallback.gameObject.SetActive(sprite == null);

            string displayed = SplitCompound(noun);
            bool twoLines = displayed.IndexOf('\n') >= 0;
            if (pictureClue)
            {
                pictureClue.sprite = clue;
                pictureClue.enabled = clue != null;
            }
            wordLabel.rectTransform.sizeDelta = new Vector2(82f, clue ? 30f : twoLines ? 45f : 40f);
            TrailView.Place(wordLabel.rectTransform, new Vector2(48,clue ? 67 : 47));
            wordLabel.fontSizeMax = clue ? 25f : twoLines ? 19f : 26f;
            wordLabel.gameObject.SetActive(true);
            wordLabel.text = displayed;
            MarkWrong(0f);
        }

        // Earlier cards contain printed text. Keep these callers readable using the live label.
        public void Bind(string noun, Sprite sprite, bool paintedLabel) =>
            Bind(noun, paintedLabel ? null : sprite);

        private static string SplitCompound(string word)
        {
            if (string.IsNullOrEmpty(word)) return string.Empty;
            if (word.Length <= 10) return word;
            int best = -1;
            float middle = (word.Length - 1) * .5f;
            for (int i = 1; i < word.Length - 1; i++)
                if ((word[i] == ' ' || word[i] == '-') && (best < 0 || Mathf.Abs(i - middle) < Mathf.Abs(best - middle)))
                    best = i;
            if (best < 0) return word;
            return word[best] == '-' ? word.Insert(best + 1, "\n")
                : word.Substring(0, best) + "\n" + word.Substring(best + 1);
        }

        public void Place(Vector2 point) => TrailView.Place((RectTransform)transform, point);

        public void MarkWrong(float remaining)
        {
            float amount = Mathf.Clamp01(remaining * 3f);
            illustration.color = Color.Lerp(Color.white, Blush, amount);
        }
    }
}
