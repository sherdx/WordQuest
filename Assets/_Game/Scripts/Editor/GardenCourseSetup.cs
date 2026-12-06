using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WordQuest.Meadow;

namespace WordQuest.Editor
{
    public static class GardenCourseSetup
    {
        private const string MenuPath = "Assets/_Game/Scenes/GardenMenu.unity";
        private const string WinnerPath = "Assets/_Game/Scenes/WinnerScene.unity";
        private static TMP_FontAsset Font => ArticleSceneSetup.GardenFont();
        private static Sprite Art(string name) => AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/WordGarden/" + name + ".png");

        [MenuItem("WordQuest/Prepare HCI garden scenes")]
        public static void Prepare()
        {
            ArticleSceneSetup.CreateScene();
            ConfigurePhysics();
            var scene = EditorSceneManager.OpenScene(ArticleSceneSetup.ScenePath);
            var game = UnityEngine.Object.FindFirstObjectByType<ArticleGame>();
            if (!game.GetComponentInChildren<RoundClock>(true)) PrepareGarden(game);
            EditorSceneManager.SaveScene(scene);
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(WinnerPath)) PrepareWinner();
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuPath)) PrepareMenu();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MenuPath, true),
                new EditorBuildSettingsScene(ArticleSceneSetup.ScenePath, true),
                new EditorBuildSettingsScene(WinnerPath, true) }.Concat(EditorBuildSettings.scenes.Where(
                s => s.path != MenuPath && s.path != ArticleSceneSetup.ScenePath && s.path != WinnerPath)).ToArray();
            EditorSceneManager.OpenScene(ArticleSceneSetup.ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("WORDQUEST_HCI_SCENES_READY");
        }

        private static void ConfigurePhysics()
        {
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var list = tags.FindProperty("tags");
            if (!Enumerable.Range(0,list.arraySize).Any(i => list.GetArrayElementAtIndex(i).stringValue == "WordTarget"))
            {
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).stringValue = "WordTarget";
                tags.ApplyModifiedPropertiesWithoutUndo();
            }
            foreach (var path in new[] {ArticlePrefabs.TargetPath, ArticlePrefabs.APath, ArticlePrefabs.AnPath})
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (path == ArticlePrefabs.TargetPath) root.tag = "WordTarget";
                    else
                    {
                        var body = root.GetComponent<Rigidbody2D>();
                        body.bodyType = RigidbodyType2D.Dynamic;
                        body.gravityScale = 0;
                        body.linearDamping = 0;
                        body.freezeRotation = true;
                        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                        root.GetComponent<CircleCollider2D>().isTrigger = true;
                    }
                    PrefabUtility.SaveAsPrefabAsset(root,path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
        }

        private static void Set(UnityEngine.Object owner, string field, UnityEngine.Object value)
        {
            if (!value) throw new InvalidOperationException("Missing scene reference " + field);
            var data = new SerializedObject(owner);
            data.FindProperty(field).objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Canvas CanvasUnder(Transform parent)
        {
            var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.transform.SetParent(parent, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            return canvas;
        }

        private static Image Panel(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var image = TrailView.Image(parent,name,null,x,y,w,h);
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            if (image.sprite) image.type = Image.Type.Sliced;
            image.color = color;
            return image;
        }

        private static AudioSource Sound(Transform parent, string name, string path, float volume, bool music = false)
        {
            var obj = new GameObject(name, typeof(AudioSource));
            obj.transform.SetParent(parent,false);
            var source = obj.GetComponent<AudioSource>();
            if (path != null)
            {
                source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/" + path);
                if (!source.clip) throw new InvalidOperationException("Missing sound " + path);
            }
            source.volume = volume;
            source.playOnAwake = source.loop = music;
            return source;
        }

        private static void PrepareGarden(ArticleGame game)
        {
            var ui = new TrailView(Font,null,null);
            var canvas = CanvasUnder(game.transform);
            var board = TrailView.Rect(canvas.transform,"Garden board",0,0,1280,720);
            board.anchorMin = board.anchorMax = new Vector2(.5f,.5f);
            var far = TrailView.Image(board,"Far garden",Art("GardenDay"),640,360,1296,728);
            var backdrop = board.gameObject.AddComponent<GardenBackdrop>();
            Set(backdrop,"landscape",far.rectTransform);
            TrailView.Rect(board,"Garden trail",640,360,1280,720).gameObject.AddComponent<GlasshouseRail>();
            TrailView.Image(board,"Tunnel",Art("WoodenTunnel"),1160,197,155,158).preserveAspect = true;
            var words = TrailView.Rect(board,"Word cards",640,360,1280,720);
            var swivel = TrailView.Rect(board,"Launcher pivot",634,576,0,0);
            TrailView.Image(swivel,"Seed launcher",Art("FlowerPopper"),0,-34,174,188).preserveAspect = true;
            var bee = TrailView.Image(board,"Pip",Art("Pip"),928,604,126,130);
            bee.preserveAspect = true;
            var animator = bee.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = BeeController();
            var score = Panel(board,"Score",640,47,194,61,new Color32(255,207,104,255));
            var scoreLabel = ui.Text(score.transform,"Current score","0 points",97,30,180,42,26,TrailView.Ink);
            var panel = Panel(board,"Round timer",849,47,164,57,new Color32(255,245,201,255));
            var label = ui.Text(panel.transform,"Time remaining","Time  2:00",82,28,153,43,24,TrailView.Ink);
            var clock = panel.gameObject.AddComponent<RoundClock>();
            Set(clock,"label",label);
            Set(game,"board",board); Set(game,"cardLayer",words); Set(game,"swivel",swivel);
            Set(game,"clock",clock); Set(game,"backdrop",backdrop); Set(game,"pipAnimator",animator);
            Set(game,"scoreLabel",scoreLabel);
            Set(game,"music",Sound(game.transform,"Background music","Music/GardenMusic.wav",.22f,true));
            Set(game,"correctSound",Sound(game.transform,"Correct answer chime","SFX/CorrectAnswer.wav",.55f));
            Set(game,"speech",Sound(game.transform,"Word pronunciation",null,.95f));
        }

        private static RuntimeAnimatorController BeeController()
        {
            const string prefix = "Assets/_Game/Animations/PipHover";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(prefix + ".controller");
            if (existing) return existing;
            var clip = new AnimationClip { name = "PipHover", frameRate = 24 };
            var curve = AnimationCurve.EaseInOut(0,1,.65f,1.045f);
            curve.AddKey(new Keyframe(1.3f,1,0,0));
            foreach (string axis in new[] {"x","y"})
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform),"m_LocalScale." + axis),curve);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            AssetDatabase.CreateAsset(clip,prefix + ".anim");
            return AnimatorController.CreateAnimatorControllerAtPathWithClip(prefix + ".controller",clip);
        }

        private static void PrepareMenu()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var camera = new GameObject("Garden camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.orthographic = true;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(31, 50, 49, 255);
            var canvas = CanvasUnder(null);
            var menu = canvas.gameObject.AddComponent<GardenMenu>();
            Set(menu, "garden", Art("GardenDay"));
            Set(menu, "pip", Art("Pip"));
            Set(menu, "font", Font);
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            EditorSceneManager.SaveScene(scene, MenuPath);
        }

        private static void PrepareWinner()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var cam = new GameObject("Garden camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
            cam.tag = "MainCamera"; cam.orthographic = true; cam.orthographicSize = 3.6f;
            cam.transform.position = new Vector3(0,0,-10);
            var sky = new GameObject("Garden backdrop",typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            sky.sprite = Art("GardenDay");
            sky.transform.localScale = Vector3.one * (7.2f / sky.sprite.bounds.size.y);
            var canvas = CanvasUnder(null);
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280,720); scaler.matchWidthOrHeight = .5f;
            var panel = Panel(canvas.transform,"Victory card",0,0,600,400,new Color32(255,247,213,255));
            panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = new Vector2(.5f,.5f);
            TrailView.Image(panel.transform,"Pip",Art("Pip"),300,75,100,105).preserveAspect = true;
            var ui = new TrailView(Font,null,null);
            ui.Text(panel.transform,"Victory heading","The garden is blooming!",300,162,560,70,41,TrailView.Ink);
            var summary = ui.Text(panel.transform,"Final result","",300,228,550,44,25,TrailView.Ink);
            var pill = Panel(panel.transform,"Replay button",300,318,253,65,new Color32(155,230,180,255));
            var button = pill.gameObject.AddComponent<Button>();
            pill.raycastTarget = true;
            button.targetGraphic = pill;
            ui.Text(pill.transform,"Replay label","Play again",126,32,235,54,31,TrailView.Ink);
            var winner = panel.gameObject.AddComponent<GardenWinner>();
            Set(winner,"result",summary); Set(winner,"playAgain",button);
            new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            EditorSceneManager.SaveScene(scene,WinnerPath);
        }
    }
}
