using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static WordQuest.Meadow.TrailView;

namespace WordQuest.Meadow
{
    [RequireComponent(typeof(MeadowChimes))]
    public sealed class ArticleGame : MonoBehaviour
    {
        [Serializable]
        private class VocabularyEntry
        {
            public string noun;
            public Sprite pictureClue;
            public AudioClip wordAudio, phraseAudio;
        }

        private sealed class Target
        {
            public ArticleWord Word;
            public ArticleCardView Card;
            public ArticleWordTarget Collider;
            public float Blush;
        }

        [SerializeField] private Sprite landscape, launcher, gate, pip;
        [SerializeField] private Sprite[] specimenGlass;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private ArticleWordTarget targetPrefab;
        [SerializeField] private ArticleProjectile projectileA, projectileAn;
        [SerializeField] private ArticleCardView cardPrefab;
        [SerializeField] private VocabularyEntry[] vocabulary;

        private ArticleTrail trail;
        private readonly Dictionary<string, VocabularyEntry> dictionary = new Dictionary<string, VocabularyEntry>();
        private readonly List<Target> targets = new List<Target>();
        private static readonly Vector2 Origin = new Vector2(634, 576);
        [Header("Scene objects")]
        [SerializeField] private RectTransform board, cardLayer, swivel;
        [SerializeField] private RoundClock clock;
        [SerializeField] private GardenBackdrop backdrop;
        [SerializeField] private Animator pipAnimator;
        [SerializeField] private AudioSource speech, music, correctSound;
        [SerializeField] private TextMeshProUGUI scoreLabel;
        private ArticleHud hud;
        private ArticleProjectile projectile;
        private Image loaded, flying;
        private TextMeshProUGUI loadedText, flyingText;
        private readonly RectTransform[] guide = new RectTransform[4];
        private readonly RectTransform[] sparks = new RectTransform[9];
        private float burstRemaining;
        private Vector2 burstOrigin;
        private MeadowChimes chimes;
        private Vector2 aim;
        private Article selected;
        private int selectedIndex;
        private int previewId = -1;
        private float recoil, celebration;
        private int lastWidth, lastHeight;
        private Vector2 previousPointer;
        private bool pointerReady;
        private bool menuVisible;

        public ArticleTrail Session => trail;
        public Article Selected => selected;
        public string LastHeard { get; private set; }

        private void Awake()
        {
            trail = GrammarProgress.CreateTrail();
            foreach (var entry in vocabulary) dictionary.Add(entry.noun, entry);
            chimes = GetComponent<MeadowChimes>();
            var ui = new TrailView(font, null, null);
            Resize();
            for (int i = 0; i < guide.Length; i++)
            {
                float size = 8 - i * 1.15f;
                var dot = Image(board,"Aim glint",null,0,0,size,size);
                dot.color = new Color32(255,242,172,(byte)(220-i*35));
                guide[i] = dot.rectTransform;
            }
            loaded = TrailView.Image(board,"Loaded article",specimenGlass[0],Origin.x,Origin.y,65,65);
            loadedText = ui.Text(loaded.transform,"Chamber marking","A",32.5f,32.5f,60,48,31,Cream);
            flying = TrailView.Image(board,"Flying article",specimenGlass[0],0,0,42,42);
            flyingText = ui.Text(flying.transform,"Seed marking","A",21,21,40,33,19,Cream);
            foreach (var label in new[] { loadedText, flyingText })
            {
                label.enableAutoSizing = true;
                label.fontSizeMin = 8;
                label.fontSizeMax = label.fontSize;
                label.textWrappingMode = TextWrappingModes.Normal;
            }
            flying.gameObject.SetActive(false);
            for (int i = 0; i < sparks.Length; i++)
            {
                var spark = Image(board,"Match spark",null,0,0,5,8);
                spark.color = i % 2 == 0 ? new Color32(255,220,111,255) : new Color32(214,255,225,255);
                sparks[i] = spark.rectTransform;
                spark.gameObject.SetActive(false);
            }
            hud = new ArticleHud(board,ui,pip,scoreLabel);
            BeginRound();
        }

        private void Resize()
        {
            lastWidth = Screen.width;
            lastHeight = Screen.height;
            board.localScale = Vector3.one * Mathf.Min(lastWidth/1280f,lastHeight/720f);
        }

