using System.Collections.Generic;
using UnityEngine;

namespace Coop.Game
{
    /// <summary>Marque posée au sol : zone de danger, ombre, peinture, visée. Avant vers +Z.</summary>
    public sealed class Mark
    {
        private static readonly int ColourId = Shader.PropertyToID("_BaseColor"), FillId = Shader.PropertyToID("_Fill"), EdgeId = Shader.PropertyToID("_Edge");
        public readonly Transform Transform;
        private readonly GameObject go;
        private readonly Material material;
        private readonly MeshFilter filter;

        public Mark(Transform parent, Material source, Mesh mesh, Color colour, Color? edge = null, int order = 0)
        {
            go = new GameObject("Marque");
            Transform = go.transform;
            Transform.SetParent(parent, false);
            filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            material = new Material(source);
            material.renderQueue = source.renderQueue + order;
            renderer.sharedMaterial = material;
            Colour = colour;
            material.SetColor(EdgeId, edge ?? Color.clear);
            Visible = false;
        }

        public Color Colour { set => material.SetColor(ColourId, value); }
        public float Fill { set => material.SetFloat(FillId, value); }
        public Mesh Mesh { set => filter.sharedMesh = value; }
        public bool Visible { get => go.activeSelf; set { if (go.activeSelf != value) go.SetActive(value); } }

        public void Place(Vector3 at, Quaternion turn, Vector3 scale)
        {
            Transform.SetPositionAndRotation(at, turn);
            Transform.localScale = scale;
            Visible = true;
        }
    }

    /// <summary>Maillages plats. uv.x : progression du remplissage ; uv.y = 1 sur le liseré.</summary>
    public static class FlatShapes
    {
        private const float Rim = 0.05f;

        /// <summary>Disque de rayon 1, au bord ondulé si `wobble` est positif.</summary>
        public static Mesh Disc(float wobble = 0, int seed = 0, int sides = 48)
        {
            var b = new Builder();
            for (int i = 0; i < sides; i++)
            {
                Vector3 p = Edge(i), q = Edge((i + 1) % sides);
                b.Triangle(Vector3.zero, p * (1 - Rim), q * (1 - Rim), 0, 1, 1, 0);
                b.Quad(p * (1 - Rim), p, q, q * (1 - Rim), 1, 1, 1);
            }
            return b.Build("Disque");

            Vector3 Edge(int i)
            {
                float a = i * Mathf.PI * 2 / sides;
                float r = 1 + wobble * (Mathf.Sin(a * 3 + seed) * 0.5f + Mathf.Sin(a * 7 + seed * 2.3f) * 0.32f + Mathf.Sin(a * 11 + seed * 1.1f) * 0.18f);
                return new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r);
            }
        }

