using UnityEngine;
using UnityEngine.UI;

namespace Coop.UI
{
    /// <summary>Halo intérieur collé aux bords du rectangle (box-shadow inset).</summary>
    [UnityEngine.RequireComponent(typeof(UnityEngine.CanvasRenderer))]
    internal sealed class VignetteGraphic : MaskableGraphic
    {
        private static readonly float[] Depths = { 0, 20, 45, 70 };
        private static readonly float[] Alphas = { 1, 0.7f, 0.22f, 0 };

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            for (int ring = 0; ring < Depths.Length; ring++)
            {
                float d = Depths[ring];
                Color32 c = new Color(color.r, color.g, color.b, color.a * Alphas[ring]);
                vh.AddVert(new Vector3(r.xMin + d, r.yMin + d), c, Vector2.zero);
                vh.AddVert(new Vector3(r.xMin + d, r.yMax - d), c, Vector2.zero);
                vh.AddVert(new Vector3(r.xMax - d, r.yMax - d), c, Vector2.zero);
                vh.AddVert(new Vector3(r.xMax - d, r.yMin + d), c, Vector2.zero);
                if (ring == 0) continue;
                for (int i = 0; i < 4; i++)
                {
                    int a = (ring - 1) * 4 + i, b = (ring - 1) * 4 + (i + 1) % 4;
                    vh.AddTriangle(a, b, b + 4);
                    vh.AddTriangle(b + 4, a + 4, a);
                }
            }
        }
    }
}
