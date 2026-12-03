using UnityEngine;

namespace WordQuest.Meadow
{
    public sealed class GardenBackdrop : MonoBehaviour
    {
        [SerializeField] private RectTransform landscape;
        [SerializeField, Range(0, 10)] private float horizontalTravel = 5f;
        private Vector2 center;

        private void Awake() => center = landscape.anchoredPosition;

        public void FollowAim(float screenDirection, float delta)
        {
            var target = center - Vector2.right * (screenDirection * horizontalTravel);
            landscape.anchoredPosition = Vector2.Lerp(landscape.anchoredPosition, target, 1 - Mathf.Exp(-4 * delta));
        }
    }
}
