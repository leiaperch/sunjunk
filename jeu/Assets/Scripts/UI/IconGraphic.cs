using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Coop.UI
{
    /// <summary>Icône vectorielle du prototype ; la couleur du Graphic remplace currentColor.</summary>
    [UnityEngine.RequireComponent(typeof(UnityEngine.CanvasRenderer))]
    public sealed class IconGraphic : MaskableGraphic
    {
        private const float Box = 24;
        private const int CapSides = 8;

        private string icon;

        public static IconGraphic Create(Transform parent, string name, float size, Color color)
        {
            RectTransform rect = Ui.Node("Icone " + name, parent);
            rect.sizeDelta = new Vector2(size, size);
            var graphic = rect.gameObject.AddComponent<IconGraphic>();
            graphic.raycastTarget = false;
            graphic.color = color;
            graphic.SetIcon(name);
            return graphic;
        }

        internal void SetIcon(string name)
        {
            icon = name;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (icon == null) return;
            Rect r = GetPixelAdjustedRect();
            List<IconShape> shapes = IconPaths.Get(icon);
            foreach (IconShape shape in shapes)
            {
                if (shape.Fill != null) Fill(vh, r, shape, Tint(shape.Fill));
                if (shape.Stroke != null) Stroke(vh, r, shape, Tint(shape.Stroke));
            }
        }

        private Color32 Tint(string hex)
        {
            if (hex.Length == 0) return color;
            ColorUtility.TryParseHtmlString(hex, out Color fixedColor);
            fixedColor.a *= color.a;
            return fixedColor;
        }

        private static Vector2 Map(Rect r, float[] p) =>
            new Vector2(r.xMin + p[0] / Box * r.width, r.yMax - p[1] / Box * r.height);

        private static void Fill(VertexHelper vh, Rect r, IconShape shape, Color32 tint)
        {
            for (int l = 0; l < shape.Loops.Count; l++)
            {
                int start = vh.currentVertCount;
                foreach (float[] p in shape.Loops[l]) vh.AddVert(Map(r, p), tint, Vector2.zero);
                int[] t = shape.Triangles[l];
                for (int i = 0; i < t.Length; i += 3) vh.AddTriangle(start + t[i], start + t[i + 1], start + t[i + 2]);
            }
        }

        private static void Stroke(VertexHelper vh, Rect r, IconShape shape, Color32 tint)
        {
            float half = IconPaths.StrokeWidth / 2 / Box * r.width;
            for (int l = 0; l < shape.Loops.Count; l++)
            {
                List<float[]> loop = shape.Loops[l];
                int segments = shape.Closed[l] ? loop.Count : loop.Count - 1;
                for (int i = 0; i < segments; i++)
                {
                    Vector2 a = Map(r, loop[i]), b = Map(r, loop[(i + 1) % loop.Count]);
                    Vector2 dir = (b - a).normalized;
                    Vector2 side = new Vector2(-dir.y, dir.x) * half;
                    int n = vh.currentVertCount;
                    vh.AddVert(a + side, tint, Vector2.zero);
                    vh.AddVert(b + side, tint, Vector2.zero);
                    vh.AddVert(b - side, tint, Vector2.zero);
                    vh.AddVert(a - side, tint, Vector2.zero);
                    vh.AddTriangle(n, n + 1, n + 2);
                    vh.AddTriangle(n + 2, n + 3, n);
                }
                foreach (float[] p in loop) Cap(vh, Map(r, p), half, tint);
            }
        }

        private static void Cap(VertexHelper vh, Vector2 at, float radius, Color32 tint)
        {
            int n = vh.currentVertCount;
            vh.AddVert(at, tint, Vector2.zero);
            for (int i = 0; i < CapSides; i++)
            {
                float a = i * Mathf.PI * 2 / CapSides;
                vh.AddVert(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, tint, Vector2.zero);
                vh.AddTriangle(n, n + 1 + i, n + 1 + (i + 1) % CapSides);
            }
        }
    }
}