        /// <summary>Éclaboussure à lobes ronds, entourée de gouttes. uv.x : 0 au centre, 1 au bord, puis l'ombre ; normale : vers l'extérieur.</summary>
        public static Mesh Splat(int seed)
        {
            const int Sides = 72, Lobes = 9, Drops = 7;
            const float Shade = 1.12f;
            float[] rows = { 0, 0.5f, 0.8f, 0.92f, 1, Shade };
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            Blot(Vector3.zero, 1, Sides, a =>
            {
                // Union douce d'un disque et de lobes posés sur son tour.
                float sum = Mathf.Exp(0.74f * 10);
                for (int i = 0; i < Lobes; i++)
                {
                    float turn = a - (i + 0.6f * Props.Rand(seed, i)) * Mathf.PI * 2 / Lobes, far = 0.62f + 0.16f * Props.Rand(seed + 3, i), round = 0.17f + 0.15f * Props.Rand(seed + 7, i);
                    float off = far * Mathf.Sin(turn), root = round * round - off * off;
                    if (root > 0 && Mathf.Cos(turn) > 0) sum += Mathf.Exp((far * Mathf.Cos(turn) + Mathf.Sqrt(root)) * 10);
                }
                return Mathf.Log(sum) / 10 - 0.05f;
            });
            for (int i = 0; i < Drops; i++)
                Blot(On((i + Props.Rand(seed + 11, i)) * Mathf.PI * 2 / Drops) * (1.08f + 0.16f * Props.Rand(seed + 13, i)), 0.035f + 0.05f * Props.Rand(seed + 17, i), 14, _ => 1);
            var mesh = new Mesh { name = "Flaque", vertices = points.ToArray(), normals = normals.ToArray(), uv = uvs.ToArray(), triangles = triangles.ToArray() };
            mesh.RecalculateBounds();
            return mesh;

            void Blot(Vector3 centre, float size, int sides, System.Func<float, float> edge)
            {
                int first = points.Count, wide = rows.Length;
                for (int i = 0; i <= sides; i++)
                {
                    float a = i * Mathf.PI * 2 / sides;
                    Vector3 rim = On(a) * (edge(a) * size), along = On(a + 0.09f) * (edge(a + 0.09f) * size) - On(a - 0.09f) * (edge(a - 0.09f) * size);
                    Vector3 way = new Vector3(-along.z, 0, along.x).normalized;
                    if (Vector3.Dot(way, rim) < 0) way = -way;
                    for (int j = 0; j < wide; j++)
                    {
                        points.Add(centre + (rows[j] > 1 ? rim + way * (0.05f * Mathf.Sqrt(size)) : rim * rows[j]));
                        normals.Add(way);
                        uvs.Add(new Vector2(rows[j], 0));
                        if (i == sides || j == wide - 1) continue;
                        int at = first + i * wide + j;
                        triangles.AddRange(new[] { at, at + 1, at + wide + 1, at, at + wide + 1, at + wide });
                    }
                }
            }
        }

