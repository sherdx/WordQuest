using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WordQuest.Meadow;

namespace WordQuest.Editor
{
    public static class MeadowSceneSetup
    {
        public const string ScenePath = "Assets/_Game/Scenes/MeadowTrail.unity";

        // One-time authoring entry point. Normal play and builds use the saved scene.
        public static void CreateScene()
        {
            EnvironmentValidation.CheckCompilation();
            if (File.Exists(ScenePath)) throw new InvalidOperationException("MeadowTrail already exists.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var camera = new GameObject("Meadow camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.transform.position = new Vector3(0,0,-10);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(18,48,48,255);
            var game = new GameObject("Meadow spelling trail").AddComponent<MeadowGame>();
            var data = new SerializedObject(game);
            data.FindProperty("landscape").objectReferenceValue = Import("Backgrounds/MeadowTrail",2048);
            data.FindProperty("launcher").objectReferenceValue = Import("Sprites/LetterLauncher",512);
            data.FindProperty("plaque").objectReferenceValue = Import("UI/TrailPlaque",128,true);
            data.FindProperty("parchment").objectReferenceValue = Import("UI/TrailParchment",128,true);
            Assign(data,"marbles",new[]{"Jade","Iris","Honey","Berry","Gap","Gold"}.Select(n=>Import("UI/"+n,256)).ToArray());
            Assign(data,"pictures",new[]{"Cat","Dog","Sun","Hen","Pig","Fox"}.Select(n=>Import("Sprites/"+n,256)).ToArray());
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (!font) throw new InvalidOperationException("The project font could not be loaded.");
            data.FindProperty("font").objectReferenceValue = font;
            data.ApplyModifiedPropertiesWithoutUndo();
            if (!EditorSceneManager.SaveScene(scene,ScenePath)) throw new IOException("Could not save meadow scene.");
            var scenes = EditorBuildSettings.scenes.ToList();
            scenes.Insert(0,new EditorBuildSettingsScene(ScenePath,true));
            EditorBuildSettings.scenes=scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("WORDQUEST_MEADOW_SCENE_READY");
        }

        private static Sprite Import(string relative,int maxSize,bool sliced=false)
        {
            string path = "Assets/_Game/Art/"+relative+".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer==null) throw new FileNotFoundException(path);
            importer.textureType=TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Single;
            importer.mipmapEnabled=false;
            importer.isReadable=false;
            importer.alphaIsTransparency=true;
            importer.wrapMode=TextureWrapMode.Clamp;
            importer.filterMode=FilterMode.Bilinear;
            importer.npotScale=TextureImporterNPOTScale.None;
            importer.maxTextureSize=maxSize;
            importer.textureCompression = relative.StartsWith("UI/",StringComparison.Ordinal)
                ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
            var settings=new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType=SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            if (sliced) importer.spriteBorder=new Vector4(22,22,22,22);
            importer.SaveAndReimport();
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprite) throw new IOException("Missing sprite at "+path);
            return sprite;
        }

        private static void Assign(SerializedObject owner,string property,Sprite[] sprites)
        {
            var array=owner.FindProperty(property);
            array.arraySize=sprites.Length;
            for(int i=0;i<sprites.Length;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=sprites[i];
        }
    }
}
