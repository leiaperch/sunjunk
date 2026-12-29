using UnityEngine;

namespace Coop.Game
{
    /// <summary>Volume lumineux ou liquide à matière propre, réglable image par image.</summary>
    public sealed class Volume
    {
        private static readonly int ColourId = Shader.PropertyToID("_BaseColor");
        public readonly Material Material;
        private readonly GameObject go;

        public Volume(Transform parent, Material source, Mesh mesh, int order = 0)
        {
            Material = new Material(source);
            Material.renderQueue = source.renderQueue + order;
            go = World.Solid(mesh.name, mesh, Material, parent, false);
            Visible = false;
        }

        public Color Colour { set => Material.SetColor(ColourId, value); }
        public bool Visible { get => go.activeSelf; set { if (go.activeSelf != value) go.SetActive(value); } }

        public Volume Set(string name, float value)
        {
            Material.SetFloat(name, value);
            return this;
        }

        public void Place(Vector3 at, Quaternion turn, Vector3 scale)
        {
            go.transform.SetPositionAndRotation(at, turn);
            go.transform.localScale = scale;
            Visible = true;
        }
    }

    /// <summary>Maillages des effets lumineux.</summary>
    public static class GlowShapes
    {
        /// <summary>Carré de demi-côté 1 dans le plan XY.</summary>
        public static Mesh Square()
        {
            var mesh = new Mesh { name = "Halo", vertices = new[] { new Vector3(-1, -1), new Vector3(1, -1), new Vector3(1, 1), new Vector3(-1, 1) }, triangles = new[] { 0, 2, 1, 0, 3, 2 } };
            mesh.RecalculateBounds();
            // Un trait s'étire hors de son plan : l'enveloppe couvre toutes les orientations.
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2);
            return mesh;
        }

        public static Mesh Ball(int detail = 16, float lump = 0)
        {
            var kit = new MeshKit();
            kit.Blob(Vector3.zero, Vector3.one, MeshKit.Flat(Color.white), 1, lump, 4, detail);
            return kit.Build("Boule");
        }

        /// <summary>Tube de rayon 1 couché sur Z, long de 1, aux bouts arrondis.</summary>
        public static Mesh Tube()
        {
            var kit = new MeshKit();
            kit.Patch((u, v) =>
            {
                float a = u * Mathf.PI * 2, r = Mathf.Sqrt(Mathf.Clamp01(Mathf.Min(v * 14, (1 - v) * 14)));
                return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, v);
            }, MeshKit.Flat(Color.white), 14, 28, true);
            return kit.Build("Rayon");
        }

        /// <summary>Demi-tore dressé dans le plan XY : la couleur glisse du bord extérieur au bord intérieur.</summary>
        public static Mesh Arch(params string[] tones)
        {
            const float Middle = 0.84f, Wide = 0.17f, Deep = 0.09f;
            Color[] colours = System.Array.ConvertAll(tones, Space3.Hex);
            var kit = new MeshKit();
            kit.Patch((u, v) =>
            {
                float a = u * Mathf.PI * 2, b = v * Mathf.PI, r = Middle + Mathf.Cos(a) * Wide;
                return new Vector3(-Mathf.Cos(b) * r, Mathf.Sin(b) * r, Mathf.Sin(a) * Deep);
            }, (u, v, p) =>
            {
                float f = (0.5f - Mathf.Cos(u * Mathf.PI * 2) * 0.5f) * (colours.Length - 1);
                int i = Mathf.Min(colours.Length - 2, (int)f);
                return Color.Lerp(colours[i], colours[i + 1], Mathf.SmoothStep(0, 1, f - i));
            }, 36, 48, true);
            return kit.Build("Arc-en-ciel");
        }
    }
}
