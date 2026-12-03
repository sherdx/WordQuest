using UnityEngine;

namespace WordQuest.Meadow
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CircleCollider2D))]
    public sealed class ArticleWordTarget : MonoBehaviour
    {
        public int Id { get; private set; } = -1;

        private void Reset() => ConfigureCollider();
        private void Awake() => ConfigureCollider();

        private void ConfigureCollider()
        {
            var circle = GetComponent<CircleCollider2D>();
            circle.radius = ArticleCardView.Radius * .01f;
            circle.isTrigger = true;
        }

        public void Set(int id, Vector2 worldPosition)
        {
            Id = id;
            Move(worldPosition);
        }

        public void Move(Vector2 worldPosition)
        {
            transform.position = worldPosition;
        }
    }
}
