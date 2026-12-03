using UnityEngine;
using UnityEngine.UI;

namespace WordQuest.Meadow
{
    // Geometry follows the same arc-length coordinates as the moving word colliders.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GlasshouseRail : MaskableGraphic
    {
        private static readonly Color32 Shadow = new Color32(23, 51, 44, 67);
        private static readonly Color32 Ink = new Color32(45, 59, 47, 255);
        private static readonly Color32 Bronze = new Color32(158, 102, 49, 255);
        private static readonly Color32 Gold = new Color32(232, 181, 95, 255);
        private static readonly Color32 Grove = new Color32(65, 98, 79, 255);

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            // Draw the recessed passage first, allowing the rail to disappear inside it.
            var recess = new Color32(25, 57, 50, 255);
            Ellipse(mesh, new Vector2(1160, 222), 42, 33, recess);
            Quad(mesh,new Vector2(1118,222),new Vector2(1202,222),
                new Vector2(1202,267),new Vector2(1118,267),recess);
            var depth = new Color32(13, 38, 39, 255);
            Ellipse(mesh,new Vector2(1160,224),32,25,depth);
            Quad(mesh,new Vector2(1128,224),new Vector2(1192,224),
                new Vector2(1192,260),new Vector2(1128,260),depth);
            var start = ArticleRoad.Position(0);
            Ellipse(mesh,start + new Vector2(0,4),31,28,Shadow);
            Ellipse(mesh,start + new Vector2(0,2),30,27.5f,new Color32(142,104,61,255));
            Ellipse(mesh,start,29,26.5f,new Color32(208,150,94,255));
            Ellipse(mesh,start - Vector2.up,26,23,new Color32(231,178,117,255));
            Strip(mesh, 0, 28, 4, Shadow);
            Strip(mesh, 0, 27.5f, 2, new Color32(142, 104, 61, 255));
            Strip(mesh, 0, 26.5f, 0, new Color32(208, 150, 94, 255));
            Strip(mesh, 0, 23, -1, new Color32(231, 178, 117, 255));
            for (int i = 1; i * 13f < ArticleRoad.Length - 32; i++)
            {
                Frame(i*13f, out var center, out _, out var side);
                float drift = Mathf.Sin(i*7.19f);
                var pebble = center + side * (drift * 20);
                float size = 1.5f + Mathf.Abs(Mathf.Sin(i*2.7f))*2.3f;
                Ellipse(mesh,pebble,size,size*.48f,new Color32(196,142,86,180),8);
                if (i%3 == 0) Ellipse(mesh,pebble-new Vector2(.4f,.65f),size*.7f,size*.26f,new Color32(251,208,151,255),8);
            }


            var burrow = start + new Vector2(6,0);
            Ellipse(mesh,burrow,18,11,new Color32(195,132,75,255));
            Ellipse(mesh,burrow + new Vector2(0,1),14,7,new Color32(106,80,59,255));
            Ellipse(mesh,burrow,10,4.5f,new Color32(82,65,52,255));

            var baseCenter = new Vector2(634, 600);
            Ellipse(mesh, baseCenter + new Vector2(3, 10), 88, 26, Shadow);
            Ellipse(mesh, baseCenter + Vector2.up * 4, 78, 26, Ink);
            Ellipse(mesh, baseCenter + Vector2.up * 1, 77, 24, Bronze);
            Ellipse(mesh, baseCenter - Vector2.up * 3, 77, 24, Gold);
            Ellipse(mesh, baseCenter - Vector2.up * 4, 72, 20, Grove);
        }

        private static void Frame(float distance, out Vector2 point, out Vector2 tangent, out Vector2 normal)
        {
            point = SmoothCenter(distance);
            tangent = (SmoothCenter(distance + 4) - SmoothCenter(distance - 4)).normalized;
            normal = new Vector2(-tangent.y, tangent.x);
        }

        private static Vector2 SmoothCenter(float distance)
        {
            float span = Mathf.Clamp(Mathf.Min(distance,ArticleRoad.Length-distance),0,15);
            return (ArticleRoad.Position(distance - span) + 2 * ArticleRoad.Position(distance)
                + ArticleRoad.Position(distance + span)) * .25f;
        }

        private static void Strip(VertexHelper mesh, float offset, float halfWidth, float drop, Color32 color)
        {
            int count = Mathf.CeilToInt(ArticleRoad.Length/5);
            for (int i = 0; i <= count; i++)
            {
                float distance = i * ArticleRoad.Length / count;
                Frame(distance, out var point, out _, out var normal);
                point.y += drop;
                int index = mesh.currentVertCount;
                float shade = Mathf.SmoothStep(0,.95f,Mathf.InverseLerp(ArticleRoad.Length-38,ArticleRoad.Length,distance));
                Color32 tone = Color.Lerp(color, new Color32(13,38,39,color.a), shade);
                float left = Mathf.Sin(distance*.044f)*1.2f + Mathf.Sin(distance*.113f)*.56f;
                float right = Mathf.Cos(distance*.064f)*1.4f + Mathf.Sin(distance*.092f)*.75f;
                Vertex(mesh, point + normal * (offset - halfWidth - left), tone);
                Vertex(mesh, point + normal * (offset + halfWidth + right), tone);
                if (i == 0) continue;
                mesh.AddTriangle(index-2, index-1, index);
                mesh.AddTriangle(index, index-1, index+1);
            }
        }

        private static void Ellipse(VertexHelper mesh, Vector2 center, float width, float height, Color32 color,int segments = 80)
        {
            int index = mesh.currentVertCount;
            Vertex(mesh, center, color);
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * 2 * Mathf.PI / segments;
                Vertex(mesh, center + new Vector2(Mathf.Cos(angle)*width, Mathf.Sin(angle)*height), color);
                if (i > 0) mesh.AddTriangle(index, index+i, index+i+1);
            }
        }

        private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 color)
        {
            int index = mesh.currentVertCount;
            Vertex(mesh,a,color);
            Vertex(mesh,b,color);
            Vertex(mesh,c,color);
            Vertex(mesh,d,color);
            mesh.AddTriangle(index,index+1,index+2);
            mesh.AddTriangle(index,index+2,index+3);
        }

        private static void Vertex(VertexHelper mesh, Vector2 point, Color32 color)
        {
            mesh.AddVert(new Vector3(point.x-640,360-point.y,0),color,Vector2.zero);
        }
    }
}