        /// <summary>Mare de rayon 1 à la rive ondulée. uv.x : distance au centre ; uv.y : tour.</summary>
        public static Mesh Pool(int seed, int sides = 64, int rings = 6)
        {
            var points = new Vector3[(sides + 1) * (rings + 1)];
            var uvs = new Vector2[points.Length];
            var triangles = new int[sides * rings * 6];
            for (int i = 0, k = 0; i <= sides; i++)
            {
                float turn = (float)i / sides, a = turn * Mathf.PI * 2;
                float shore = 1.06f + 0.05f * Mathf.Sin(a * 3 + seed) + 0.03f * Mathf.Sin(a * 7 + seed * 2.3f);
                for (int j = 0; j <= rings; j++)
                {
                    int at = i * (rings + 1) + j;
                    float r = (float)j / rings;
                    points[at] = On(a) * (r * shore);
                    uvs[at] = new Vector2(r, turn);
                    if (i == sides || j == rings) continue;
                    int next = at + rings + 1;
                    foreach (int corner in new[] { at, at + 1, next + 1, at, next + 1, next }) triangles[k++] = corner;
                }
            }
            var mesh = new Mesh { name = "Mare", vertices = points, uv = uvs, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh Ring(float inner, float outer, int sides = 40)
        {
            var b = new Builder();
            for (int i = 0; i < sides; i++)
            {
                Vector3 p = On(i * Mathf.PI * 2 / sides), q = On((i + 1) * Mathf.PI * 2 / sides);
                b.Quad(p * inner, p * outer, q * outer, q * inner, 0, 0, 0);
            }
            return b.Build("Anneau");
        }

        /// <summary>Couronne de pointes tournées vers le centre : elle se lit sans la couleur.</summary>
        public static Mesh Fangs(int fangs, float inner = 0.88f, float tip = 0.62f)
        {
            var b = new Builder();
            float step = Mathf.PI * 2 / fangs;
            for (int i = 0; i < fangs; i++)
            {
                b.Triangle(On(i * step - step * 0.26f) * inner, On(i * step + step * 0.26f) * inner, On(i * step) * tip, 0, 0, 0, 0);
                for (int j = 0; j < 4; j++)
                {
                    Vector3 p = On((i + j * 0.25f) * step), q = On((i + j * 0.25f + 0.25f) * step);
                    b.Quad(p * inner, p, q, q * inner, 0, 0, 0);
                }
            }
            return b.Build("Crocs");
        }

        /// <summary>Traces de deux pneus sur les trois quarts d'un tour, en pavés.</summary>
        public static Mesh Tracks()
        {
            const int Steps = 30;
            const float Sweep = Mathf.PI * 1.55f;
            var b = new Builder();
            for (int i = 0; i < Steps; i++)
            {
                float a = -Sweep * i / Steps, c = a - Sweep / Steps * 0.8f, slide = 0.12f * i / Steps;
                Vector3 p = On(a), q = On(c);
                foreach (float r in new[] { 0.55f, 0.88f })
                    b.Quad(p * (r - slide), p * (r + 0.12f - slide), q * (r + 0.12f - slide), q * (r - slide), 0, 0, 0);
            }
            return b.Build("Traces");
        }

        /// <summary>Éventail de rayon 1 et de demi-angle donné.</summary>
        public static Mesh Fan(float half, int sides = 28)
        {
            var b = new Builder();
            for (int i = 0; i < sides; i++)
            {
                Vector3 p = On(Mathf.Lerp(-half, half, (float)i / sides)), q = On(Mathf.Lerp(-half, half, (i + 1f) / sides));
                b.Triangle(Vector3.zero, p * 0.97f, q * 0.97f, 0, 1, 1, 0);
                b.Quad(p * 0.97f, p, q, q * 0.97f, 1, 1, 1);
            }
            return b.Build("Éventail");
        }

        /// <summary>Couloir de largeur 2 et de longueur 1, partant de l'origine.</summary>
        public static Mesh Lane()
        {
            var b = new Builder();
            const float W = 0.92f;
            const int Steps = 12;
            for (int i = 0; i < Steps; i++)
            {
                float a = (float)i / Steps, c = (i + 1f) / Steps;
                b.Quad(new Vector3(-W, 0, a), new Vector3(-W, 0, c), new Vector3(W, 0, c), new Vector3(W, 0, a), a, c, 0);
                b.Quad(new Vector3(-1, 0, a), new Vector3(-1, 0, c), new Vector3(-W, 0, c), new Vector3(-W, 0, a), a, c, 1);
                b.Quad(new Vector3(W, 0, a), new Vector3(W, 0, c), new Vector3(1, 0, c), new Vector3(1, 0, a), a, c, 1);
            }
            return b.Build("Couloir");
        }

        /// <summary>Ruban le long d'une ligne brisée, réécrit dans `mesh`.</summary>
        public static void Ribbon(Mesh mesh, List<Vector3> path, float half)
        {
            var b = new Builder();
            for (int i = 0; i + 1 < path.Count; i++)
            {
                Vector3 d = (path[i + 1] - path[i]).normalized, s = new Vector3(d.z, 0, -d.x) * half;
                b.Quad(path[i] - s, path[i + 1] - s + d * half, path[i + 1] + s + d * half, path[i] + s, 0, 0, 0);
            }
            b.Fill(mesh);
        }

        private static Vector3 On(float a) => new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));

        private sealed class Builder
        {
            private readonly List<Vector3> points = new List<Vector3>();
            private readonly List<Vector2> uvs = new List<Vector2>();
            private readonly List<Color> colours = new List<Color>();
            private readonly List<int> triangles = new List<int>();
            public Color Tint = Color.white;

            private void Add(Vector3 p, float fill, float edge)
            {
                triangles.Add(points.Count);
                points.Add(p);
                uvs.Add(new Vector2(fill, edge));
                colours.Add(Tint);
            }

            public void Triangle(Vector3 a, Vector3 b, Vector3 c, float fa, float fb, float fc, float edge)
            {
                Add(a, fa, edge);
                Add(b, fb, edge);
                Add(c, fc, edge);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float fab0, float fab1, float edge)
            {
                Triangle(a, b, c, fab0, fab1, fab1, edge);
                Triangle(a, c, d, fab0, fab1, fab0, edge);
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name };
                Fill(mesh);
                return mesh;
            }

            public void Fill(Mesh mesh)
            {
                mesh.Clear();
                mesh.SetVertices(points);
                mesh.SetUVs(0, uvs);
                mesh.SetColors(colours);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
            }
        }
    }
}
