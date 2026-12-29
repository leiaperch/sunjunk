using System;
using System.Collections.Generic;
using UnityEngine;

namespace Coop.Game
{
    /// <summary>Fabrique de maillages peints par sommet : chaque forme sort d'une surface paramétrique.</summary>
    public sealed class MeshKit
    {
        public delegate Vector3 Surface(float u, float v);
        public delegate Color Painter(float u, float v, Vector3 p);

        private readonly List<Vector3> points = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Color> colours = new List<Color>();
        private readonly List<int> triangles = new List<int>();
        private readonly Stack<Matrix4x4> stack = new Stack<Matrix4x4>();
        private Matrix4x4 matrix = Matrix4x4.identity;

        public int Triangles => triangles.Count / 3;

        public MeshKit Push(Vector3 at, Quaternion turn, float scale = 1) => Push(Matrix4x4.TRS(at, turn, Vector3.one * scale));
        public MeshKit Push(Matrix4x4 m) { stack.Push(matrix); matrix *= m; return this; }
        public MeshKit Pop() { matrix = stack.Pop(); return this; }

        /// <summary>Surface (u, v) en grille ; `closed` recolle u = 1 sur u = 0. Le sens des faces suit l'extérieur de la forme.</summary>
        public void Patch(Surface shape, Painter paint, int nu, int nv, bool closed)
        {
            int start = points.Count, columns = closed ? nu : nu + 1;
            var local = new Vector3[columns * (nv + 1)];
            var middle = Vector3.zero;
            for (int j = 0; j <= nv; j++)
            {
                for (int i = 0; i < columns; i++)
                {
                    float u = (float)i / nu, v = (float)j / nv;
                    Vector3 p = shape(u, v);
                    local[j * columns + i] = p;
                    middle += p;
                    points.Add(matrix.MultiplyPoint3x4(p));
                    Color c = paint(u, v, p).linear;
                    c.a = 1;
                    colours.Add(c);
                }
            }
            middle /= local.Length;
            int first = triangles.Count;
            float outward = 0, upward = 0;
            for (int j = 0; j < nv; j++)
            {
                for (int i = 0; i < nu; i++)
                {
                    int a = j * columns + i, b = j * columns + (i + 1) % columns, c = a + columns, d = b + columns;
                    Face(a, c, b);
                    Face(b, c, d);
                }
            }
            bool flip = Mathf.Abs(outward) > 1e-4f ? outward < 0 : upward < 0;
            if (flip)
                for (int t = first; t < triangles.Count; t += 3) (triangles[t], triangles[t + 1]) = (triangles[t + 1], triangles[t]);
            Smooth(start, first);

            void Face(int a, int b, int c)
            {
                Vector3 n = Vector3.Cross(local[b] - local[a], local[c] - local[a]);
                if (n.sqrMagnitude < 1e-14f) return;
                outward += Vector3.Dot(n, (local[a] + local[b] + local[c]) / 3 - middle);
                upward += n.y;
                triangles.Add(start + a);
                triangles.Add(start + b);
                triangles.Add(start + c);
            }
        }

        private void Smooth(int start, int first)
        {
            for (int i = start; i < points.Count; i++) normals.Add(Vector3.zero);
            for (int t = first; t < triangles.Count; t += 3)
            {
                int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
                Vector3 n = Vector3.Cross(points[b] - points[a], points[c] - points[a]);
                normals[a] += n;
                normals[b] += n;
                normals[c] += n;
            }
            for (int i = start; i < normals.Count; i++) normals[i] = normals[i].sqrMagnitude > 1e-12f ? normals[i].normalized : Vector3.up;
        }

        /// <summary>Boule ou galet : `square` proche de 0 donne une boîte aux bords ronds, 1 une sphère.</summary>
        public void Blob(Vector3 at, Vector3 radii, Painter paint, float square = 1, float lump = 0, float seed = 0, int detail = 14)
        {
            Patch((u, v) =>
            {
                float a = u * Mathf.PI * 2, b = (v - 0.5f) * Mathf.PI;
                float cb = Curve(Mathf.Cos(b), square), x = Curve(Mathf.Cos(a), square) * cb, z = Curve(Mathf.Sin(a), square) * cb, y = Curve(Mathf.Sin(b), square);
                float k = lump > 0 ? 1 + lump * (Noise3(x * 1.7f + seed, y * 1.7f, z * 1.7f + seed * 2) - 0.5f) * 2 : 1;
                return at + new Vector3(x * radii.x, y * radii.y, z * radii.z) * k;
            }, paint, detail, Mathf.Max(6, detail * 2 / 3), true);
        }

        /// <summary>Révolution d'un profil (rayon, hauteur).</summary>
        public void Lathe(Vector2[] profile, Painter paint, int sides = 20, float lump = 0, float seed = 0, int steps = 0)
        {
            int nv = steps > 0 ? steps : profile.Length - 1;
            Patch((u, v) =>
            {
                float f = v * (profile.Length - 1);
                int i = Mathf.Min(profile.Length - 2, (int)f);
                Vector2 p = Vector2.Lerp(profile[i], profile[i + 1], f - i);
                float a = u * Mathf.PI * 2;
                float k = lump > 0 ? 1 + lump * (Noise3(Mathf.Cos(a) * 1.6f + seed, p.y * 0.6f, Mathf.Sin(a) * 1.6f + seed) - 0.5f) * 2 : 1;
                return new Vector3(Mathf.Cos(a) * p.x * k, p.y, Mathf.Sin(a) * p.x * k);
            }, paint, sides, nv, true);
        }

