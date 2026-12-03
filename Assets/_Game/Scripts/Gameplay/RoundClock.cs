using TMPro;
using UnityEngine;

namespace WordQuest.Meadow
{
    public sealed class RoundClock : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField, Min(1f)] private float firstLevelSeconds = 120f;
        [SerializeField, Min(0f)] private float extraSecondsPerLevel = 30f;
        private int displayed;
        public float Remaining { get; private set; }

        public void Begin(int level)
        {
            Remaining = firstLevelSeconds + (level - 1) * extraSecondsPerLevel;
            displayed = -1;
            Refresh();
        }

        public bool Tick(float delta)
        {
            Remaining = Mathf.Max(0, Remaining - Mathf.Max(0, delta));
            Refresh();
            return Remaining <= 0;
        }

        private void Refresh()
        {
            int seconds = Mathf.CeilToInt(Remaining);
            if (seconds == displayed) return;
            displayed = seconds;
            label.text = $"Time  {seconds / 60}:{seconds % 60:00}";
            label.color = seconds <= 15 ? new Color32(146, 33, 59, 255) : TrailView.Ink;
        }
    }
}