        private void BeginRound()
        {
            StopShot();
            foreach (var target in targets) Remove(target);
            targets.Clear();
            speech.Stop();
            clock.Begin(trail.Round);
            pipAnimator.enabled = true;
            celebration = 0;
            menuVisible = false;
            pointerReady = false;
            previewId = -1;
            hud.Preview(null);
            hud.SetChoices(trail.Options);
            aim = Origin + Vector2.down * 360;
            hud.Menu(ArticlePhase.Playing,trail);
            hud.Refresh(trail);
            hud.ResetFeedback();
            burstRemaining = 0;
            foreach (var spark in sparks) spark.gameObject.SetActive(false);
            SyncTargets(0);
            Choose(0);
            DrawLauncher(0);
            Debug.Log("ARTICLE ROUND "+trail.Round+" READY score="+trail.Score+" game="+trail.Game.Id);
        }

        private void Update()
        {
            if (lastWidth != Screen.width || lastHeight != Screen.height) Resize();
            var mouse = Mouse.current;
            var keys = Keyboard.current;
            bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
            bool enter = keys != null && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame);
            Vector2 pointer = mouse == null ? aim : ToBoard(mouse.position.ReadValue());
            float dt = Time.deltaTime;
            if (trail.Phase != ArticlePhase.Playing)
            {
                if (!menuVisible)
                {
                    AnimateReward(dt);
                    if (celebration <= 0) ShowMenu();
                    return;
                }
                if (trail.Phase == ArticlePhase.Won) return;
                if (click && ArticleHud.GamesAt(pointer))
                {
                    StopShot();
                    menuVisible = false;
                    enabled = false;
                    GrammarProgress.ShowMenu();
                    return;
                }
                bool escape = keys != null && keys.escapeKey.wasPressedThisFrame && trail.Phase == ArticlePhase.Paused;
                if (escape || enter || (click && ArticleHud.ActionAt(pointer))) Advance();
                return;
            }
            if ((keys != null && keys.escapeKey.wasPressedThisFrame) || (click && ArticleHud.PauseAt(pointer)))
            {
                trail.TogglePause();
                ShowMenu();
                return;
            }
            if (keys != null)
            {
                if (keys.digit1Key.wasPressedThisFrame) Choose(0);
                if (keys.digit2Key.wasPressedThisFrame) Choose(1);
                if (keys.digit3Key.wasPressedThisFrame) Choose(2);
                if (keys.digit4Key.wasPressedThisFrame) Choose(3);
                if (keys.spaceKey.wasPressedThisFrame) CycleChoice();
            }
            if (click)
            {
                int choice = hud.ChoiceAt(pointer);
                if (choice >= 0)
                {
                    Choose(choice);
                    click = false;
                }
            }
            bool onField = pointer.x >= 0 && pointer.x <= 1280 && pointer.y > 104 && pointer.y < 526;
            if (onField && mouse != null && (click || (pointerReady && (pointer-previousPointer).sqrMagnitude > .01f && mouse.delta.ReadValue().sqrMagnitude > .001f))) aim = pointer;
            previousPointer = pointer;
            pointerReady = true;
            if (keys != null)
            {
                float turn = (keys.rightArrowKey.isPressed ? 1 : 0) - (keys.leftArrowKey.isPressed ? 1 : 0);
                if (turn != 0)
                {
                    float radians = Mathf.Atan2(aim.x-Origin.x, Origin.y-aim.y);
                    radians = Mathf.Clamp(radians + turn*1.8f*dt, -1.27f, 1.27f);
                    aim = Origin + new Vector2(Mathf.Sin(radians),-Mathf.Cos(radians))*475;
                }
            }
            if (mouse != null && mouse.rightButton.wasPressedThisFrame) CycleChoice();
            var focused = onField ? FindTarget(pointer) : null;
            var reading = focused ?? CurrentReadingTarget();
            int nextPreview = reading?.Id ?? -1;
            if (previewId != nextPreview)
            {
                previewId = nextPreview;
                hud.Preview(reading != null && reading.CardLabel != reading.Noun ? reading.Noun : null);
            }
            if (focused != null && keys != null && keys.lKey.wasPressedThisFrame) Speak(focused.Noun, false);
            if ((enter || (click && onField)) && !projectile) Fire();
            if (clock.Tick(dt))
            {
                trail.Expire();
                StopShot();
                ShowMenu();
                return;
            }
            int escapedBefore = trail.RoundEscaped;
            trail.Tick(dt);
            SyncTargets(dt);
            if (trail.RoundEscaped != escapedBefore)
            {
                hud.Refresh(trail);
                hud.EscapeFeedback();
                celebration = 1.5f;
                chimes.Reply(HitResult.Mismatch,false);
                Debug.Log("ARTICLE ESCAPE "+trail.RoundEscaped+" hearts="+trail.RemainingHearts);
            }
            if (trail.Phase != ArticlePhase.Playing)
            {
                StopShot();
                ShowMenu();
                return;
            }
            if (projectile) StepShot();
            DrawLauncher(dt);
            AnimateReward(dt);
            hud.Refresh(trail);
        }

