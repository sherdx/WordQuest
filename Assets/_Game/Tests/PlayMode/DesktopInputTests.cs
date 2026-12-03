using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace WordQuest.Tests
{
    public sealed class DesktopInputTests
    {
        [UnityTest]
        public IEnumerator InputSystemReceivesKeyboardAndMouse()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                InputSystem.QueueStateEvent(mouse, new MouseState
                {
                    buttons = 1,
                    position = new Vector2(32, 48)
                });
                InputSystem.Update();

                Assert.That(keyboard.spaceKey.isPressed, Is.True);
                Assert.That(mouse.leftButton.isPressed, Is.True);
                Assert.That(mouse.position.ReadValue(), Is.EqualTo(new Vector2(32, 48)));
                Assert.That(Application.targetFrameRate, Is.EqualTo(60));
                yield return null;
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
            }
        }
    }
}
