using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using WordQuest.Meadow;

namespace WordQuest.Tests
{
    public sealed class MeadowPlayTests
    {
        private Mouse mouse;
        private Keyboard keyboard;
        private MeadowGame game;
        private InputSettings.BackgroundBehavior oldBackground;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode oldEditorRouting;
#endif

        [UnitySetUp]
        public IEnumerator OpenTrail()
        {
            oldBackground=InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            oldEditorRouting=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            yield return SceneManager.LoadSceneAsync("MeadowTrail");
            yield return null;
            game = Object.FindFirstObjectByType<MeadowGame>();
            Assert.That(game,Is.Not.Null);
            mouse=InputSystem.AddDevice<Mouse>();
            keyboard=InputSystem.AddDevice<Keyboard>();
        }

        [UnityTearDown]
        public IEnumerator RemoveDevices()
        {
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior=oldBackground;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode=oldEditorRouting;
#endif
            yield return null;
        }

        private IEnumerator Click(Vector2 board)
        {
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            var pos=new Vector2(Screen.width*.5f+(board.x-640)*scale,Screen.height*.5f-(board.y-360)*scale);
            InputSystem.QueueStateEvent(mouse,new MouseState {position=pos, buttons=1});
            yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState {position=pos});
            yield return null;
        }

        private IEnumerator KeyTap(Key key)
        {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
        }

        private IEnumerator ShootGap(int wordIndex)
        {
            var word=game.Session.Words[wordIndex];
            int slot=word.NextGap;
            Assert.That(game.Session.Loaded,Is.EqualTo(word.Text[slot]));
            yield return Click(SpellingTrail.SlotPosition(word,slot));
            float deadline=Time.realtimeSinceStartup+4;
            while(word.IsBlank(slot) && Time.realtimeSinceStartup<deadline) yield return null;
            Assert.That(word.IsBlank(slot),Is.False,word.Text+" gap "+slot);
        }

        [UnityTest]
        public IEnumerator MouseCanCompleteEveryTrailAndReplay()
        {
            for(int round=1;round<=3;round++)
            {
                Assert.That(game.Session.Round,Is.EqualTo(round));
                for(int i=0;i<2;i++)
                    while(!game.Session.Words[i].Complete) yield return ShootGap(i);
                Assert.That(game.Session.Spelled,Is.EqualTo(round*2));
                Assert.That(game.Session.Phase,Is.EqualTo(round==3 ? TrailPhase.Won : TrailPhase.RoundClear));
                yield return new WaitForSeconds(1.3f);
                yield return Click(new Vector2(640,481));
            }
            Assert.That(game.Session.Round,Is.EqualTo(1));
            Assert.That(game.Session.Score,Is.Zero);
        }

        [UnityTest]
        public IEnumerator PauseSwapWrongHitAndRetryUseRealInput()
        {
            yield return KeyTap(Key.Escape);
            Assert.That(game.Session.Phase,Is.EqualTo(TrailPhase.Paused));
            yield return Click(new Vector2(640,481));
            yield return KeyTap(Key.Space);
            Assert.That(game.Session.Loaded,Is.EqualTo('O'));
            yield return Click(SpellingTrail.SlotPosition(game.Session.Words[0],1));
            yield return new WaitForSeconds(.8f);
            Assert.That(game.Session.Words[0].IsBlank(1),Is.True);
            Assert.That(game.Session.Score,Is.Zero);
            yield return Click(new Vector2(138,654));
            Assert.That(game.Session.Loaded,Is.EqualTo('A'));
            yield return ShootGap(0);
            // Advance model time, then let the live view observe the escape naturally.
            var remaining=game.Session.Words[1];
            float toMouth=(SpellingTrail.TunnelX-SpellingTrail.Spacing-remaining.CenterX)/8f;
            game.Session.Tick(toMouth-.12f);
            yield return new WaitForSeconds(.4f);
            Assert.That(game.Session.Phase,Is.EqualTo(TrailPhase.Escaped));
            yield return Click(new Vector2(640,481));
            Assert.That(game.Session.Score,Is.Zero);
            Assert.That(game.Session.Phase,Is.EqualTo(TrailPhase.Playing));
        }
    }
}
