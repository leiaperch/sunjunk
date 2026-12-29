using UnityEngine;
using UnityEngine.UI;

namespace Coop.UI
{
    /// <summary>Polygone convexe, disque, anneau ou secteur, avec un bord adouci d'un pixel.</summary>
    [UnityEngine.RequireComponent(typeof(UnityEngine.CanvasRenderer))]
    internal sealed class ShapeGraphic : MaskableGraphic
    {
        private const int Segments = 48;

        private Vector2[] corners;
        private bool round;
        private float thickness, fill = 1;

        /// <summary>Sommets en fractions du rectangle, y vers le bas comme un clip-path CSS.</summary>
        public void SetPolygon(Vector2[] points, float border = 0)
        {
            corners = points;
            round = false;
            thickness = border;
            SetVerticesDirty();
        }

        public void SetDisc(float border = 0)
        {
            round = true;
            thickness = border;
            SetVerticesDirty();
        }

        /// <summary>Part d'un disque, de 0 à 1, dans le sens horaire depuis midi.</summary>
        public float Fill
        {
            get => fill;
            set
            {
                if (Mathf.Approximately(fill, value)) return;
                fill = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            float feather = canvas != null ? 1f / canvas.scaleFactor : 1f;
            if (round) Round(vh, r, feather);
            else Polygon(vh, r, feather);
        }

        private void Round(VertexHelper vh, Rect r, float feather)
        {
            if (fill <= 0) return;
            float share = Mathf.Min(1, fill);
            int steps = Mathf.Max(1, Mathf.CeilToInt(Segments * share));
            float radius = Mathf.Min(r.width, r.height) / 2;
            Vector2 center = r.center;
            float inner = thickness > 0 ? radius - thickness : 0;
            Color32 solid = color;
            Color32 clear = new Color(color.r, color.g, color.b, 0);
            for (int i = 0; i <= steps; i++)
            {
                float a = share * i / steps * Mathf.PI * 2;
                var dir = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                vh.AddVert(center + dir * inner, solid, Vector2.zero);
                vh.AddVert(center + dir * radius, solid, Vector2.zero);
                vh.AddVert(center + dir * (radius + feather), clear, Vector2.zero);
                if (i == 0) continue;
                int b = (i - 1) * 3, n = i * 3;
                Quad(vh, b, b + 1, n + 1, n);
                Quad(vh, b + 1, b + 2, n + 2, n + 1);
            }
        }

        private void Polygon(VertexHelper vh, Rect r, float feather)
        {
            if (corners == null)
            {
                Color32 c = color;
                vh.AddVert(new Vector3(r.xMin, r.yMin), c, Vector2.zero);
                vh.AddVert(new Vector3(r.xMin, r.yMax), c, Vector2.zero);
                vh.AddVert(new Vector3(r.xMax, r.yMax), c, Vector2.zero);
                vh.AddVert(new Vector3(r.xMax, r.yMin), c, Vector2.zero);
                Quad(vh, 0, 1, 2, 3);
                return;
            }
            Color32 solid = color;
            Color32 clear = new Color(color.r, color.g, color.b, 0);
            int count = corners.Length;
            Vector2 center = Vector2.zero;
            for (int i = 0; i < count; i++) center += Point(r, i);
            center /= count;
            for (int i = 0; i < count; i++)
            {
                Vector2 p = Point(r, i);
                Vector2 before = Inward(Point(r, (i + count - 1) % count), p, center);
                Vector2 after = Inward(p, Point(r, (i + 1) % count), center);
                // onglet : décalage constant de chaque côté, borné sur les angles aigus
                Vector2 miter = (before + after) / Mathf.Max(0.25f, 1 + Vector2.Dot(before, after));
                vh.AddVert(thickness > 0 ? p + miter * thickness : center, solid, Vector2.zero);
                vh.AddVert(p, solid, Vector2.zero);
                vh.AddVert(p - miter * feather, clear, Vector2.zero);
            }
            for (int i = 0; i < count; i++)
            {
                int b = i * 3, n = (i + 1) % count * 3;
                Quad(vh, b, b + 1, n + 1, n);
                Quad(vh, b + 1, b + 2, n + 2, n + 1);
            }
        }

        private static Vector2 Inward(Vector2 a, Vector2 b, Vector2 center)
        {
            Vector2 normal = new Vector2(a.y - b.y, b.x - a.x).normalized;
            return Vector2.Dot(normal, center - a) < 0 ? -normal : normal;
        }

        private Vector2 Point(Rect r, int i) =>
            new Vector2(r.xMin + corners[i].x * r.width, r.yMax - corners[i].y * r.height);

        private static void Quad(VertexHelper vh, int a, int b, int c, int d)
        {
            vh.AddTriangle(a, b, c);
            vh.AddTriangle(c, d, a);
        }
    }
}
