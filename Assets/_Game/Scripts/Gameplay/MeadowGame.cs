using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static WordQuest.Meadow.TrailView;

namespace WordQuest.Meadow
{
    [RequireComponent(typeof(MeadowChimes))]
    public sealed class MeadowGame : MonoBehaviour
    {
        [SerializeField] private Sprite landscape, launcher, plaque, parchment;
        [SerializeField] private Sprite[] marbles, pictures;
        [SerializeField] private TMP_FontAsset font;
        private readonly SpellingTrail trail = new SpellingTrail();
        private readonly WordView[] rows = new WordView[2];
        private readonly Marble[] choices = new Marble[2];
        private readonly char[] choiceKeys = new char[2];
        private readonly RectTransform[] dots = new RectTransform[12];
        private TrailView ui;
        private RectTransform board, barrel, pouch, overlay;
        private Image clueIcon;
        private TextMeshProUGUI clueText, roundText, pointsText, bookText, hint, overlayTitle, overlayBody, actionLabel;
        private Image overlayIcon;
        private Marble chamber, flying;
        private MeadowChimes chimes;
        private Vector2 shotPosition, shotDirection;
        private Vector2 aim = new Vector2(710,335);
        private static readonly Vector2 Origin = new Vector2(640,612);
        private float hintTime, revealTime, recoil;
        private bool inFlight;
        private char shotLetter;
        private TrailPhase displayedPhase;
        private int lastWidth, lastHeight;
        private int choiceCount;
        public SpellingTrail Session => trail;

        private sealed class WordView
        {
            public readonly Marble[] Tiles = new Marble[3];
            public RectTransform Badge;
            public Image Picture;
            public TextMeshProUGUI Reward;
            public float Celebration;
            public float Shake;
        }

