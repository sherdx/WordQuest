using UnityEngine;

namespace WordQuest.Meadow
{
    public static class ArticleRoad
    {
        // The first ten markers reproduce the opening layout in front-to-back order.
        private static readonly Vector2[] path = {
            new Vector2(954,221), new Vector2(859,225), new Vector2(697,217),
            new Vector2(549,203), new Vector2(396,182), new Vector2(249,170),
            new Vector2(194,169), new Vector2(158,180), new Vector2(141,195),
            new Vector2(139,214), new Vector2(153,236), new Vector2(181,254),
            new Vector2(218,278), new Vector2(266,305), new Vector2(345,325),
            new Vector2(453,341), new Vector2(551,356), new Vector2(638,364),
            new Vector2(722,369), new Vector2(812,367), new Vector2(900,364),
            new Vector2(974,356), new Vector2(1047,338), new Vector2(1105,310),
            new Vector2(1142,279), new Vector2(1160,245)
        };
        private static readonly int[] openingMarkers = { 21,19,17,15,13,5,4,3,2,1 };
        public static int OpeningCount => openingMarkers.Length;
        public static float OpeningDistance(int index) => distances[openingMarkers[index]];

        private static readonly float[] distances = BuildDistances();

        public static float Length => distances[distances.Length - 1];

        private static float[] BuildDistances()
        {
            var result = new float[path.Length];
            for (int i = 1; i < result.Length; i++)
            {
                float segment = Vector2.Distance(path[i - 1], path[i]);
                result[i] = result[i - 1] + segment;
            }
            return result;
        }

        // Distance and position are both measured in board pixels.
        public static Vector2 Position(float distance)
        {
            for (int i = 1; i < distances.Length; i++)
            {
                if (distance <= distances[i])
                {
                    float t = Mathf.InverseLerp(distances[i - 1], distances[i], distance);
                    return Vector2.Lerp(path[i - 1], path[i], t);
                }
            }
            return path[path.Length - 1];
        }

        public static Vector2 ToWorld(Vector2 board)
        {
            return new Vector2((board.x - 640f) * 0.01f, (360f - board.y) * 0.01f);
        }

        public static Vector2 ToBoard(Vector2 world)
        {
            return new Vector2(world.x * 100f + 640f, 360f - world.y * 100f);
        }
    }
}
