using UnityEngine;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>Ondes au sol et croissants des coups, dessinés en un seul lot.</summary>
    public sealed class Waves
    {
        private struct Wave
        {
            public Vector3 At;
            public Quaternion Turn;
            public Color Colour;
            public float Radius, Thick, Half, T, Life;
            public bool Slash, Pull;
        }

        private const int Most = 40, Steps = 56, Across = 7;
        private const float Ground = 0.13f, SlashY = 0.95f, SlashFade = 0.45f, SlashWide = 1.7f, Tilt = 16, RingWide = 1.5f, Whole = 2;
        private static readonly int ColourId = Shader.PropertyToID("_BaseColor"), BandId = Shader.PropertyToID("_Band");
        private readonly Wave[] waves = new Wave[Most];
        private readonly Matrix4x4[] places = new Matrix4x4[Most];
        private readonly Vector4[] tints = new Vector4[Most], bands = new Vector4[Most];
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private readonly Mesh band = Band();
        private readonly RenderParams how;
        private int count;

        public Waves(Material look, Bounds bounds) => how = new RenderParams(look) { worldBounds = bounds, matProps = block };

        public void Clear() => count = 0;

        /// <summary>Anneau qui s'ouvre jusqu'à `radius` en s'amincissant.</summary>
        public void Ring(Vector3 at, float radius, Color colour, float life = 0.42f, float thick = 0.5f) =>
            Add(new Wave { At = new Vector3(at.x, Ground, at.z), Turn = Quaternion.Euler(0, Random.value * 360, 0), Colour = colour, Radius = radius, Thick = thick, Half = Mathf.PI, Life = life });

        /// <summary>Anneau qui se referme sur `at` : une aspiration.</summary>
        public void Pull(Vector3 at, float radius, Color colour, float life) =>
            Add(new Wave { At = new Vector3(at.x, Ground, at.z), Turn = Quaternion.Euler(0, Random.value * 360, 0), Colour = colour, Radius = radius, Thick = 0.4f, Half = Mathf.PI, Life = life, Pull = true });

        /// <summary>Croissant qui balaie un arc, d'un bord à l'autre.</summary>
        public void Slash(Vector3 at, float angle, float reach, float half, Color colour, float life) =>
            Add(new Wave { At = new Vector3(at.x, SlashY, at.z), Turn = Facing(angle) * Quaternion.Euler(0, 0, Random.Range(-Tilt, Tilt)), Colour = colour, Radius = reach, Thick = Mathf.Min(0.6f, SlashWide / reach), Half = half, Life = life, Slash = true });

        private void Add(in Wave w)
        {
            if (count < Most) waves[count++] = w;
        }

        public void Tick(float dt)
        {
            int kept = 0;
            for (int i = 0; i < count; i++)
            {
                Wave w = waves[i];
                w.T += dt;
                if (w.T >= w.Life) continue;
                waves[kept] = w;
                float k = w.T / w.Life, open = 1 - (1 - k) * (1 - k) * (1 - k);
                float radius = w.Slash ? w.Radius : w.Radius * (w.Pull ? 1 - 0.9f * k * k : Mathf.Lerp(0.25f, 1, open));
                places[kept] = Matrix4x4.TRS(w.At, w.Turn, Vector3.one * radius);
                Color tint = w.Colour;
                tint.a = w.Pull ? Mathf.Min(1, k * 5) : w.Slash ? 1 - k * k * 0.5f : 1 - k * k;
                tints[kept] = tint;
                bands[kept++] = w.Slash ? SlashBand(w, k) : new Vector4(Mathf.Min(0.75f, w.Thick * RingWide) * (1 - k * 0.6f), w.Half, Whole, 0);
            }
            count = kept;
            if (count == 0) return;
            block.SetVectorArray(ColourId, tints);
            block.SetVectorArray(BandId, bands);
            Graphics.RenderMeshInstanced(how, band, 0, places, count);
        }

        /// <summary>La tête file jusqu'au bout de l'arc, puis la traîne la rattrape.</summary>
        private static Vector4 SlashBand(in Wave w, float k)
        {
            float head = Mathf.Min(1, k / (1 - SlashFade) + 0.15f), tail = Mathf.Max(0, (k - SlashFade) / (1 - SlashFade));
            return new Vector4(w.Thick, w.Half, head, tail * 0.98f);
        }

        /// <summary>Bande en grille : `Across` sections du bord intérieur au bord extérieur, pour porter le relief.</summary>
        private static Mesh Band()
        {
            const int Row = Across + 1;
            var points = new Vector3[(Steps + 1) * Row];
            var uvs = new Vector2[points.Length];
            var triangles = new int[Steps * Across * 6];
            for (int i = 0, t = 0; i <= Steps; i++)
            {
                for (int j = 0; j <= Across; j++)
                {
                    int a = i * Row + j;
                    uvs[a] = new Vector2((float)j / Across, (float)i / Steps);
                    if (i == Steps || j == Across) continue;
                    triangles[t] = a;
                    triangles[t + 1] = triangles[t + 3] = a + 1;
                    triangles[t + 2] = triangles[t + 5] = a + Row;
                    triangles[t + 4] = a + Row + 1;
                    t += 6;
                }
            }
            return new Mesh { name = "Bande", vertices = points, uv = uvs, triangles = triangles };
        }
    }
}
