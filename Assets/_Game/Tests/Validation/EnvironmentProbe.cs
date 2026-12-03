using System;
using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace WordQuest.Validation
{
    public sealed class EnvironmentProbe : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer marker;
        [SerializeField] private TextMeshProUGUI status;
        [SerializeField] private Button button;

        private Sprite generatedSprite;
        private bool keyboardSeen;
        private bool pointerSeen;
        private bool buttonSeen;

        private IEnumerator Start()
        {
            var texture = Texture2D.whiteTexture;
            generatedSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), texture.width);
            marker.sprite = generatedSprite;
            button.onClick.AddListener(OnButtonClicked);

            var arguments = Environment.GetCommandLineArgs();
            var evidenceFlag = Array.IndexOf(arguments, "-wordQuestEvidence");
            if (evidenceFlag < 0 || evidenceFlag + 1 >= arguments.Length)
                yield break;

            var folder = arguments[evidenceFlag + 1];
            Directory.CreateDirectory(folder);
            yield return new WaitForSecondsRealtime(0.75f);
            yield return new WaitForEndOfFrame();
            if (!CaptureEvidence(folder))
            {
                Debug.LogError("WORDQUEST_RENDER_FAILED");
                Application.Quit(1);
                yield break;
            }

            Debug.Log("WORDQUEST_RENDER_OK");
            var deadline = Time.realtimeSinceStartup + 45f;
            while (!(keyboardSeen && pointerSeen && buttonSeen) && Time.realtimeSinceStartup < deadline)
                yield return null;

            File.WriteAllText(Path.Combine(folder, "input.txt"),
                $"keyboard={keyboardSeen}\npointer={pointerSeen}\nbutton={buttonSeen}\n");
            Application.Quit(keyboardSeen && pointerSeen && buttonSeen ? 0 : 2);
        }

        private void Update()
        {
            if (!keyboardSeen && Keyboard.current?.spaceKey.wasPressedThisFrame == true)
            {
                keyboardSeen = true;
                Debug.Log("WORDQUEST_KEYBOARD_OK");
            }

            if (!pointerSeen && Mouse.current?.leftButton.wasPressedThisFrame == true)
            {
                pointerSeen = true;
                Debug.Log("WORDQUEST_POINTER_OK");
            }

            status.text = keyboardSeen && buttonSeen ? "Input received" : "WordQuest environment check";
        }

        private void OnButtonClicked()
        {
            buttonSeen = true;
            Debug.Log("WORDQUEST_UI_BUTTON_OK");
        }

        private bool CaptureEvidence(string folder)
        {
            var frame = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                File.WriteAllBytes(Path.Combine(folder, "frame.png"), frame.EncodeToPNG());
                var pixels = frame.GetPixels32();
                int spritePixels = 0;
                int textPixels = 0;
                foreach (var pixel in pixels)
                {
                    if (pixel.r > 180 && pixel.g < 100 && pixel.b > 150)
                        spritePixels++;
                    if (pixel.r > 170 && pixel.g > 170 && pixel.b < 90)
                        textPixels++;
                }

                File.WriteAllText(Path.Combine(folder, "render.txt"),
                    $"width={frame.width}\nheight={frame.height}\nspritePixels={spritePixels}\ntextPixels={textPixels}\n");
                return spritePixels > 100 && textPixels > 30;
            }
            finally
            {
                Destroy(frame);
            }
        }

        private void OnDestroy()
        {
            if (generatedSprite != null)
                Destroy(generatedSprite);
        }
    }
}
