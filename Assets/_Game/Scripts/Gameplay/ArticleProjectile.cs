using UnityEngine;

namespace WordQuest.Meadow
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class ArticleProjectile : MonoBehaviour
    {
        [SerializeField, Min(.1f)] private float speed = 8.5f;
        public Article Payload;
        private Rigidbody2D body;
        private int hitId = -1;

        private void Awake() => body = GetComponent<Rigidbody2D>();

        public void Launch(Vector2 origin, Vector2 direction, Article article)
        {
            Payload = article;
            hitId = -1;
            transform.position = origin;
            body.position = origin;
            body.linearVelocity = Vector2.zero;
            body.AddForce(direction.normalized * (body.mass * speed), ForceMode2D.Impulse);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (hitId >= 0 || !other.CompareTag("WordTarget")) return;
            if (!other.TryGetComponent<ArticleWordTarget>(out var target) || target.Id < 0) return;
            hitId = target.Id;
            body.linearVelocity = Vector2.zero;
        }

        public int HitId => hitId;
        public void PauseFlight(bool paused)
        {
            body.simulated = !paused;
            if (!paused) body.WakeUp();
        }
    }
}
