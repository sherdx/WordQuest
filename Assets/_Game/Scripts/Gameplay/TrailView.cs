using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WordQuest.Meadow
{
    // All view positions are in board pixels measured from the upper-left corner.
    public sealed class TrailView
    {
        public static readonly Color Ink = new Color32(46, 51, 47, 255);
        public static readonly Color Cream = new Color32(255, 243, 209, 255);
        public static readonly Color Gold = new Color32(255, 210, 111, 255);
        private readonly TMP_FontAsset font;
        private readonly Sprite plaque, parchment;
        public TrailView(TMP_FontAsset font, Sprite plaque, Sprite parchment)
        {
            this.font = font;
            this.plaque = plaque;
            this.parchment = parchment;
        }

        public static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(.5f,.5f);
            rect.sizeDelta = new Vector2(w,h);
            Place(rect, new Vector2(x,y));
            return rect;
        }

        public static void Place(RectTransform rect, Vector2 p) => rect.anchoredPosition = new Vector2(p.x, -p.y);

        public static Image Image(Transform parent, string name, Sprite sprite, float x, float y, float w, float h)
        {
            var rect = Rect(parent,name,x,y,w,h);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        public Image Panel(Transform parent, string name, bool paper, float x,float y,float w,float h)
        {
            var image = Image(parent,name,paper ? parchment : plaque,x,y,w,h);
            image.type = UnityEngine.UI.Image.Type.Sliced;
            var shade = image.gameObject.AddComponent<Shadow>();
            shade.effectColor = new Color(.08f,.13f,.11f,.45f);
            shade.effectDistance = new Vector2(0,-3);
            return image;
        }

        public TextMeshProUGUI Text(Transform parent,string name,string value,float x,float y,float w,float h,
            float size,Color color,TextAlignmentOptions alignment = TextAlignmentOptions.Center, bool bold = true)
        {
            var text = Rect(parent,name,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            text.text = value;
            return text;
        }

        public sealed class Marble
        {
            public Image Face;
            public TextMeshProUGUI Letter;
            public RectTransform Rect => Face.rectTransform;
            public void Set(Sprite sprite,string label)
            {
                Face.sprite = sprite;
                Letter.text = label;
            }
        }

        public Marble Ball(Transform parent,string name,Sprite sprite,float x,float y,float size,string letter)
        {
            var image = Image(parent,name,sprite,x,y,size,size);
            var shade = image.gameObject.AddComponent<Shadow>();
            shade.effectColor = new Color(.12f,.08f,.10f,.42f);
            shade.effectDistance = new Vector2(0,-2.5f);
            var text = Text(image.transform,"Letter",letter,size/2,size/2+1,size,size,size*.52f,Color.white);
            return new Marble { Face=image, Letter=text };
        }
    }
}
