using UnityEngine;
using UnityEngine.UI;

namespace Coop.UI
{
    /// <summary>Image recadrée sans déformation dans un polygone convexe.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class PictureGraphic : MaskableGraphic
    {
        private Texture picture;
        private Vector2[] corners;
        private float share = 1;

        public override Texture mainTexture => picture != null ? picture : s_WhiteTexture;

        /// <param name="points">Sommets en fractions du rectangle, y vers le bas.</param>
        /// <param name="height">Part de la hauteur occupée par l'image, depuis le haut.</param>
        public void Set(Texture image, Vector2[] points, float height = 1)
        {
            share = height;
            picture = image;
            corners = points;
            SetAllDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (picture == null || corners == null) return;
            Rect r = GetPixelAdjustedRect();
            float shape = r.width / Mathf.Max(1, r.height * share), source = (float)picture.width / picture.height;
            Vector2 crop = shape > source ? new Vector2(1, source / shape) : new Vector2(shape / source, 1);
            foreach (Vector2 c in corners)
                vh.AddVert(new Vector3(r.xMin + c.x * r.width, r.yMax - c.y * r.height), color, new Vector2(0.5f + (c.x - 0.5f) * crop.x, 0.5f + (0.5f - c.y / share) * crop.y));
            for (int i = 2; i < corners.Length; i++) vh.AddTriangle(0, i - 1, i);
        }
    }
}
