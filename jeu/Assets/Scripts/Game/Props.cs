using UnityEngine;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>Éléments du décor. Chaque méthode ajoute sa forme au kit, pied posé en y = 0.</summary>
    public static partial class Props
    {
        public static readonly Color[] Paints = { Hex("#19b8a6"), Hex("#ffd23a"), Hex("#ff5fa8"), Hex("#5b3fd6"), Hex("#ff7a1f"), Hex("#29a9ff") };
        private static readonly Color Cream = Hex("#fff3c4"), Night = Hex("#3a2a5a"), Solar = Hex("#3a4be0"), Pink = Hex("#ff5fa8"), Yellow = Hex("#ffd23a"), Orange = Hex("#ff7a1f");
        public const int Petals = 7;
        public const float StemHeight = 4;

        /// <summary>Roche en strates, plus large au milieu, calotte claire.</summary>
        public static void Rock(MeshKit kit, float radius, int seed)
        {
            float tall = radius * (1.25f + 0.45f * ((seed * 37 % 10) / 10f));
            Color low = Hex("#7a4fd0"), mid = Hex("#b488f5"), high = Hex("#ffb3d9"), band = Hex("#ff8fb8");
            const int Steps = 18;
            var profile = new Vector2[Steps + 1];
            for (int i = 0; i <= Steps; i++)
            {
                float t = (float)i / Steps, ledge = 0.09f * Mathf.Sin(t * Mathf.PI * 7 + seed), body = Mathf.Lerp(1.08f, 0.74f, t) + ledge;
                profile[i] = new Vector2(radius * body * (t > 0.86f ? Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow((t - 0.86f) / 0.14f, 2))) : 1), t * tall - 0.15f);
            }
            kit.Lathe(profile, (u, v, p) =>
            {
                Color c = Color.Lerp(low, mid, Mathf.SmoothStep(0, 1, v * 1.5f));
                if (Mathf.Sin(v * Mathf.PI * 7 + seed + MeshKit.Noise3(p.x, p.y, p.z) * 1.6f) > 0.45f) c = Color.Lerp(c, band, 0.65f);
                return Color.Lerp(c, high, Mathf.InverseLerp(0.8f, 0.95f, v));
            }, 26, 0.2f, seed * 3.7f);
            for (int i = 0; i < 4; i++)
            {
                float a = seed * 1.3f + i * 1.7f, d = radius * (0.98f + 0.16f * i / 3f), s = radius * (0.22f + 0.1f * ((seed + i) % 3));
                kit.Blob(new Vector3(Mathf.Cos(a) * d, s * 0.35f, Mathf.Sin(a) * d), new Vector3(s, s * 0.75f, s), MeshKit.Rise(low, high, -s * 0.2f, s), 0.85f, 0.25f, seed + i, 12);
            }
        }

        /// <summary>Tige rayée, bulbe et feuilles d'une fleur solaire.</summary>
        public static void Stem(MeshKit kit)
        {
            Color dark = Hex("#169a78"), light = Hex("#35dc98");
            kit.Tube(new[] { new Vector3(0, -0.2f, 0), new Vector3(0.24f, 1.4f, 0), new Vector3(-0.12f, 2.8f, 0), new Vector3(0, StemHeight, 0) },
                t => Mathf.Lerp(0.42f, 0.25f, t) * (1 + 0.05f * Mathf.Sin(t * 40)), (u, v, p) => Mathf.Repeat(v * 6, 1) < 0.5f ? dark : light, 14, 30);
            kit.Blob(new Vector3(0, 0.12f, 0), new Vector3(0.95f, 0.5f, 0.95f), MeshKit.Rise(Hex("#4a2fc0"), Hex("#8b6bff"), -0.1f, 0.6f), 0.8f, 0.08f, 2, 18);
            for (int i = 0; i < 4; i++)
            {
                kit.Push(new Vector3(0, 0.3f + i * 0.14f, 0), Quaternion.Euler(0, i * 97 + 20, 0));
                kit.Patch((u, v) => Leaf(u, v, 1.9f, 0.42f, 0.75f), (u, v, p) => Color.Lerp(Hex("#1fb47e"), Hex("#8df07c"), v * 0.8f + (Mathf.Abs(u - 0.5f) < 0.08f ? 0.3f : 0)), 6, 9, false);
                kit.Pop();
            }
            // Trois écrous de serrage, un par coup à donner.
            for (int i = 0; i < 3; i++)
                kit.Blob(Quaternion.Euler(0, 60 + i * 26, 0) * new Vector3(0, 0.62f, 0.72f), Vector3.one * 0.16f, MeshKit.Flat(Yellow), 0.5f, 0, 0, 8);
        }

        /// <summary>Cœur de la fleur, centré sur l'origine, face vers le haut.</summary>
        public static void Heart(MeshKit kit)
        {
            kit.Blob(Vector3.zero, new Vector3(0.88f, 0.42f, 0.88f), MeshKit.Rise(Orange, Yellow, -0.3f, 0.3f), 1, 0, 0, 24);
            kit.Patch((u, v) => Torus(u, v, 0.7f, 0.14f) + Vector3.up * 0.18f, MeshKit.Flat(Orange), 26, 8, true);
            kit.Blob(new Vector3(0, 0.3f, 0), new Vector3(0.44f, 0.26f, 0.44f), MeshKit.Rise(Hex("#ffe27a"), Color.white, 0.2f, 0.55f), 1, 0, 0, 18);
        }

        /// <summary>Pétale en panneau solaire, partant de l'origine vers +Z.</summary>
        public static void Petal(MeshKit kit)
        {
            Vector2[] outline = { new(-0.3f, 0.55f), new(-0.62f, 1.1f), new(-0.86f, 1.9f), new(-0.8f, 2.8f), new(-0.45f, 3.25f), new(0, 3.4f), new(0.45f, 3.25f), new(0.8f, 2.8f), new(0.86f, 1.9f), new(0.62f, 1.1f), new(0.3f, 0.55f) };
            kit.Plate(outline, 0.12f, MeshKit.Flat(Pink), 0.05f, 0.05f);
            var inner = new Vector2[outline.Length];
            for (int i = 0; i < inner.Length; i++) inner[i] = new Vector2(outline[i].x * 0.8f, 0.2f + outline[i].y * 0.9f);
            kit.Plate(inner, 0.15f, (u, v, p) => Color.Lerp(Hex("#2f35c4"), Hex("#4f7bff"), Mathf.InverseLerp(0.7f, 3.2f, p.z)), 0.06f, 0.04f);
            Color wire = Hex("#9fe0ff");
            for (int i = 0; i < 4; i++)
            {
                float z = 1.3f + i * 0.5f, w = i == 0 ? 0.46f : 0.6f;
                kit.Blob(new Vector3(0, 0.115f, z), new Vector3(w, 0.02f, 0.03f), MeshKit.Flat(wire), 0.3f, 0, 0, 8);
            }
            kit.Blob(new Vector3(0, 0.125f, 2), new Vector3(0.03f, 0.02f, 1.05f), MeshKit.Flat(wire), 0.3f, 0, 0, 8);
        }

        public static void Head(MeshKit kit, float lift = 8)
        {
            Heart(kit);
            for (int i = 0; i < Petals; i++)
            {
                kit.Push(Vector3.zero, Quaternion.Euler(0, i * 360f / Petals, 0) * Quaternion.Euler(-lift, 0, 0));
                Petal(kit);
                kit.Pop();
            }
        }

        /// <summary>Fleur géante abandonnée, à demi enfouie.</summary>
        public static void Relic(MeshKit kit)
        {
            kit.Push(Vector3.zero, Quaternion.Euler(9, 0, 0));
            Stem(kit);
            kit.Push(new Vector3(0, StemHeight, 0), Quaternion.Euler(30, 0, 0));
            Heart(kit);
            for (int i = 0; i < Petals; i++)
            {
                if (i == 4) continue;
                kit.Push(Vector3.zero, Quaternion.Euler(0, i * 360f / Petals, 0) * Quaternion.Euler(i == 2 ? 42 : -6, 0, 0));
                Petal(kit);
                kit.Pop();
            }
            kit.Pop().Pop();
        }

        /// <summary>Cactus à bras, avec ses fleurs roses.</summary>
        public static void Cactus(MeshKit kit)
        {
            Color low = Hex("#138a70"), high = Hex("#4fe6a8");
            MeshKit.Painter skin = (u, v, p) => Color.Lerp(low, high, 0.5f + 0.5f * Mathf.Sin(u * Mathf.PI * 16)) * Mathf.Lerp(0.85f, 1.1f, v);
            kit.Tube(new[] { new Vector3(0, -0.1f, 0), new Vector3(0.05f, 1, 0), new Vector3(0, 2.1f, 0) }, t => 0.46f * Dome(t, 0.72f), skin, 24, 14);
            kit.Tube(new[] { new Vector3(0.2f, 0.85f, 0), new Vector3(0.85f, 0.95f, 0.05f), new Vector3(0.95f, 1.75f, 0.05f) }, t => 0.27f * Dome(t, 0.75f), skin, 16, 12);
            kit.Tube(new[] { new Vector3(-0.2f, 1.15f, 0), new Vector3(-0.72f, 1.2f, -0.05f), new Vector3(-0.8f, 1.75f, -0.05f) }, t => 0.22f * Dome(t, 0.75f), skin, 16, 12);
            foreach (Vector3 at in new[] { new Vector3(0, 2.12f, 0), new Vector3(0.95f, 1.8f, 0.05f), new Vector3(-0.8f, 1.78f, -0.05f) })
            {
                for (int i = 0; i < 6; i++)
                {
                    kit.Push(at, Quaternion.Euler(0, i * 60, 0) * Quaternion.Euler(-35, 0, 0));
                    kit.Patch((u, v) => Leaf(u, v, 0.36f, 0.12f, 0.1f), (u, v, p) => Color.Lerp(Hex("#ff2e7e"), Hex("#ffb0d0"), v), 4, 4, false);
                    kit.Pop();
                }
                kit.Blob(at + Vector3.up * 0.05f, Vector3.one * 0.1f, MeshKit.Flat(Yellow), 1, 0, 0, 8);
            }
        }

        /// <summary>Cabane de panneaux récupérés, sous un auvent solaire.</summary>
        public static void Hut(MeshKit kit, int seed)
        {
            for (int side = 0; side < 4; side++)
            {
                for (int i = 0; i < 4; i++)
                {
                    float h = 2 + Rand(seed, side * 4 + i) * 0.8f;
                    Color c = Paints[(int)(Rand(seed + 5, side * 4 + i) * 5.99f)], chipped = Color.Lerp(c, Cream, 0.45f);
                    kit.Push(Quaternion.Euler(0, side * 90, 0) * new Vector3((i - 1.5f) * 0.9f, h / 2 - 0.1f, 1.8f), Quaternion.Euler(Rand(seed, i + 40) * 6 - 3, side * 90, Rand(seed, i + side) * 6 - 3));
                    if (side != 0 || i != 1)
                        kit.Blob(Vector3.zero, new Vector3(0.45f, h / 2, 0.07f), (u, v, p) => MeshKit.Noise3(p.x * 3 + i, p.y * 3 + seed, side) > 0.68f ? chipped : c * (Mathf.Repeat(p.x * 5, 1) < 0.12f ? 0.8f : 1), 0.18f, 0, 0, 20);
                    kit.Pop();
                }
            }
            Vector2[] roof = { new(-2.5f, -2.4f), new(0, -2.55f), new(2.5f, -2.3f), new(2.6f, 0), new(2.35f, 2.5f), new(0, 2.6f), new(-2.4f, 2.4f), new(-2.55f, 0) };
            kit.Push(new Vector3(0, 2.85f, 0), Quaternion.Euler(8, 0, 4));
            kit.Plate(roof, 0.16f, (u, v, p) => Mathf.Repeat(p.x * 0.8f, 1) < 0.5f ? Pink : Hex("#ff86bd"), 0.25f, 0.05f);
            kit.Pop();
            kit.Push(new Vector3(0.6f, 3.35f, 0.2f), Quaternion.Euler(-24, 28, 0));
            kit.Blob(Vector3.zero, new Vector3(1.25f, 0.07f, 0.85f), (u, v, p) => Mathf.Repeat(p.x * 2.2f, 1) < 0.08f || Mathf.Repeat(p.z * 2.2f, 1) < 0.1f ? Hex("#9fe0ff") : Solar, 0.15f, 0, 0, 40);
            kit.Pop();
            kit.Tube(new[] { new Vector3(-1.9f, 2, -1.7f), new Vector3(-1.95f, 3.4f, -1.7f), new Vector3(-1.85f, 4.8f, -1.7f) }, t => 0.06f, MeshKit.Flat(Cream), 6, 6);
            Pennant(kit, new Vector3(-1.85f, 4.6f, -1.7f), 1.5f, Paints[seed % 6]);
        }

        public static void Pennant(MeshKit kit, Vector3 at, float length, Color colour)
        {
            kit.Patch((u, v) => at + new Vector3(0.12f * Mathf.Sin(u * 5), (v - 0.5f) * 0.8f * (1 - u) - u * 0.15f, u * length), (u, v, p) => Color.Lerp(colour, Cream, u * 0.3f), 8, 2, false);
            kit.Patch((u, v) => at + new Vector3(0.12f * Mathf.Sin((1 - u) * 5) - 0.01f, (v - 0.5f) * 0.8f * u - (1 - u) * 0.15f, (1 - u) * length), MeshKit.Flat(colour * 0.9f), 8, 2, false);
        }

        /// <summary>Camion de la bande, avant vers +Z.</summary>
        public static void Truck(MeshKit kit)
        {
            Color teal = Hex("#19b8a6"), glass = Hex("#6fd8ff");
            kit.Blob(new Vector3(0, 1.65f, 1.75f), new Vector3(1.15f, 0.95f, 0.95f), (u, v, p) => p.y > 1.95f ? Cream : Orange, 0.42f, 0, 0, 30);
            kit.Blob(new Vector3(0, 1.2f, 2.65f), new Vector3(1.05f, 0.5f, 0.75f), MeshKit.Rise(Hex("#e85a10"), Orange, 0.8f, 1.5f), 0.45f, 0, 0, 26);
            kit.Blob(new Vector3(0, 1.98f, 2.42f), new Vector3(0.92f, 0.38f, 0.32f), MeshKit.Rise(Hex("#2f7fd6"), glass, 1.7f, 2.3f), 0.35f, 0, 0, 20);
            kit.Blob(new Vector3(0, 1.05f, -0.8f), new Vector3(1.1f, 0.22f, 1.85f), MeshKit.Flat(teal), 0.2f, 0, 0, 24);
            for (int s = -1; s <= 1; s += 2)
            {
                Color side = s < 0 ? Pink : Yellow;
                kit.Blob(new Vector3(s * 1.05f, 1.7f, -0.8f), new Vector3(0.08f, 0.55f, 1.85f), (u, v, p) => Mathf.Repeat(p.z * 1.2f, 1) < 0.15f ? side * 0.82f : side, 0.2f, 0, 0, 30);
                for (int k = -1; k <= 1; k += 2)
                {
                    kit.Push(new Vector3(s * 1.08f, 0.66f, 0.25f + k * 1.85f), Quaternion.Euler(0, 0, 90));
                    kit.Patch((u, v) => Torus(u, v, 0.46f, 0.22f), (u, v, p) => Mathf.Repeat(u * 14, 1) < 0.3f ? Night * 0.75f : Night, 28, 9, true);
                    kit.Blob(Vector3.zero, new Vector3(0.32f, 0.16f, 0.32f), MeshKit.Flat(Yellow), 0.6f, 0, 0, 14);
                    kit.Pop();
                }
                kit.Blob(new Vector3(s * 0.62f, 1.3f, 3.32f), new Vector3(0.2f, 0.2f, 0.12f), MeshKit.Flat(Cream), 1, 0, 0, 12);
            }
            for (int i = 0; i < 5; i++)
                kit.Blob(new Vector3(Rand(i, 1) * 1.4f - 0.7f, 1.5f + Rand(i, 2) * 0.4f, -2.1f + i * 0.6f), Vector3.one * (0.3f + 0.15f * Rand(i, 3)), MeshKit.Flat(Paints[i]), 0.45f, 0.15f, i, 12);
            kit.Tube(new[] { new Vector3(0.8f, 2, 0.9f), new Vector3(0.82f, 3.2f, 0.85f), new Vector3(0.7f, 4.1f, 0.75f) }, t => 0.04f, MeshKit.Flat(Cream), 6, 6);
            Pennant(kit, new Vector3(0.7f, 3.95f, 0.7f), -1.1f, Hex("#c9f53a"));
        }

        /// <summary>Touffe d'herbes grasses.</summary>
        public static void Tuft(MeshKit kit, int seed)
        {
            for (int i = 0; i < 6; i++)
            {
                kit.Push(Vector3.zero, Quaternion.Euler(0, i * 60 + seed * 20, 0) * Quaternion.Euler(-18 - 20 * Rand(seed, i), 0, 0));
                float h = 0.7f + Rand(seed, i + 9) * 0.6f;
                Color c = i % 2 == 0 ? Hex("#23b98a") : Hex("#7be06a");
                kit.Tube(new[] { Vector3.zero, new Vector3(0, h * 0.5f, 0.12f), new Vector3(0, h * 0.8f, 0.35f) }, t => 0.09f * (1 - t * 0.92f), (u, v, p) => Color.Lerp(c * 0.75f, Color.Lerp(c, Yellow, 0.25f), v), 6, 6);
                kit.Pop();
            }
        }

        public static void Pebbles(MeshKit kit, int seed)
        {
            Color c = seed % 2 == 0 ? Hex("#a97cf0") : Hex("#ff8fb8");
            for (int i = 0; i < 3; i++)
            {
                float s = 0.16f + 0.3f * Rand(seed, i) / (i + 1);
                kit.Blob(new Vector3(Rand(seed, i + 3) * 1.4f - 0.7f, s * 0.3f, Rand(seed, i + 6) * 1.4f - 0.7f), new Vector3(s * 1.3f, s * 0.8f, s), MeshKit.Rise(c * 0.75f, Color.Lerp(c, Cream, 0.35f), -s * 0.3f, s), 0.8f, 0.2f, seed + i, 10);
            }
        }

        /// <summary>Bidon solaire : cuve rayée, couvercle en panneau et éclair.</summary>
        public static void Barrel(MeshKit kit)
        {
            Vector2[] profile = { new(0.52f, -0.05f), new(0.66f, 0.04f), new(0.6f, 0.12f), new(0.62f, 0.5f), new(0.7f, 0.56f), new(0.62f, 0.62f), new(0.62f, 1.02f), new(0.7f, 1.08f), new(0.62f, 1.14f), new(0.6f, 1.42f), new(0.66f, 1.5f), new(0.5f, 1.56f), new(0, 1.58f) };
            kit.Lathe(profile, (u, v, p) => p.y > 1.4f || p.y < 0.13f ? Night : p.y > 0.58f && p.y < 1.08f ? (Mathf.Repeat(u * 10 + p.y * 1.6f, 1) < 0.5f ? Yellow : Pink) : Orange, 22);
            kit.Push(new Vector3(0, 1.6f, 0), Quaternion.identity);
            kit.Blob(Vector3.zero, new Vector3(0.44f, 0.06f, 0.44f), (u, v, p) => Mathf.Repeat(p.x * 4, 1) < 0.12f || Mathf.Repeat(p.z * 4, 1) < 0.12f ? Hex("#9fe0ff") : Solar, 0.3f, 0, 0, 20);
            kit.Pop();
            for (int s = 0; s < 3; s++)
            {
                kit.Push(Vector3.zero, Quaternion.Euler(0, s * 120, 0));
                kit.Blob(new Vector3(0, 1.28f, 0.6f), new Vector3(0.13f, 0.1f, 0.08f), MeshKit.Flat(Hex("#c9f53a")), 0.6f, 0, 0, 10);
                kit.Pop();
            }
        }

        /// <summary>Empilement d'épaves peintes, qui tient dans un cercle de ce rayon.</summary>
        public static void Wreck(MeshKit kit, float radius, int seed)
        {
            float k = radius / 1.8f;
            for (int level = 0; level < 3; level++)
            {
                Color paint = Paints[(seed * 2 + level) % Paints.Length], dark = Color.Lerp(paint, Night, 0.35f);
                float lift = (0.55f + level * 0.95f) * k, turn = Rand(seed, level) * 50 - 25 + level * 80;
                kit.Push(new Vector3((Rand(seed, level + 4) - 0.5f) * 0.35f * k, lift, (Rand(seed, level + 7) - 0.5f) * 0.35f * k), Quaternion.Euler(Rand(seed, level + 2) * 10 - 5, turn, Rand(seed, level + 3) * 12 - 6));
                float w = (1.02f - level * 0.1f) * k, l = (1.75f - level * 0.2f) * k;
                kit.Blob(Vector3.zero, new Vector3(w, 0.42f * k, l), (u, v, p) => Mathf.Abs(p.y - 0.02f) < 0.05f ? dark : MeshKit.Noise3(p.x * 2.4f + seed, p.y * 2.4f, p.z * 2.4f) > 0.7f ? Color.Lerp(paint, Cream, 0.45f) : paint, 0.32f, 0.05f, seed + level, 22);
                kit.Blob(new Vector3(0, 0.45f * k, -0.15f * k), new Vector3(w * 0.8f, 0.3f * k, l * 0.52f), (u, v, p) => p.y > 0.62f * k ? paint : Hex("#5a49a8"), 0.35f, 0, 0, 18);
                for (int s = -1; s <= 1; s += 2)
                {
                    kit.Blob(new Vector3(s * w * 0.6f, 0.02f, l * 0.97f), new Vector3(0.15f, 0.13f, 0.09f) * k, MeshKit.Flat(Cream), 1, 0, 0, 10);
                    if ((seed + level) % 2 == 0) Tyre(kit, new Vector3(s * w, -0.25f * k, l * 0.55f), k);
                    if ((seed + level) % 3 != 0) Tyre(kit, new Vector3(s * w, -0.25f * k, -l * 0.55f), k);
                }
                kit.Pop();
            }
            kit.Push(new Vector3(0.2f * k, 3.1f * k, 0), Quaternion.Euler(18, seed * 47, 10));
            Petal(kit);
            kit.Pop();
        }

        private static void Tyre(MeshKit kit, Vector3 at, float k)
        {
            kit.Push(at, Quaternion.Euler(0, 0, 90), k);
            kit.Patch((u, v) => Torus(u, v, 0.32f, 0.15f), MeshKit.Flat(Night), 18, 7, true);
            kit.Blob(Vector3.zero, new Vector3(0.22f, 0.11f, 0.22f), MeshKit.Flat(Yellow), 0.6f, 0, 0, 10);
            kit.Pop();
        }

        /// <summary>Pneu à moitié enfoui et bout de tôle.</summary>
        public static void Junk(MeshKit kit, int seed)
        {
            kit.Push(new Vector3(0, 0.12f, 0), Quaternion.Euler(Rand(seed, 1) * 50 - 10, Rand(seed, 2) * 360, 0));
            kit.Patch((u, v) => Torus(u, v, 0.42f, 0.19f), MeshKit.Flat(Night), 20, 8, true);
            kit.Pop();
            kit.Push(new Vector3(0.7f, 0.25f, 0.2f), Quaternion.Euler(Rand(seed, 3) * 60 - 30, Rand(seed, 4) * 360, 30));
            kit.Blob(Vector3.zero, new Vector3(0.45f, 0.06f, 0.32f), MeshKit.Flat(Paints[seed % Paints.Length]), 0.25f, 0.1f, seed, 14);
            kit.Pop();
        }

        /// <summary>Pièce de ferraille à ramasser.</summary>
        public static void Scrap(MeshKit kit)
        {
            kit.Patch((u, v) => Gear(u, v), (u, v, p) => Hex("#19b8a6"), 48, 6, true);
            kit.Blob(Vector3.zero, new Vector3(0.2f, 0.17f, 0.2f), MeshKit.Flat(Yellow), 0.7f, 0, 0, 12);
            kit.Blob(new Vector3(0.4f, 0.12f, 0.25f), new Vector3(0.32f, 0.1f, 0.14f), MeshKit.Flat(Pink), 0.3f, 0, 0, 12);
        }

        /// <summary>Petite bête ronde à la carapace orange, avant vers +Z ; ses pattes sont à part.</summary>
        /// <param name="shell">Couleur de la carapace.</param>
        /// <param name="light">Couleur des rayures.</param>
        public static void CritterBody(MeshKit kit, Color shell, Color light)
        {
            Color belly = Hex("#fff3c4");
            kit.Blob(new Vector3(0, 0.55f, 0), new Vector3(0.62f, 0.5f, 0.7f), (u, v, p) => p.y < 0.4f ? belly : Mathf.Sin(p.z * 11) > 0.55f ? light : shell, 0.9f, 0.04f, 3, 26);
            for (int i = 0; i < 4; i++)
                kit.Tube(new[] { new Vector3(0, 0.95f - i * 0.05f, 0.25f - i * 0.22f), new Vector3(0, 1.15f - i * 0.05f, 0.18f - i * 0.24f), new Vector3(0, 1.26f - i * 0.07f, 0.02f - i * 0.26f) }, t => 0.12f * (1 - t * 0.95f), (u, v, p) => Color.Lerp(Hex("#ff4f9a"), Hex("#ffb0d0"), v), 8, 6);
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Blob(new Vector3(s * 0.26f, 0.72f, 0.55f), Vector3.one * 0.17f, MeshKit.Flat(Color.white), 1, 0, 0, 14);
                kit.Blob(new Vector3(s * 0.25f, 0.73f, 0.68f), new Vector3(0.09f, 0.11f, 0.07f), MeshKit.Flat(Hex("#2a1650")), 1, 0, 0, 10);
                kit.Tube(new[] { new Vector3(s * 0.12f, 0.42f, 0.66f), new Vector3(s * 0.15f, 0.34f, 0.8f), new Vector3(s * 0.14f, 0.48f, 0.86f) }, t => 0.06f * (1 - t * 0.9f), MeshKit.Flat(Color.white), 6, 5);
            }
        }

        public static void CritterLeg(MeshKit kit, Color colour) =>
            kit.Tube(new[] { Vector3.zero, new Vector3(0, -0.16f, 0.05f), new Vector3(0, -0.34f, 0.1f) }, t => 0.13f - 0.03f * t, MeshKit.Flat(colour), 8, 5);

        public static void Marble(MeshKit kit) =>
            kit.Blob(Vector3.zero, Vector3.one * 0.5f, (u, v, p) => Mathf.Sin(u * 12.5f + v * 9) > 0.3f ? Color.white : new Color(0.62f, 0.62f, 0.62f), 1, 0, 0, 16);

        private static float Dome(float t, float from) => t < from ? 1 : Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow((t - from) / (1 - from), 2)));

        private static Vector3 Leaf(float u, float v, float length, float width, float arc) =>
            new Vector3((u - 0.5f) * 2 * width * Mathf.Sin(Mathf.Pow(Mathf.Clamp01(v * 0.94f + 0.04f), 0.7f) * Mathf.PI), arc * Mathf.Sin(v * 2.2f) * length * 0.5f + Mathf.Abs(u - 0.5f) * width * 0.6f, v * length);

        public static Vector3 Torus(float u, float v, float big, float small)
        {
            float a = u * Mathf.PI * 2, b = v * Mathf.PI * 2, r = big + small * Mathf.Cos(b);
            return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(b) * small, Mathf.Sin(a) * r);
        }

        private static Vector3 Gear(float u, float v)
        {
            float a = u * Mathf.PI * 2, tooth = Mathf.Sin(a * 8) > 0 ? 0.46f : 0.36f;
            float[] ring = { 0, 0.92f, 1, 1, 0.92f, 0, 0 };
            float[] y = { 0.1f, 0.1f, 0.06f, -0.06f, -0.1f, -0.1f, -0.1f };
            int j = Mathf.RoundToInt(v * 6);
            return new Vector3(Mathf.Cos(a) * tooth * ring[j], y[j], Mathf.Sin(a) * tooth * ring[j]);
        }

        public static float Rand(int a, int b) => Mathf.Repeat(Mathf.Sin(a * 127.1f + b * 311.7f) * 43758.547f, 1);
    }
}