        /// <summary>Tube le long d'une courbe passant par les points donnés, aux bouts fermés.</summary>
        public void Tube(Vector3[] path, Func<float, float> radius, Painter paint, int sides = 10, int steps = 14)
        {
            var side = new Vector3[steps + 3];
            var up = new Vector3[steps + 3];
            var at = new Vector3[steps + 3];
            Vector3 hint = Vector3.right;
            for (int j = 0; j <= steps; j++)
            {
                float t = (float)j / steps;
                Vector3 forward = (Along(path, Mathf.Min(1, t + 0.01f)) - Along(path, Mathf.Max(0, t - 0.01f))).normalized;
                if (Mathf.Abs(Vector3.Dot(forward, hint)) > 0.95f) hint = Vector3.forward;
                Vector3 b = Vector3.Cross(forward, hint).normalized;
                hint = Vector3.Cross(b, forward).normalized;
                at[j + 1] = Along(path, t);
                side[j + 1] = hint;
                up[j + 1] = b;
            }
            (at[0], side[0], up[0]) = (at[1], side[1], up[1]);
            (at[steps + 2], side[steps + 2], up[steps + 2]) = (at[steps + 1], side[steps + 1], up[steps + 1]);
            Patch((u, v) =>
            {
                int j = Mathf.RoundToInt(v * (steps + 2));
                float t = Mathf.Clamp01((float)(j - 1) / steps), r = j == 0 || j == steps + 2 ? 0 : radius(t), a = u * Mathf.PI * 2;
                return at[j] + (side[j] * Mathf.Cos(a) + up[j] * Mathf.Sin(a)) * r;
            }, (u, v, p) => paint(u, Mathf.Clamp01((v * (steps + 2) - 1) / steps), p), sides, steps + 2, true);
        }

        /// <summary>Plaque au contour donné (plan XZ), bombée et aux bords adoucis.</summary>
        public void Plate(Vector2[] outline, float thickness, Painter paint, float bulge = 0, float bevel = 0.06f)
        {
            int n = outline.Length;
            var middle = Vector2.zero;
            foreach (Vector2 p in outline) middle += p;
            middle /= n;
            float[] ring = { 0, 0.5f, 1 - bevel, 1, 1, 1 - bevel, 0 };
            float[] height = { 1, 1, 1, 0.55f, -0.55f, -1, -1 };
            Patch((u, v) =>
            {
                int j = Mathf.RoundToInt(v * (ring.Length - 1)), i = Mathf.RoundToInt(u * n) % n;
                Vector2 p = Vector2.Lerp(middle, outline[i], ring[j]);
                return new Vector3(p.x, height[j] * thickness * 0.5f + bulge * (1 - ring[j] * ring[j]), p.y);
            }, paint, n, ring.Length - 1, true);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color colour) =>
            Patch((u, v) => Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(d, c, u), v), (u, v, p) => colour, 1, 1, false);

        public Mesh Build(string name, bool keep = false)
        {
            var mesh = new Mesh { name = name };
            if (points.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(!keep);
            return mesh;
        }

        public static Painter Flat(Color c) => (u, v, p) => c;

        /// <summary>Dégradé vertical avec un léger grain de peinture.</summary>
        public static Painter Rise(Color low, Color high, float y0, float y1, float grain = 0.05f) => (u, v, p) =>
        {
            Color c = Color.Lerp(low, high, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(y0, y1, p.y)));
            float k = 1 + (Noise3(p.x * 2.3f, p.y * 2.3f, p.z * 2.3f) - 0.5f) * 2 * grain;
            return new Color(c.r * k, c.g * k, c.b * k);
        };

        private static float Curve(float v, float power) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), power);

        private static Vector3 Along(Vector3[] path, float t)
        {
            float f = Mathf.Clamp01(t) * (path.Length - 1);
            int i = Mathf.Min(path.Length - 2, (int)f);
            f -= i;
            Vector3 a = path[Mathf.Max(0, i - 1)], b = path[i], c = path[i + 1], d = path[Mathf.Min(path.Length - 1, i + 2)];
            return 0.5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f * f * f);
        }

        /// <summary>Bruit de valeur à trois dimensions, entre 0 et 1.</summary>
        public static float Noise3(float x, float y, float z)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y), iz = Mathf.FloorToInt(z);
            float fx = Ease(x - ix), fy = Ease(y - iy), fz = Ease(z - iz), sum = 0;
            for (int k = 0; k < 8; k++)
            {
                int dx = k & 1, dy = (k >> 1) & 1, dz = k >> 2;
                sum += Hash(ix + dx, iy + dy, iz + dz) * (dx == 1 ? fx : 1 - fx) * (dy == 1 ? fy : 1 - fy) * (dz == 1 ? fz : 1 - fz);
            }
            return sum;
        }

        private static float Ease(float t) => t * t * (3 - 2 * t);

        private static float Hash(int x, int y, int z)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }
    }
}
