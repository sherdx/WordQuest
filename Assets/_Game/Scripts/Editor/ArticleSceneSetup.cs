using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using WordQuest.Meadow;

namespace WordQuest.Editor
{
    public static class ArticleSceneSetup
    {
        public const string ScenePath = "Assets/_Game/Scenes/ArticleTrail.unity";
        private const string Art = "Assets/_Game/Art/";
        private const string Voice = "Assets/_Game/Audio/Voice/";

        public static void CreateScene()
        {
            EnvironmentValidation.CheckCompilation();
            var exists = File.Exists(ScenePath);
            ArticlePrefabs.Create();
            ArticleCardPrefab.Create();
            var scene = exists ? EditorSceneManager.OpenScene(ScenePath) : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var game = UnityEngine.Object.FindFirstObjectByType<ArticleGame>();
            if (!game)
            {
                var camera = new GameObject("Castle camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
                camera.tag = "MainCamera";
                camera.orthographic = true;
                camera.orthographicSize = 3.6f;
                camera.transform.position = new Vector3(0,0,-10);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color32(18,48,48,255);
                game = new GameObject("A or An").AddComponent<ArticleGame>();
            }
            UpgradeTarget();
            var data = new SerializedObject(game);
            Set(data,"landscape",SpriteArt("WordGarden","GardenDay"));
            Set(data,"gate",SpriteArt("WordGarden","WoodenTunnel"));
            Set(data,"launcher",SpriteArt("WordGarden","FlowerPopper"));
            Set(data,"pip",SpriteArt("WordGarden","Pip"));
            var palette = data.FindProperty("specimenGlass");
            string[] colors = {"Blue","Orange","Green","Purple"};
            palette.arraySize = colors.Length;
            for (int i = 0; i < colors.Length; i++)
                palette.GetArrayElementAtIndex(i).objectReferenceValue = SpriteArt("WordGarden",colors[i]+"Bubble");
            Set(data, "font", GardenFont());
            Set(data, "targetPrefab", Asset<GameObject>(ArticlePrefabs.TargetPath).GetComponent<ArticleWordTarget>());
            Set(data, "projectileA", Asset<GameObject>(ArticlePrefabs.APath).GetComponent<ArticleProjectile>());
            Set(data, "projectileAn", Asset<GameObject>(ArticlePrefabs.AnPath).GetComponent<ArticleProjectile>());
            Set(data, "cardPrefab", Asset<GameObject>(ArticleCardPrefab.PathName).GetComponent<ArticleCardView>());
            var words = data.FindProperty("vocabulary");
            words.arraySize = ArticleVocabulary.All.Count;
            for (int i=0; i<words.arraySize; i++)
            {
                var word = ArticleVocabulary.All[i];
                var entry = words.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("noun").stringValue = word.Noun;
                var firstWords = ArticleVocabulary.ForRound(1);
                entry.FindPropertyRelative("pictureClue").objectReferenceValue =
                    firstWords.Contains(word) ? SpriteArt("WordGarden",word.VoiceKey+"Sticker") : null;
                entry.FindPropertyRelative("wordAudio").objectReferenceValue = Asset<AudioClip>(Voice+word.WordFileName);
                entry.FindPropertyRelative("phraseAudio").objectReferenceValue = Asset<AudioClip>(Voice+word.PhraseFileName);
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            if (!EditorSceneManager.SaveScene(scene,ScenePath)) throw new IOException("Could not save ArticleTrail.");
            EditorBuildSettings.scenes = new[]{new EditorBuildSettingsScene(ScenePath,true)}
                .Concat(EditorBuildSettings.scenes.Where(s=>s.path!=ScenePath)).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("WORDQUEST_ARTICLE_SCENE_READY");
        }

        internal static TMP_FontAsset GardenFont()
        {
            const string path = "Assets/_Game/Fonts/WordGarden SDF.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing) return existing;
            var source = Asset<Font>("Assets/ThirdParty/Fredoka/Fredoka.ttf");
            var font = TMP_FontAsset.CreateFontAsset(source,80,8,GlyphRenderMode.SDFAA,1024,1024);
            font.name = "Word Garden";
            string letters = string.Concat(Enumerable.Range(32,95).Select(code => (char)code)) + "’•–";
            if (!font.TryAddCharacters(letters,out string missing))
                throw new InvalidOperationException("Missing garden font characters: "+missing);
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            font.atlasTexture.name = "Word Garden Atlas";
            font.material.name = "Word Garden Material";
            AssetDatabase.CreateAsset(font,path);
            AssetDatabase.AddObjectToAsset(font.atlasTexture,font);
            AssetDatabase.AddObjectToAsset(font.material,font);
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }

        private static Sprite SpriteArt(string folder,string name)
        {
            string path = Art+folder+"/"+name+".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new FileNotFoundException(path);
            int maximumSize = name == "GardenDay" ? 4096 : 2048;
            if (importer.textureType != TextureImporterType.Sprite || importer.textureCompression != TextureImporterCompression.Uncompressed || importer.spriteImportMode != SpriteImportMode.Single || importer.maxTextureSize != maximumSize || importer.npotScale != TextureImporterNPOTScale.None || !importer.mipmapEnabled || importer.filterMode != FilterMode.Trilinear)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.maxTextureSize = maximumSize;
                importer.mipmapEnabled = true;
                importer.isReadable = false;
                importer.filterMode = FilterMode.Trilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.npotScale = TextureImporterNPOTScale.None;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            return Asset<Sprite>(path);
        }

        private static void UpgradeTarget()
        {
            var root = PrefabUtility.LoadPrefabContents(ArticlePrefabs.TargetPath);
            try
            {
                var circle = root.GetComponent<CircleCollider2D>();
                if (!circle) circle = root.AddComponent<CircleCollider2D>();
                circle.radius = ArticleCardView.Radius * .01f;
                circle.isTrigger = true;
                var box = root.GetComponent<BoxCollider2D>();
                if (box) UnityEngine.Object.DestroyImmediate(box);
                PrefabUtility.SaveAsPrefabAsset(root,ArticlePrefabs.TargetPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static T Asset<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new FileNotFoundException(path);
            return asset;
        }

        private static void Set(SerializedObject data,string name,UnityEngine.Object value)
        {
            if (!value) throw new InvalidOperationException("Missing game asset "+name);
            data.FindProperty(name).objectReferenceValue = value;
        }
    }
}
