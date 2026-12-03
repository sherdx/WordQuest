using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using WordQuest.Meadow;

namespace WordQuest.Editor
{
    public static class ArticleCardPrefab
    {
        public const string PathName = "Assets/_Game/Prefabs/CastleWordOrb.prefab";

        public static void Create()
        {
            var root = TrailView.Rect(null, "Moving word marble", 0, 0, 96, 96);
            try
            {
                var font = ArticleSceneSetup.GardenFont();
                if (font == null) throw new InvalidOperationException("Word label font is missing.");
                var ui = new TrailView(font, null, null);
                var picture = TrailView.Image(root, "Glass orb", null, 48, 48, 96, 96);
                picture.preserveAspect = true;
                var shadow = picture.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color32(14, 43, 42, 105);
                shadow.effectDistance = new Vector2(1, -3f);
                var clue = TrailView.Image(root, "First words picture", null, 48, 34, 45, 43);
                clue.preserveAspect = true;
                clue.enabled = false;
                var label = ui.Text(root, "Word", "", 48, 47, 81, 40, 26, new Color32(255, 249, 224, 255));
                label.fontSharedMaterial = WordInk(font);
                label.enableAutoSizing = true;
                label.fontSizeMin = 10;
                label.fontSizeMax = 26;
                label.lineSpacing = -7;
                label.richText = false;
                var data = new SerializedObject(root.gameObject.AddComponent<ArticleCardView>());
                data.FindProperty("illustration").objectReferenceValue = picture;
                data.FindProperty("pictureClue").objectReferenceValue = clue;
                data.FindProperty("wordLabel").objectReferenceValue = label;
                data.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root.gameObject, PathName, out bool saved);
                if (!saved) throw new InvalidOperationException("Could not save the glass word orb.");
            }
            finally { UnityEngine.Object.DestroyImmediate(root.gameObject); }
        }

        private static Material WordInk(TMP_FontAsset font)
        {
            const string path = "Assets/_Game/Materials/GlasshouseWordInk.mat";
            var ink = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!ink)
            {
                ink = new Material(font.material) { name = "Glasshouse word ink" };
                AssetDatabase.CreateAsset(ink, path);
            }
            ink.CopyPropertiesFromMaterial(font.material);
            ink.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(38, 34, 63, 255));
            ink.SetFloat(ShaderUtilities.ID_OutlineWidth, .23f);
            ink.SetFloat(ShaderUtilities.ID_FaceDilate, .06f);
            EditorUtility.SetDirty(ink);
            return ink;
        }
    }
}