        private ArticleWord CurrentReadingTarget()
        {
            ArticleWord nearest = null;
            float best = float.PositiveInfinity;
            foreach (var target in targets)
            {
                var word = target.Word;
                if (word.CardLabel == word.Noun) continue;
                if (word.Id == previewId) return word;
                float squared = (Origin - ArticleRoad.Position(word.Distance)).sqrMagnitude;
                if (squared >= best) continue;
                nearest = word;
                best = squared;
            }
            return nearest;
        }

        private ArticleWord FindTarget(Vector2 point)
        {
            ArticleWord nearest = null;
            float best = ArticleCardView.Radius * ArticleCardView.Radius;
            foreach (var target in targets)
            {
                float squared = (point - ArticleRoad.Position(target.Word.Distance)).sqrMagnitude;
                if (squared > best) continue;
                nearest = target.Word;
                best = squared;
            }
            return nearest;
        }

        private Vector2 ToBoard(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(board,screen,null,out var local);
            return new Vector2(local.x+640,360-local.y);
        }

        private void SyncTargets(float dt)
        {
            // Remove spent colliders immediately, before the next physics step.
            for (int i = targets.Count-1; i >= 0; i--)
            {
                bool present = false;
                for (int j = 0; j < trail.Active.Count; j++)
                    if (trail.Active[j].Id == targets[i].Word.Id) { present = true; break; }
                if (!present) { Remove(targets[i]); targets.RemoveAt(i); }
            }
            for (int i = 0; i < trail.Active.Count; i++)
            {
                var word = trail.Active[i];
                var pos = ArticleRoad.Position(word.Distance);
                Target view = null;
                for (int j = 0; j < targets.Count; j++)
                    if (targets[j].Word.Id == word.Id) { view = targets[j]; break; }
                if (view == null)
                {
                    view = new Target { Word=word, Card=Instantiate(cardPrefab,cardLayer,false), Collider=Instantiate(targetPrefab,transform) };
                    var clue = trail.Game.Id == "articles" && trail.Round == 1 && dictionary.TryGetValue(word.Noun, out var entry)
                        ? entry.pictureClue : null;
                    view.Card.Bind(word.CardLabel,specimenGlass[(word.Id - 1) % specimenGlass.Length],clue);
                    view.Collider.Set(word.Id,ArticleRoad.ToWorld(pos));
                    targets.Add(view);
                    Debug.Log("ARTICLE SPAWN "+word.Noun+" id="+word.Id+" x="+Mathf.RoundToInt(pos.x)+" y="+Mathf.RoundToInt(pos.y));
                }
                view.Card.Place(pos);
                view.Collider.Move(ArticleRoad.ToWorld(pos));
                if (view.Blush > 0)
                {
                    view.Blush = Mathf.Max(0,view.Blush-dt);
                    view.Card.MarkWrong(view.Blush);
                }
            }
        }

        private void Remove(Target target)
        {
            target.Collider.gameObject.SetActive(false);
            target.Card.gameObject.SetActive(false);
            Destroy(target.Collider.gameObject);
            Destroy(target.Card.gameObject);
        }

        private void CycleChoice() => Choose((selectedIndex + 1) % trail.Options.Count);

        private void Choose(int index)
        {
            if (index >= trail.Options.Count) return;
            selectedIndex = index;
            selected = trail.Options[index];
            Debug.Log("ARTICLE SELECT " + selected);
            loaded.sprite = specimenGlass[index];
            loadedText.text = GrammarCatalog.Label(selected);
            hud.Select(index);
            hud.Refresh(trail);
        }

        private void Fire()
        {
            trail.StartShot();
            var direction = (aim-Origin).normalized;
            var start = Origin+direction*99;
            projectile = Instantiate(selectedIndex == 0 ? projectileA : projectileAn, transform);
            projectile.Launch(ArticleRoad.ToWorld(start), new Vector2(direction.x,-direction.y), selected);
            flying.sprite = loaded.sprite;
            flyingText.text = loadedText.text;
            flying.gameObject.SetActive(true);
            Place(flying.rectTransform,start);
            recoil = 1;
            chimes.Shoot();
        }

        private void StepShot()
        {
            int id = projectile.HitId;
            var pos = ArticleRoad.ToBoard(projectile.transform.position);
            Place(flying.rectTransform,pos);
            if (id >= 0)
            {
                var shot = projectile.Payload;
                StopShot();
                foreach (var view in targets)
                    if (view.Word.Id == id) { Resolve(view,shot); break; }
                SyncTargets(0);
            }
            else if (pos.x < -40 || pos.x > 1320 || pos.y < -40 || pos.y > 760) StopShot();
        }

