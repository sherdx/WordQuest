using NUnit.Framework;
using UnityEngine;
using WordQuest.Meadow;

namespace WordQuest.Tests
{
    public sealed class ArticleRoadTests
    {
        [Test]
        public void SamplesBySegmentDistanceBetweenWaypoints()
        {
            Vector2 start = new Vector2(954,221), end = new Vector2(859,225);
            Vector2 halfway = ArticleRoad.Position(Vector2.Distance(start,end)/2);
            Assert.That(Vector2.Distance(halfway,(start+end)/2),Is.LessThan(.001f));
        }

        [Test]
        public void StopsAtTheEndpoints()
        {
            Assert.AreEqual(new Vector2(954, 221), ArticleRoad.Position(-1f));
            Assert.AreEqual(new Vector2(1160, 245), ArticleRoad.Position(ArticleRoad.Length));
            Assert.AreEqual(new Vector2(1160, 245), ArticleRoad.Position(ArticleRoad.Length + 1f));
        }

        [Test]
        public void ConvertsBetweenBoardPixelsAndWorldUnits()
        {
            Assert.AreEqual(Vector2.zero, ArticleRoad.ToWorld(new Vector2(640, 360)));
            var board = new Vector2(725f, 285f);
            var world = ArticleRoad.ToWorld(board);
            Assert.That(Vector2.Distance(world, new Vector2(0.85f, 0.75f)), Is.LessThan(0.0001f));
            Assert.That(Vector2.Distance(ArticleRoad.ToBoard(world), board), Is.LessThan(0.001f));
        }
    }
}