        private void Awake()
        {
            ui = new TrailView(font,plaque,parchment);
            chimes = GetComponent<MeadowChimes>();
            var canvas = new GameObject("Meadow canvas",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(transform,false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            board = Rect(canvas.transform,"Playfield",0,0,1280,720);
            board.anchorMin = board.anchorMax = new Vector2(.5f,.5f);
            Resize();
            TrailView.Image(board,"Meadow trail",landscape,640,360,1280,720);
            for (int i=0;i<dots.Length;i++)
            {
                var dot = TrailView.Image(board,"Aim dot",marbles[5],0,0,7,7);
                dot.color = new Color(1,1,.85f,.88f);
                dots[i] = dot.rectTransform;
            }
            for (int i=0;i<rows.Length;i++) rows[i] = CreateWord(i);
            barrel = Rect(board,"Swivel",Origin.x,Origin.y,0,0);
            TrailView.Image(barrel,"Letter launcher",launcher,0,-36,144,216);
            chamber = ui.Ball(board,"Loaded letter",marbles[0],Origin.x,Origin.y,49,"");
            flying = ui.Ball(board,"Flying letter",marbles[0],0,0,46,"");
            flying.Face.gameObject.SetActive(false);
            CreateHud();
            CreateOverlay();
            NewRound();
        }

        private WordView CreateWord(int index)
        {
            var view = new WordView();
            view.Badge = Rect(board,"Picture clue "+index,0,0,0,0);
            TrailView.Image(view.Badge,"Medallion",marbles[5],0,0,48,48);
            view.Picture = TrailView.Image(view.Badge,"Picture",null,0,-1,37,37);
            for (int i=0;i<3;i++) view.Tiles[i] = ui.Ball(board,"Trail marble "+index+"."+i,marbles[0],0,0,58,"");
            view.Reward = ui.Text(board,"Word reward","",0,0,230,48,28,Cream);
            var shadow = view.Reward.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.1f,.14f,.13f,.96f);
            shadow.effectDistance = new Vector2(1,-2);
            return view;
        }

        private void CreateHud()
        {
            var title = ui.Panel(board,"Title plaque",false,157,56,270,82).transform;
            ui.Text(title,"Game name","WordQuest",135,31,245,43,36,Cream);
            roundText = ui.Text(title,"Trail number","",135,61,245,24,15,Gold);
            roundText.characterSpacing = 6;

            var card = ui.Panel(board,"Word clue",true,640,56,408,82).transform;
            clueIcon = TrailView.Image(card,"Picture",pictures[0],47,41,52,52);
            var label = ui.Text(card,"Caption","PICTURE CLUE",242,25,308,20,14,new Color32(108,79,45,255),TextAlignmentOptions.Left);
            label.characterSpacing = 6;
            clueText = ui.Text(card,"Clue sentence","",242,52,308,34,23,Ink,TextAlignmentOptions.Left);

            var score = ui.Panel(board,"Score plaque",false,1040,56,226,82).transform;
            bookText = ui.Text(score,"Word count","",113,25,204,25,16,Gold);
            pointsText = ui.Text(score,"Points","",113,54,204,36,27,Cream);
            var pause = ui.Panel(board,"Pause button",false,1211,56,80,82).transform;
            for (int i=0;i<2;i++)
            {
                var bar = TrailView.Image(pause,"Pause bar",null,32+i*15,41,8,26);
                bar.color = Cream;
            }

            pouch = ui.Panel(board,"Letter pouch",false,178,638,310,122).rectTransform;
            var pouchTitle = ui.Text(pouch,"Pouch label","LETTER POUCH",155,23,285,24,17,Gold);
            pouchTitle.characterSpacing = 8;
            for (int i=0;i<choices.Length;i++)
                choices[i] = ui.Ball(pouch,"Select letter "+i,marbles[i],115+i*80,77,60,"");

            var help = ui.Panel(board,"Help",true,1066,645,380,106).transform;
            hint = ui.Text(help,"Aim instruction","",190,37,354,37,22,Ink);
            ui.Text(help,"Controls","Click to fire   /   Space to swap",190,75,350,27,17,new Color32(97,77,55,255));

            var goal = ui.Panel(board,"Trail objective",false,640,685,312,44).transform;
            ui.Text(goal,"Objective","Fill the gaps before the tunnel",156,21,292,30,17,Cream);
        }

        private void CreateOverlay()
        {
            overlay = Rect(board,"Round menu",640,360,1280,720);
            var dim = TrailView.Image(overlay,"Scrim",null,640,360,1280,720);
            dim.color = new Color(.025f,.12f,.16f,.64f);
            var panel = ui.Panel(overlay,"Book card",true,640,360,530,348).transform;
            overlayIcon = TrailView.Image(panel,"Word illustration",pictures[0],265,65,84,84);
            overlayTitle = ui.Text(panel,"Heading","",265,140,495,59,40,Ink);
            overlayBody = ui.Text(panel,"Message","",265,209,488,80,21,Ink);
            var action = ui.Panel(panel,"Continue button",false,265,295,260,62).transform;
            actionLabel = ui.Text(action,"Action","",130,30,245,49,24,Cream);
            overlay.gameObject.SetActive(false);
        }

        private void Resize()
        {
            lastWidth = Screen.width;
            lastHeight = Screen.height;
            board.localScale = Vector3.one * Mathf.Min(lastWidth/1280f,lastHeight/720f);
        }

        private void NewRound()
        {
            inFlight = false;
            flying.Face.gameObject.SetActive(false);
            overlay.gameObject.SetActive(false);
            revealTime = 0;
            displayedPhase = TrailPhase.Playing;
            aim = SpellingTrail.SlotPosition(trail.Words[0],trail.Words[0].NextGap);
            for (int i=0;i<rows.Length;i++)
            {
                var row = rows[i];
                row.Picture.sprite = pictures[trail.Words[i].Picture];
                row.Badge.gameObject.SetActive(true);
                row.Celebration = row.Shake = 0;
                row.Reward.text = "";
                foreach (var tile in row.Tiles) tile.Face.gameObject.SetActive(true);
            }
            SetHint("Aim at a missing letter",0);
            Refresh();
            DrawWorld(0);
            Debug.Log("WordQuest round "+trail.Round+" ready");
        }

        private void Refresh()
        {
            roundText.text = "MEADOW TRAIL   "+trail.Round+" / 3";
            bookText.text = "WORDS   "+trail.Spelled+" / "+SpellingTrail.TotalWords;
            pointsText.text = trail.Score+" points";
            choiceCount = 0;
            TrailWord focus = null;
            for (int i=0;i<rows.Length;i++)
            {
                var word = trail.Words[i];
                for (int j=0;j<3;j++)
                {
                    bool blank = word.IsBlank(j);
                    string symbol = blank ? (j==word.NextGap ? "?" : "_") : word.Text[j].ToString();
                    rows[i].Tiles[j].Set(marbles[blank ? 4 : word.Palette],symbol);
                    rows[i].Tiles[j].Letter.color = blank ? Gold : Color.white;
                }
                if (word.Complete) continue;
                char key = word.Text[word.NextGap];
                if (choiceCount == 0 || choiceKeys[0] != key)
                {
                    choiceKeys[choiceCount] = key;
                    var choice = choices[choiceCount++];
                    choice.Set(marbles[word.Palette],key.ToString());
                }
                if (key == trail.Loaded && focus == null) focus = word;
            }
            for (int i=0;i<choices.Length;i++)
            {
                choices[i].Face.gameObject.SetActive(i<choiceCount);
                Place(choices[i].Rect,new Vector2(choiceCount==1 ? 155 : 115+i*80,77));
                choices[i].Rect.localScale = Vector3.one * (i<choiceCount && choiceKeys[i]==trail.Loaded ? 1.10f : .85f);
            }
            if (focus != null)
            {
                chamber.Set(marbles[focus.Palette],trail.Loaded.ToString());
                clueIcon.sprite = pictures[focus.Picture];
                clueText.text = focus.Clue;
            }
        }

        private void Update()
        {
            if (lastWidth!=Screen.width || lastHeight!=Screen.height) Resize();
            var mouse = Mouse.current;
            var keys = Keyboard.current;
            bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
            Vector2 pointer = mouse != null ? ScreenToBoard(mouse.position.ReadValue()) : aim;
            if (keys != null && keys.escapeKey.wasPressedThisFrame)
            {
                trail.TogglePause();
                ShowPhase();
                return;
            }
            if (trail.Phase != TrailPhase.Playing)
            {
                if (trail.Phase != TrailPhase.Paused && revealTime>0)
                {
                    revealTime -= Time.deltaTime;
                    DrawWorld(Time.deltaTime);
                    if (revealTime<=0) ShowPhase();
                    return;
                }
                if ((click && Inside(pointer,640,481,260,64)) || (keys!=null && keys.enterKey.wasPressedThisFrame))
                    Advance();
                return;
            }
            if (click && Inside(pointer,1211,56,80,82))
            {
                trail.TogglePause();
                ShowPhase();
                return;
            }
            if (keys!=null && keys.spaceKey.wasPressedThisFrame) { trail.Cycle(); Refresh(); }
            if (click && Inside(pointer,178,638,310,122))
            {
                for (int i=0;i<choiceCount;i++)
                {
                    var center = new Vector2(23 + (choiceCount==1 ? 155 : 115+i*80),654);
                    if ((pointer-center).sqrMagnitude<38*38 && trail.Select(choiceKeys[i])) Refresh();
                }
                click = false;
            }
            if (pointer.x>=0 && pointer.x<=1280 && pointer.y>102 && pointer.y<Origin.y-32 &&
                mouse!=null && (click || mouse.delta.ReadValue().sqrMagnitude>.001f)) aim = pointer;
            float dt = Time.deltaTime;
            if (keys!=null)
            {
                float turn = (keys.rightArrowKey.isPressed ? 1:0) - (keys.leftArrowKey.isPressed ? 1:0);
                if (turn!=0)
                {
                    float angle = Mathf.Atan2(aim.x-Origin.x,Origin.y-aim.y)+turn*1.7f*dt;
                    angle = Mathf.Clamp(angle,-1.23f,1.23f);
                    aim = Origin+new Vector2(Mathf.Sin(angle),-Mathf.Cos(angle))*450;
                }
            }
            bool shoot = click && pointer.y>102 && pointer.y<Origin.y-32 && pointer.x>=0 && pointer.x<=1280;
            if (keys!=null && keys.enterKey.wasPressedThisFrame) shoot=true;
            if (shoot && !inFlight) Fire();
            trail.Tick(dt);
            if (trail.Phase == TrailPhase.Escaped)
            {
                StopProjectile();
                ShowPhase();
                return;
            }
            if (inFlight) MoveProjectile(dt);
            if (hintTime>0 && (hintTime-=dt)<=0) hint.text = "Aim at a missing letter";
            DrawWorld(dt);
        }

        public Vector2 ScreenToBoard(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(board,screen,null,out var local);
            return new Vector2(local.x+640,360-local.y);
        }

        private static bool Inside(Vector2 p,float x,float y,float w,float h) =>
            Mathf.Abs(p.x-x)<=w*.5f && Mathf.Abs(p.y-y)<=h*.5f;

        private void Fire()
        {
            trail.StartShot();
            shotDirection = (aim-Origin).normalized;
            shotPosition = Origin+shotDirection*93;
            shotLetter = trail.Loaded;
            flying.Set(chamber.Face.sprite,shotLetter.ToString());
            Place(flying.Rect,shotPosition);
            flying.Face.gameObject.SetActive(true);
            inFlight = true;
            recoil = 1;
            chimes.Shoot();
        }

        private void MoveProjectile(float dt)
        {
            Vector2 before = shotPosition;
            Vector2 segment = shotDirection*(850*dt);
            shotPosition += segment;
            float best = float.PositiveInfinity;
            int row = -1, tile=-1;
            for (int i=0;i<rows.Length;i++)
            {
                var word = trail.Words[i];
                if (word.Complete) continue;
                for (int j=0;j<3;j++)
                {
                    var center = SpellingTrail.SlotPosition(word,j);
                    // Earliest line-circle intersection also handles slow frames without tunnelling.
                    float along = Vector2.Dot(center-before,shotDirection);
                    float normal2 = (center-before).sqrMagnitude-along*along;
                    const float radius = 38f;
                    if (normal2>radius*radius) continue;
                    float half = Mathf.Sqrt(Mathf.Max(0,radius*radius-normal2));
                    float entry = Mathf.Max(0,along-half);
                    if (along+half>=0 && entry<=segment.magnitude && entry<best)
                    { best=entry; row=i; tile=j; }
                }
            }
            Place(flying.Rect,shotPosition);
            if (row>=0)
            {
                ResolveShot(row,tile);
                StopProjectile();
            }
            else if (shotPosition.y < -35 || shotPosition.x < -35 || shotPosition.x>1315)
            {
                SetHint("Try aiming at a gap",2);
                StopProjectile();
            }
        }

        private void StopProjectile()
        {
            inFlight = false;
            flying.Face.gameObject.SetActive(false);
        }

        private void ResolveShot(int index,int tile)
        {
            var word = trail.Words[index];
            var result = trail.Hit(index,tile,shotLetter);
            if (result==HitResult.Ignore) return;
            chimes.Reply(result,trail.Phase==TrailPhase.Won);
            if (result==HitResult.Mismatch)
            {
                rows[index].Shake = .32f;
                SetHint("Try "+word.Text[word.NextGap]+" for "+word.Text+"!",3.0f);
                return;
            }
            Debug.Log("WordQuest filled "+shotLetter+" in "+word.Text+" ("+result+")");
            if (result==HitResult.Spelled)
            {
                rows[index].Celebration = 1.05f;
                rows[index].Reward.text = word.Text+"   +100";
                SetHint("You spelled "+word.Text+"!",2);
                if (trail.Phase!=TrailPhase.Playing) revealTime=1.10f;
            }
            else SetHint("One more letter for "+word.Text+"!",2.5f);
            Refresh();
        }

        private void SetHint(string value,float duration) { hint.text=value; hintTime=duration; }

        private void DrawWorld(float dt)
        {
            for (int i=0;i<rows.Length;i++)
            {
                var row=rows[i];
                var word=trail.Words[i];
                row.Celebration=Mathf.Max(0,row.Celebration-dt);
                row.Shake=Mathf.Max(0,row.Shake-dt);
                bool visible = !word.Complete || row.Celebration>0;
                if (!visible && !row.Tiles[0].Face.gameObject.activeSelf) continue;
                Vector2 mid = SpellingTrail.SlotPosition(word,1);
                Place(row.Badge,mid+new Vector2(0,-52));
                row.Badge.gameObject.SetActive(!word.Complete);
                for (int j=0;j<3;j++)
                {
                    var tile=row.Tiles[j];
                    tile.Face.gameObject.SetActive(visible);
                    Vector2 p = SpellingTrail.SlotPosition(word,j);
                    if (row.Shake>0) p.x += Mathf.Sin(row.Shake*75)*row.Shake*17;
                    float bounce = row.Celebration>0 ? Mathf.Sin(Mathf.PI*(1-row.Celebration/1.05f))*11 : 0;
                    Place(tile.Rect,p+Vector2.down*bounce);
                }
                Place(row.Reward.rectTransform,mid+new Vector2(0,-76+(row.Celebration*21)));
                row.Reward.gameObject.SetActive(row.Celebration>0);
            }
            var direction = (aim-Origin).normalized;
            barrel.localEulerAngles = new Vector3(0,0,-Mathf.Atan2(direction.x,-direction.y)*Mathf.Rad2Deg);
            recoil=Mathf.Max(0,recoil-dt*6);
            Place(barrel,Origin-direction*(recoil*7));
            for (int i=0;i<dots.Length;i++)
            {
                float distance = 115 + i*17;
                dots[i].gameObject.SetActive(distance<(aim-Origin).magnitude-18);
                Place(dots[i],Origin+direction*distance);
            }
        }

        private void ShowPhase()
        {
            displayedPhase = trail.Phase;
            if (displayedPhase == TrailPhase.Playing)
            {
                overlay.gameObject.SetActive(false);
                return;
            }
            overlayIcon.sprite = pictures[trail.Words[0].Picture];
            switch (displayedPhase)
            {
                case TrailPhase.Paused:
                    overlayTitle.text="Taking a break?";
                    overlayBody.text="Your letters will wait right here.";
                    actionLabel.text="Keep playing"; break;
                case TrailPhase.Escaped:
                    overlayTitle.text="Try this trail again";
                    overlayBody.text="A word reached the tunnel.\nYou can practise the same two words.";
                    actionLabel.text="Try again"; break;
                case TrailPhase.RoundClear:
                    overlayTitle.text="Trail complete!";
                    overlayBody.text="You spelled "+trail.Words[0].Text+" and "+trail.Words[1].Text+".\nReady for two new words?";
                    actionLabel.text="Next trail"; break;
                case TrailPhase.Won:
                    overlayTitle.text="You spelled all six!";
                    overlayBody.text="CAT, DOG, SUN, HEN, PIG and FOX\n"+trail.Score+" points";
                    actionLabel.text="Play again"; break;
            }
            overlay.gameObject.SetActive(true);
        }

        private void Advance()
        {
            bool resume = trail.Phase==TrailPhase.Paused;
            trail.Continue();
            if (resume) ShowPhase(); else NewRound();
        }
    }
}