        private void Resolve(Target view, Article shot)
        {
            var word = view.Word;
            ArticleHit result = trail.Hit(word.Id,shot);
            if (result == ArticleHit.Ignore) return;
            bool correct = result == ArticleHit.Correct;
            if (correct) correctSound.Play();
            else chimes.Reply(HitResult.Mismatch, false);
            Speak(word.Noun,correct);
            celebration = correct ? .85f : 1.6f;
            hud.Refresh(trail);
            hud.Feedback(correct,trail.Streak,word.Expected);
            if (correct)
            {
                burstOrigin = ArticleRoad.Position(word.Distance);
                burstRemaining = .42f;
                foreach (var spark in sparks) spark.gameObject.SetActive(true);
            }
            else
            {
                view.Blush = .8f;
                view.Card.MarkWrong(view.Blush);
            }
            Debug.Log("ARTICLE "+(correct ? "CORRECT " : "WRONG ")+word.Noun+" score="+trail.Score+" pending="+trail.Pending+" hearts="+trail.RemainingHearts+" streak="+trail.Streak+" penalties="+trail.RoundPenaltyWords);
        }

        private void Speak(string noun,bool phrase)
        {
            if (trail.Game.Id != "articles" || !dictionary.TryGetValue(noun, out var item)) return;
            LastHeard = noun;
            speech.clip = phrase ? item.phraseAudio : item.wordAudio;
            speech.Play();
        }

        private void AnimateReward(float dt)
        {
            if (burstRemaining > 0)
            {
                burstRemaining = Mathf.Max(0,burstRemaining-dt);
                float t = 1 - burstRemaining / .42f;
                for (int i = 0; i < sparks.Length; i++)
                {
                    var spark = sparks[i];
                    float angle = i * Mathf.PI * 2 / sparks.Length;
                    var radial = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                    Place(spark,burstOrigin + radial * (25 + 46 * t) + Vector2.up * (9 * t * t));
                    spark.localEulerAngles = new Vector3(0,0,45-i*40-t*25);
                    spark.localScale = Vector3.one * (1-t);
                    if (burstRemaining == 0) spark.gameObject.SetActive(false);
                }
            }
            if (celebration <= 0) return;
            celebration = Mathf.Max(0,celebration-dt);
            if (celebration <= 0) hud.ResetFeedback();
        }

        private void DrawLauncher(float dt)
        {
            var direction = (aim-Origin).normalized;
            backdrop.FollowAim(direction.x, dt);
            recoil = Mathf.Max(0,recoil-dt*6);
            swivel.localEulerAngles = new Vector3(0,0,-Mathf.Atan2(direction.x,-direction.y)*Mathf.Rad2Deg);
            var pivot = Origin-direction*recoil*6;
            Place(swivel,pivot);
            Place(loaded.rectTransform,pivot);
            for (int i = 0; i < guide.Length; i++)
            {
                Place(guide[i],pivot + direction * (100 + 12*i));
                guide[i].localEulerAngles = new Vector3(0,0,45);
            }
        }

        private void StopShot()
        {
            if (projectile) { projectile.gameObject.SetActive(false); Destroy(projectile.gameObject); projectile = null; }
            flying.gameObject.SetActive(false);
        }

        private void ShowMenu()
        {
            menuVisible = true;
            if (trail.Phase == ArticlePhase.RoundClear || trail.Phase == ArticlePhase.Won)
                GrammarProgress.MarkComplete(trail.Game, trail.Round);
            if (trail.Phase == ArticlePhase.Won)
            {
                StartCoroutine(GardenWinner.Open(gameObject.scene, trail.Game.Title, trail.Score, trail.Cleared, trail.RemainingHearts));
                return;
            }
            if (trail.Phase == ArticlePhase.Paused)
            {
                speech.Pause();
                music.Pause();
                if (projectile) projectile.PauseFlight(true);
            }
            pipAnimator.enabled = false;
            hud.Refresh(trail);
            hud.Menu(trail.Phase,trail);
            Debug.Log("ARTICLE MENU "+trail.Phase+" score="+trail.Score);
        }

        private void Advance()
        {
            bool resume = trail.Phase == ArticlePhase.Paused;
            trail.Continue();
            if (resume)
            {
                menuVisible = false;
                previewId = -1;
                speech.UnPause();
                music.UnPause();
                pipAnimator.enabled = true;
                if (projectile) projectile.PauseFlight(false);
                hud.Menu(ArticlePhase.Playing,trail);
            }
            else BeginRound();
        }
    }
}
