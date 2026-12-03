using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WordQuest.Tests
{
    public sealed class ProjectConfigurationTests
    {
        [Test]
        public void DesktopPlayerUsesResizableFullHdWindow()
        {
            Assert.That(PlayerSettings.productName, Is.EqualTo("WordQuest"));
            Assert.That(PlayerSettings.defaultScreenWidth, Is.EqualTo(1920));
            Assert.That(PlayerSettings.defaultScreenHeight, Is.EqualTo(1080));
            Assert.That(PlayerSettings.resizableWindow, Is.True);
            Assert.That(PlayerSettings.fullScreenMode, Is.EqualTo(FullScreenMode.Windowed));
        }

        [Test]
        public void AssetsUseTextSerializationAndUniversal2D()
        {
            Assert.That(EditorSettings.serializationMode, Is.EqualTo(SerializationMode.ForceText));
            Assert.That(EditorSettings.defaultBehaviorMode, Is.EqualTo(EditorBehaviorMode.Mode2D));
            Assert.That(GraphicsSettings.currentRenderPipeline, Is.TypeOf<UniversalRenderPipelineAsset>());
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            Assert.That(pipeline.rendererDataList[0].GetType().Name, Is.EqualTo("Renderer2DData"));
        }
    }
}
