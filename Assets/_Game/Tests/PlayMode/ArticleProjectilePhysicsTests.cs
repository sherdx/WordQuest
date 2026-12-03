using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using WordQuest.Meadow;

namespace WordQuest.Tests
{
    public sealed class ArticleProjectilePhysicsTests
    {
        private readonly Vector2 start = new Vector2(125,79);
        private GameObject root;

        [SetUp] public void SetUp() => root = new GameObject("Physics test");
        [TearDown] public void TearDown() => Object.DestroyImmediate(root);

        [UnityTest]
        public IEnumerator FirstTaggedWordStopsShotAndIgnoresScenery()
        {
            Target(1,.5f,false);
            Target(18,2,true);
            Target(3,5,true);
            var shot = Fire();
            for (int i = 0; i < 55; i++) yield return new WaitForFixedUpdate();
            Assert.That(shot.HitId, Is.EqualTo(18));
            Assert.That(shot.GetComponent<Rigidbody2D>().linearVelocity.sqrMagnitude, Is.LessThan(.001f));
        }

        [UnityTest]
        public IEnumerator PausedFlightResumesAndTriggersOnOverlap()
        {
            var shot = Fire();
            shot.PauseFlight(true);
            var target = Target(7,4,true);
            target.Move(start);
            yield return new WaitForFixedUpdate();
            Assert.That(shot.HitId, Is.EqualTo(-1));
            shot.PauseFlight(false);
            for (int i = 0; i < 5; i++) yield return new WaitForFixedUpdate();
            Assert.That(shot.HitId, Is.EqualTo(7), $"Projectile at {shot.transform.position}, word at {target.transform.position}.");
        }

        private ArticleWordTarget Target(int id, float offset, bool word)
        {
            var go = new GameObject("Target");
            go.transform.SetParent(root.transform);
            if (word) go.tag = "WordTarget";
            var target = go.AddComponent<ArticleWordTarget>();
            target.Set(id, start + offset * Vector2.right);
            return target;
        }

        private ArticleProjectile Fire()
        {
            var go = new GameObject("Projectile");
            go.transform.SetParent(root.transform);
            var shot = go.AddComponent<ArticleProjectile>();
            var body = go.GetComponent<Rigidbody2D>();
            body.gravityScale = 0;
            go.GetComponent<CircleCollider2D>().isTrigger = true;
            go.GetComponent<CircleCollider2D>().radius = .18f;
            shot.Launch(start, Vector2.right, Article.An);
            return shot;
        }
    }
}
