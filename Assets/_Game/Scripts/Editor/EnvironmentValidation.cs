using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WordQuest.Validation;

namespace WordQuest.Editor
{
    public static class EnvironmentValidation
    {
        private const string TemporaryFolder = "Assets/WordQuestEnvironmentValidation";
        private const string ScenePath = TemporaryFolder + "/Validation.unity";

        private static readonly string[] RequiredPackages =
        {
            "com.unity.2d.animation", "com.unity.2d.sprite", "com.unity.2d.spriteshape",
            "com.unity.ide.visualstudio", "com.unity.inputsystem", "com.unity.render-pipelines.universal",
            "com.unity.test-framework", "com.unity.ugui", "com.unity.pipeline"
        };

        public static void ConfigureProject()
        {
            EditorSettings.serializationMode = SerializationMode.ForceText;
            EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;
            VersionControlSettings.mode = "Visible Meta Files";
            PlayerSettings.productName = "WordQuest";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            var player = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            player.FindProperty("activeInputHandler").intValue = 1;
            player.ApplyModifiedPropertiesWithoutUndo();
            ConfigureRenderPipeline();
            InstallTextResources();
            ConfigureExternalEditor();
            AssetDatabase.SaveAssets();
            Debug.Log("WORDQUEST_PROJECT_CONFIGURED");
        }

        public static void CheckCompilation()
        {
            if (EditorUtility.scriptCompilationFailed)
                throw new InvalidOperationException("Script compilation failed.");

            var installed = PackageInfo.GetAllRegisteredPackages().ToDictionary(package => package.name);
            foreach (var name in RequiredPackages)
            {
                if (!installed.TryGetValue(name, out var package))
                    throw new InvalidOperationException("Package is missing: " + name);
                Debug.Log($"WORDQUEST_PACKAGE {name}@{package.version}");
            }

            if (GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset pipeline ||
                pipeline.rendererDataList.Length == 0 || pipeline.rendererDataList[0] is not Renderer2DData)
                throw new InvalidOperationException("The active pipeline is not the Universal 2D Renderer.");

            Debug.Log("WORDQUEST_COMPILATION_OK");
        }

        public static void BuildWindows()
        {
            CheckCompilation();
            var arguments = Environment.GetCommandLineArgs();
            var outputFlag = Array.IndexOf(arguments, "-wordQuestOutput");
            if (outputFlag < 0 || outputFlag + 1 >= arguments.Length)
                throw new ArgumentException("Specify -wordQuestOutput with an executable path.");

            var output = Path.GetFullPath(arguments[outputFlag + 1]);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var validation = arguments.Contains("-wordQuestValidation");
            var scenes = validation
                ? new[] { ScenePath }
                : EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length == 0)
                throw new InvalidOperationException("No build scenes are enabled. Use -Validation for the setup smoke build.");

            try
            {
                if (validation)
                    CreateValidationScene();

                var options = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = BuildTarget.StandaloneWindows64,
                    options = validation ? BuildOptions.Development : BuildOptions.None
                };
                var summary = BuildPipeline.BuildPlayer(options).summary;
                if (summary.result != BuildResult.Succeeded || summary.totalErrors != 0)
                    throw new InvalidOperationException($"Windows build {summary.result} with {summary.totalErrors} errors.");

                Debug.Log($"WORDQUEST_WINDOWS_BUILD_OK {summary.totalSize} bytes at {output}");
            }
            finally
            {
                if (validation)
                {
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
                    AssetDatabase.DeleteAsset(TemporaryFolder);
                }
            }
        }

        public static void CreateValidationScene()
        {
            if (!AssetDatabase.IsValidFolder(TemporaryFolder))
                AssetDatabase.CreateFolder("Assets", "WordQuestEnvironmentValidation");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.position = new Vector3(0, 0, -10);
            camera.orthographic = true;
            camera.orthographicSize = 5;
            camera.backgroundColor = new Color(0.05f, 0.10f, 0.22f);
            camera.clearFlags = CameraClearFlags.SolidColor;

            var marker = new GameObject("2D marker", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            marker.transform.localScale = Vector3.one * 3f;
            marker.color = Color.magenta;
            var spriteShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (spriteShader == null)
                throw new InvalidOperationException("The Universal 2D Sprite-Unlit shader is unavailable.");
            var material = new Material(spriteShader);
            var materialPath = TemporaryFolder + "/Marker.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(materialPath) == null)
                AssetDatabase.CreateAsset(material, materialPath);
            else
                UnityEngine.Object.DestroyImmediate(material);
            marker.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var status = CreateText(canvas.transform, "Status", "WordQuest environment check", 62f);
            Place(status.rectTransform, new Vector2(0.5f, 0.76f), new Vector2(1100, 120));
            status.color = Color.yellow;

            var buttonObject = new GameObject("Input button", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(canvas.transform, false);
            Place(buttonObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0.23f), new Vector2(600, 120));
            buttonObject.GetComponent<Image>().color = new Color(0.05f, 0.43f, 0.69f);
            var buttonLabel = CreateText(buttonObject.transform, "Label", "Click here, then press Space", 40f);
            Place(buttonLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(580, 110));

            var probe = new SerializedObject(new GameObject("Environment probe").AddComponent<EnvironmentProbe>());
            probe.FindProperty("marker").objectReferenceValue = marker;
            probe.FindProperty("status").objectReferenceValue = status;
            probe.FindProperty("button").objectReferenceValue = buttonObject.GetComponent<Button>();
            probe.ApplyModifiedPropertiesWithoutUndo();
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Could not save the temporary validation scene.");
            Debug.Log("WORDQUEST_VALIDATION_SCENE_OK");
        }

        private static void ConfigureRenderPipeline()
        {
            const string settingsPath = "Assets/_Game/Settings";
            var renderer = AssetDatabase.LoadAssetAtPath<Renderer2DData>(settingsPath + "/WordQuestRenderer2D.asset");
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<Renderer2DData>();
                AssetDatabase.CreateAsset(renderer, settingsPath + "/WordQuestRenderer2D.asset");
            }

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(settingsPath + "/WordQuestURP.asset");
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, settingsPath + "/WordQuestURP.asset");
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            var currentQuality = QualitySettings.GetQualityLevel();
            for (var index = 0; index < QualitySettings.names.Length; index++)
            {
                QualitySettings.SetQualityLevel(index, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(currentQuality, false);
        }

        private static void ConfigureExternalEditor()
        {
            var arguments = Environment.GetCommandLineArgs();
            var flag = Array.IndexOf(arguments, "-wordQuestCode");
            if (flag < 0)
                return;
            if (flag + 1 >= arguments.Length || !File.Exists(arguments[flag + 1]))
                throw new ArgumentException("Specify -wordQuestCode with the VS Code executable path.");
            Unity.CodeEditor.CodeEditor.SetExternalScriptEditor(arguments[flag + 1]);
        }

        private static void InstallTextResources()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset") != null)
                return;
            var uiPackage = PackageInfo.FindForAssembly(typeof(TMP_Text).Assembly);
            var archive = Directory.EnumerateFiles(uiPackage.resolvedPath, "TMP Essential Resources.unitypackage",
                SearchOption.AllDirectories).Single();
            AssetDatabase.ImportPackage(archive, false);
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, string value, float fontSize)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (font == null)
                throw new InvalidOperationException("TextMeshPro Essential Resources are missing. Run ConfigureProject first.");
            text.font = font;
            text.text = value;
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
        }
    }
}
