using UnityEngine;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>Formes des monstres, avant vers +Z, pieds posés en y = 0 sauf pièces articulées.</summary>
    public static partial class Beasts
    {
        private static readonly Color Rose = Hex("#ff3f97"), RoseDark = Hex("#d92579"), Teal = Hex("#1fc2ad"), TealDark = Hex("#12917f"), Cream = Hex("#fff3c4"), Yellow = Hex("#ffd23a");
        private static readonly Color Glass = Hex("#3b56c8"), Solar = Hex("#2f3fc4"), Leaf = Hex("#5fd23a"), LeafDark = Hex("#35a84a"), Ink = Hex("#2a1650"), Orange = Hex("#ff8a1f");
        private static readonly Color Cobalt = Hex("#2f63f2"), CobaltDark = Hex("#1f45c4"), Coral = Hex("#ff6f61"), Sand = Hex("#ff9fb4");
        public const int Feathers = 7;

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static MeshKit.Painter Flat(Color c) => MeshKit.Flat(c);

        private static void Box(MeshKit kit, Vector3 at, Vector3 half, Color colour, float square = 0.22f, int detail = 14) => kit.Blob(at, half, Flat(colour), square, 0, 0, detail);

        private static void Eye(MeshKit kit, Vector3 at, float r, Vector3 look)
        {
            kit.Blob(at, Vector3.one * r, Flat(Color.white), 1, 0, 0, 18);
            kit.Blob(at + look.normalized * (r * 0.72f), Vector3.one * (r * 0.42f), Flat(Ink), 1, 0, 0, 12);
        }

        /// <summary>Corps du crabe : carapace bosselée, ventre clair et sourire.</summary>
        public static void CrabBody(MeshKit kit)
        {
            kit.Blob(V(0, 1.02f, 0.25f), V(1.45f, 0.62f, 1.35f), MeshKit.Rise(Hex("#ff8fc0"), Rose, 0.5f, 1.1f), 0.85f, 0.03f, 2, 34);
            kit.Blob(V(0, 1.32f, 0.1f), V(1.62f, 0.42f, 1.3f), MeshKit.Rise(RoseDark, Rose, 1.05f, 1.4f), 0.8f, 0.03f, 5, 34);
            for (int i = 0; i < 9; i++)
            {
                float a = -1.25f + i * 0.31f;
                kit.Blob(V(Mathf.Sin(a) * 1.5f, 1.4f + 0.05f * (i % 2), 0.1f + Mathf.Cos(a) * 1.2f), Vector3.one * (0.1f + 0.05f * (i % 3)), Flat(Hex("#ff7ab8")), 1, 0, 0, 10);
            }
            kit.Tube(new[] { V(-0.42f, 1.02f, 1.5f), V(-0.2f, 0.9f, 1.62f), V(0.2f, 0.9f, 1.62f), V(0.46f, 1.06f, 1.48f) }, t => 0.045f, Flat(Ink), 7, 12);
        }

        /// <summary>Œil sur sa tige, pivot au pied de la tige.</summary>
        public static void CrabEye(MeshKit kit)
        {
            kit.Tube(new[] { Vector3.zero, V(0, 0.35f, 0.1f), V(0, 0.72f, 0.12f) }, t => 0.16f - 0.04f * t, MeshKit.Rise(RoseDark, Rose, 0, 0.5f), 10, 8);
            Eye(kit, V(0, 0.92f, 0.14f), 0.29f, V(0, 0.05f, 1));
            kit.Blob(V(0, 1.02f, 0.09f), V(0.32f, 0.22f, 0.3f), Flat(Rose), 1, 0, 0, 16);
        }

        /// <summary>Patte droite, pivot à la hanche, pointe au sol à 1 m sous le pivot.</summary>
        public static void CrabLeg(MeshKit kit)
        {
            kit.Tube(new[] { V(-0.2f, 0, 0), V(0.35f, 0.42f, 0), V(0.85f, 0.45f, 0) }, t => 0.27f - 0.03f * t, MeshKit.Rise(RoseDark, Rose, 0, 0.5f), 12, 10);
            kit.Blob(V(0.9f, 0.42f, 0), Vector3.one * 0.29f, Flat(Hex("#ff7ab8")), 1, 0, 0, 14);
            kit.Tube(new[] { V(0.9f, 0.4f, 0), V(1.18f, -0.1f, 0), V(1.22f, -0.98f, 0) }, t => Mathf.Lerp(0.25f, 0.05f, t * t), (u, v, p) => Color.Lerp(Rose, RoseDark, Mathf.InverseLerp(-0.3f, -0.8f, p.y)), 12, 12);
        }

        /// <summary>Bras droit et paume de la pince, pivot à l'épaule.</summary>
        public static void CrabArm(MeshKit kit)
        {
            kit.Tube(new[] { V(-0.2f, 0, 0), V(0.55f, 0.25f, 0.25f), V(0.95f, 0.15f, 0.8f) }, t => 0.27f, MeshKit.Rise(RoseDark, Rose, -0.1f, 0.3f), 12, 10);
            kit.Blob(V(1.0f, 0.2f, 1.25f), V(0.62f, 0.5f, 0.68f), MeshKit.Rise(TealDark, Teal, -0.2f, 0.4f), 0.8f, 0.04f, 4, 28);
            Jaw(kit, V(1.3f, 0.14f, 1.6f), V(1.62f, 0.12f, 2.3f), V(0.98f, 0.04f, 2.95f), 0.42f);
            for (int i = 0; i < 4; i++) kit.Blob(V(0.72f + 0.17f * i, 0.58f + 0.05f * (i % 2), 1.0f + 0.16f * i), Vector3.one * 0.09f, Flat(Hex("#6fe8d6")), 1, 0, 0, 9);
        }

        /// <summary>Doigt mobile de la pince, pivot à sa charnière.</summary>
        public static void CrabThumb(MeshKit kit) => Jaw(kit, Vector3.zero, V(-0.28f, 0, 0.6f), V(0.16f, 0, 1.25f), 0.3f);

        private static void Jaw(MeshKit kit, Vector3 a, Vector3 b, Vector3 c, float r) =>
            kit.Tube(new[] { a, b, c }, t => Mathf.Max(0.05f, r * Mathf.Sqrt(1 - t * t * 0.98f)), (u, v, p) => Color.Lerp(Teal, Hex("#8ff5e2"), Mathf.InverseLerp(0.55f, 1, v)), 14, 16);

        /// <summary>Wagon porté en coquille, pivot sous le plancher.</summary>
        public static void Tram(MeshKit kit)
        {
            Box(kit, V(0, 0.52f, 0), V(1.05f, 0.5f, 1.85f), Teal, 0.24f, 30);
            Box(kit, V(0, 0.2f, 0), V(1.12f, 0.13f, 1.92f), TealDark, 0.2f, 24);
            Box(kit, V(0, 0.98f, 0), V(1.09f, 0.07f, 1.89f), Cream, 0.2f, 24);
            Box(kit, V(0, 1.4f, 0), V(0.99f, 0.46f, 1.78f), Yellow, 0.24f, 30);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (i == 1) continue;
                    Box(kit, V(s * 0.98f, 1.42f, -1.2f + i * 0.8f), V(0.05f, 0.31f, 0.29f), Cream, 0.25f);
                    Box(kit, V(s * 1.02f, 1.42f, -1.2f + i * 0.8f), V(0.05f, 0.24f, 0.22f), Glass, 0.25f);
                }
                Box(kit, V(s * 1.05f, 0.98f, -0.4f), V(0.06f, 0.78f, 0.32f), Orange, 0.2f);
                Box(kit, V(s * 1.1f, 1.32f, -0.4f), V(0.05f, 0.3f, 0.21f), Glass, 0.25f);
                for (int k = -1; k <= 1; k++)
                {
                    Box(kit, V(k * 0.56f, 1.42f, s * 1.74f), V(0.24f, 0.31f, 0.07f), Cream, 0.25f);
                    Box(kit, V(k * 0.56f, 1.42f, s * 1.79f), V(0.18f, 0.24f, 0.06f), Glass, 0.25f);
                }
                kit.Blob(V(0, 0.62f, s * 1.83f), V(0.24f, 0.24f, 0.12f), Flat(Cream), 1, 0, 0, 18);
                kit.Blob(V(0, 0.62f, s * 1.9f), V(0.16f, 0.16f, 0.1f), Flat(Hex("#fff13a")), 1, 0, 0, 14);
                Vine(kit, V(s * 0.9f, 2.0f, -1.5f), s);
                Vine(kit, V(s * 1.0f, 0.35f, 1.35f * s), s + 4);
            }
            Box(kit, V(0, 1.95f, 0), V(1.14f, 0.17f, 1.96f), TealDark, 0.3f, 30);
            Box(kit, V(0, 2.15f, 0), V(0.72f, 0.16f, 1.5f), Teal, 0.3f, 24);
            Panel(kit, V(0, 2.36f, 0.42f), Quaternion.Euler(-4, 0, 0), 3, 4, 0.36f);
            kit.Tube(new[] { V(0, 2.28f, -0.85f), V(0, 2.75f, -1.25f), V(0, 3.1f, -0.75f) }, t => 0.055f, Flat(Orange), 8, 10);
            kit.Tube(new[] { V(-0.55f, 3.06f, -0.75f), V(0, 3.16f, -0.75f), V(0.55f, 3.06f, -0.75f) }, t => 0.06f, Flat(Yellow), 8, 8);
        }

        /// <summary>Panneau solaire de `columns` sur `rows` cellules, posé à plat.</summary>
        public static void Panel(MeshKit kit, Vector3 at, Quaternion turn, int columns, int rows, float cell)
        {
            kit.Push(at, turn);
            Box(kit, Vector3.zero, V(columns * cell / 2 + 0.07f, 0.05f, rows * cell / 2 + 0.07f), Cream, 0.15f, 16);
            for (int i = 0; i < columns; i++)
                for (int j = 0; j < rows; j++)
                    Box(kit, V((i - (columns - 1) / 2f) * cell, 0.045f, (j - (rows - 1) / 2f) * cell), V(cell * 0.45f, 0.04f, cell * 0.45f), (i + j) % 2 == 0 ? Solar : Hex("#4a6bff"), 0.18f, 8);
            kit.Pop();
        }

        private static void Vine(MeshKit kit, Vector3 at, int seed)
        {
            for (int i = 0; i < 5; i++)
                kit.Blob(at + V(Props.Rand(i, seed) * 0.5f - 0.25f, Props.Rand(i, seed + 1) * 0.35f - 0.15f, Props.Rand(i, seed + 2) * 1.1f - 0.5f), Vector3.one * (0.17f + 0.13f * Props.Rand(i, seed + 3)),
                    Flat(i % 2 == 0 ? Leaf : LeafDark), 1, 0.25f, i + seed, 12);
        }

        /// <summary>Corps de l'Autruche : ventre rond, ailes et départ des cuisses.</summary>
        public static void OstrichBody(MeshKit kit)
        {
            kit.Blob(V(0, 2.35f, 0), V(1.22f, 1.12f, 1.55f), MeshKit.Rise(CobaltDark, Cobalt, 1.4f, 2.6f), 1, 0.03f, 3, 40);
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Blob(V(s * 1.12f, 2.35f, -0.05f), V(0.36f, 0.68f, 0.95f), MeshKit.Rise(CobaltDark, Hex("#5b8bff"), 1.7f, 2.9f), 1, 0.05f, s + 6, 24);
                for (int i = 0; i < 4; i++)
                    kit.Blob(V(s * (1.14f - i * 0.02f), 2.05f + i * 0.2f, -0.95f - 0.06f * i), V(0.14f, 0.12f, 0.42f), Flat(i % 2 == 0 ? Yellow : Orange), 0.8f, 0, 0, 14);
                kit.Blob(V(s * 0.58f, 1.55f, 0.05f), V(0.42f, 0.55f, 0.46f), MeshKit.Rise(Coral, CobaltDark, 1.2f, 1.6f), 1, 0, 0, 20);
            }
            kit.Blob(V(0, 2.75f, -1.25f), V(0.5f, 0.42f, 0.42f), Flat(CobaltDark), 1, 0.08f, 2, 18);
        }

        /// <summary>Jambe, pivot à la hanche, pied à 1,45 m sous le pivot.</summary>
        public static void OstrichLeg(MeshKit kit)
        {
            Color dark = Hex("#e0503f");
            kit.Tube(new[] { V(0, 0.1f, 0), V(0, -0.45f, -0.22f), V(0, -0.85f, -0.05f), V(0, -1.32f, 0) }, t => Mathf.Lerp(0.26f, 0.13f, Mathf.Sqrt(t)), MeshKit.Rise(dark, Coral, -1.3f, -0.3f), 12, 14);
            kit.Blob(V(0, -0.62f, -0.16f), Vector3.one * 0.21f, Flat(Coral), 1, 0, 0, 14);
            for (int i = -1; i <= 1; i++)
            {
                Vector3 way = V(i * 0.3f, 0, i == 0 ? 0.62f : 0.46f);
                kit.Tube(new[] { V(0, -1.3f, 0), V(way.x * 0.5f, -1.27f, way.z * 0.5f), V(way.x, -1.38f, way.z) }, t => 0.14f - 0.03f * t, Flat(Coral), 10, 7);
                kit.Blob(V(way.x * 1.1f, -1.4f, way.z * 1.12f), V(0.09f, 0.07f, 0.14f), Flat(Cream), 1, 0, 0, 9);
            }
        }

        /// <summary>Cou plongé dans le sable, devant le corps.</summary>
        public static void OstrichPlunge(MeshKit kit)
        {
            kit.Tube(new[] { V(0, 2.55f, 0.95f), V(0, 2.2f, 1.75f), V(0, 1.1f, 2.15f), V(0, -0.2f, 2.3f) }, t => Mathf.Lerp(0.62f, 0.24f, Mathf.Sqrt(t)), MeshKit.Rise(CobaltDark, Cobalt, 0.2f, 2.2f), 16, 18);
            Mound(kit, V(0, 0, 2.3f), 0.95f, 1);
        }

        /// <summary>Cou dressé et tête, pivot au départ du cou.</summary>
        public static void OstrichNeck(MeshKit kit)
        {
            kit.Tube(new[] { V(0, -0.35f, -0.35f), V(0, 0.15f, 0.35f), V(0, 0.95f, 0.45f), V(0, 1.75f, 0.75f) }, t => Mathf.Lerp(0.62f, 0.2f, Mathf.Sqrt(t)), MeshKit.Rise(Cobalt, Hex("#5b8bff"), 0, 1.8f), 16, 18);
            Skull(kit, V(0, 1.95f, 0.85f));
        }

        /// <summary>Tête sortie du sable au bout de son cou.</summary>
        public static void OstrichHead(MeshKit kit)
        {
            kit.Tube(new[] { V(0, -0.8f, 0), V(0, 0.5f, -0.22f), V(0, 1.15f, 0.1f), V(0, 1.75f, 0.02f) }, t => 0.27f - 0.06f * t, MeshKit.Rise(CobaltDark, Cobalt, 0, 1.2f), 14, 16);
            Skull(kit, V(0, 1.95f, 0.1f));
        }

        private static void Skull(MeshKit kit, Vector3 at)
        {
            kit.Push(at, Quaternion.identity, 1.35f);
            kit.Blob(Vector3.zero, V(0.32f, 0.3f, 0.34f), Flat(Cobalt), 1, 0, 0, 22);
            kit.Blob(V(0, -0.03f, 0.42f), V(0.2f, 0.09f, 0.3f), MeshKit.Rise(Orange, Yellow, -0.1f, 0.05f), 0.9f, 0, 0, 18);
            kit.Blob(V(0, -0.17f, 0.34f), V(0.15f, 0.06f, 0.22f), Flat(Orange), 0.9f, 0, 0, 14);
            for (int s = -1; s <= 1; s += 2)
            {
                Eye(kit, V(s * 0.19f, 0.12f, 0.2f), 0.15f, V(s * 0.2f, 0.1f, 1));
                kit.Push(V(s * 0.18f, 0.27f, 0.24f), Quaternion.Euler(20, 0, s * -24));
                kit.Blob(Vector3.zero, V(0.19f, 0.055f, 0.12f), Flat(CobaltDark), 0.8f, 0, 0, 12);
                kit.Pop();
            }
            for (int i = 0; i < 6; i++)
            {
                float a = (i - 2.5f) * 0.5f;
                kit.Tube(new[] { V(0, 0.24f, -0.08f), V(Mathf.Sin(a) * 0.28f, 0.42f, -0.16f), V(Mathf.Sin(a) * 0.52f, 0.42f + 0.16f * Mathf.Cos(a), -0.3f) }, t => 0.055f * (1 - t * 0.8f), Flat(i % 2 == 0 ? Cobalt : Yellow), 7, 7);
            }
            kit.Pop();
        }

        /// <summary>Bourrelet de sable autour d'un trou.</summary>
        public static void Mound(MeshKit kit, Vector3 at, float r, int seed)
        {
            kit.Push(at, Quaternion.identity, r);
            kit.Lathe(new[] { V2(1.25f, -0.03f), V2(1, 0.1f), V2(0.72f, 0.27f), V2(0.45f, 0.3f), V2(0.26f, 0.12f) }, MeshKit.Rise(Hex("#ff7f9e"), Sand, 0, 0.3f), 26, 0.16f, seed);
            kit.Pop();
        }

        private static Vector2 V2(float x, float y) => new Vector2(x, y);

        /// <summary>Plume solaire dressée le long de +Y, pivot à la base.</summary>
        public static void Feather(MeshKit kit)
        {
            kit.Push(Vector3.zero, Quaternion.Euler(-90, 0, 0));
            kit.Plate(new[] { V2(-0.13f, 0), V2(0.13f, 0), V2(0.36f, 1.9f), V2(0.3f, 2.1f), V2(0, 2.18f), V2(-0.3f, 2.1f), V2(-0.36f, 1.9f) }, 0.12f, Flat(Yellow), 0, 0.1f);
            for (int i = 0; i < 4; i++)
            {
                float z = 0.5f + i * 0.41f, half = 0.13f + 0.105f * z * 0.9f;
                foreach (float side in new[] { -1f, 1f })
                    for (int k = -1; k <= 1; k += 2)
                        Box(kit, V(k * half * 0.5f, side * 0.06f, z), V(half * 0.42f, 0.03f, 0.17f), i == 3 ? Orange : k > 0 ? Solar : Hex("#4a6bff"), 0.2f, 8);
            }
            kit.Pop();
        }

        /// <summary>Chapardeur : masque clair et gros baluchon.</summary>
        public static void Thief(MeshKit kit)
        {
            Color night = Hex("#5b2fd0");
            Face(kit, night, Hex("#8f63ff"), V(0.56f, 0.48f, 0.62f));
            kit.Blob(V(0, 0.76f, 0.42f), V(0.5f, 0.17f, 0.3f), Flat(Color.white), 0.9f, 0, 0, 20);
            Eyes(kit, 0.76f, 0.62f);
            kit.Blob(V(0, 1.12f, -0.38f), V(0.52f, 0.5f, 0.5f), MeshKit.Rise(Orange, Yellow, 0.7f, 1.2f), 1, 0.12f, 4, 22);
            kit.Tube(new[] { V(0, 1.5f, -0.4f), V(0.05f, 1.72f, -0.42f), V(0.22f, 1.85f, -0.4f) }, t => 0.1f + 0.08f * t, Flat(Yellow), 9, 6);
            kit.Blob(V(0, 1.56f, -0.4f), V(0.17f, 0.06f, 0.17f), Flat(Hex("#ff3f97")), 1, 0, 0, 12);
        }

        /// <summary>Cracheur : gros tube à bave dressé vers l'avant.</summary>
        public static void Spitter(MeshKit kit)
        {
            Color skin = Hex("#a4e82a");
            Face(kit, skin, Hex("#f0ff7a"), V(0.6f, 0.5f, 0.62f));
            Eyes(kit, 0.86f, 0.48f);
            kit.Tube(new[] { V(0, 0.6f, 0.45f), V(0, 0.72f, 0.85f), V(0, 1.0f, 1.1f) }, t => 0.17f + 0.1f * t, MeshKit.Rise(Hex("#6fbf1f"), skin, 0.5f, 0.9f), 14, 9);
            kit.Blob(V(0, 1.03f, 1.12f), V(0.2f, 0.1f, 0.18f), Flat(Hex("#8a2be2")), 1, 0, 0, 14);
            for (int i = 0; i < 5; i++) kit.Blob(V(Props.Rand(i, 1) * 0.8f - 0.4f, 0.98f + 0.08f * Props.Rand(i, 2), -0.1f - 0.35f * Props.Rand(i, 3)), Vector3.one * (0.09f + 0.08f * Props.Rand(i, 4)), Flat(Hex("#8a2be2")), 1, 0, 0, 10);
        }

        /// <summary>Pétard : boule rayée à mèche.</summary>
        public static void Popper(MeshKit kit)
        {
            Color red = Hex("#ff2f55");
            kit.Blob(V(0, 0.72f, 0), V(0.62f, 0.62f, 0.62f), (u, v, p) => Mathf.Repeat(u * 6, 1) < 0.5f ? red : Cream, 1, 0, 0, 36);
            Eyes(kit, 0.82f, 0.52f);
            kit.Lathe(new[] { V2(0.24f, 1.25f), V2(0.24f, 1.42f), V2(0.001f, 1.42f) }, Flat(Yellow), 16);
            kit.Tube(new[] { V(0, 1.4f, 0), V(0.05f, 1.62f, -0.05f), V(0.25f, 1.72f, -0.1f) }, t => 0.05f, Flat(Ink), 7, 7);
            kit.Blob(V(0.28f, 1.74f, -0.1f), Vector3.one * 0.12f, Flat(Hex("#fff13a")), 1, 0.3f, 3, 10);
        }

        private static void Face(MeshKit kit, Color shell, Color light, Vector3 radii) =>
            kit.Blob(V(0, 0.55f, 0), radii, (u, v, p) => p.y < 0.4f ? Cream : Mathf.Sin(p.z * 11) > 0.55f ? light : shell, 0.9f, 0.04f, 3, 26);

        private static void Eyes(MeshKit kit, float y, float z)
        {
            for (int s = -1; s <= 1; s += 2) Eye(kit, V(s * 0.23f, y, z), 0.17f, V(s * 0.1f, 0.05f, 1));
        }

        /// <summary>Tacot à trois roues chargé de bric-à-brac, sans ses roues.</summary>
        public static void Cart(MeshKit kit)
        {
            kit.Blob(V(0, 0.95f, 0.75f), V(0.92f, 0.5f, 0.95f), MeshKit.Rise(Hex("#e8206f"), Rose, 0.6f, 1.2f), 0.6f, 0, 0, 28);
            Box(kit, V(0, 0.75f, -0.75f), V(1.05f, 0.22f, 1.15f), Teal, 0.22f, 22);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(kit, V(s * 1.02f, 1.12f, -0.75f), V(0.08f, 0.3f, 1.15f), s < 0 ? Yellow : Orange, 0.2f, 16);
                kit.Blob(V(s * 0.5f, 1.05f, 1.62f), V(0.22f, 0.22f, 0.12f), Flat(Cream), 1, 0, 0, 16);
                kit.Blob(V(s * 0.5f, 1.05f, 1.7f), V(0.15f, 0.15f, 0.08f), Flat(Hex("#fff13a")), 1, 0, 0, 12);
            }
            kit.Tube(new[] { V(-0.34f, 0.86f, 1.68f), V(0, 0.78f, 1.74f), V(0.34f, 0.86f, 1.68f) }, t => 0.05f, Flat(Ink), 7, 8);
            Box(kit, V(0, 1.42f, 0.42f), V(0.72f, 0.3f, 0.1f), Hex("#7ae0ff"), 0.3f, 16);
            Box(kit, V(-0.4f, 1.3f, -0.45f), V(0.42f, 0.42f, 0.45f), Hex("#5b3fd6"), 0.25f, 16);
            Box(kit, V(0.45f, 1.25f, -0.6f), V(0.4f, 0.36f, 0.5f), Yellow, 0.25f, 16);
            kit.Blob(V(-0.2f, 1.35f, -1.35f), V(0.55f, 0.45f, 0.42f), Flat(Hex("#29a9ff")), 0.9f, 0.15f, 2, 20);
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 2; k++) kit.Tube(new[] { V(s * 0.85f, 0.95f, 0.05f - k * 1.6f), V(s * 0.82f, 2.35f, 0.05f - k * 1.6f) }, t => 0.05f, Flat(Cream), 7, 4);
            Panel(kit, V(0, 2.42f, -0.75f), Quaternion.Euler(6, 0, 0), 4, 5, 0.42f);
            Props.Pennant(kit, V(0.82f, 2.95f, -1.55f), -0.9f, Leaf);
            kit.Tube(new[] { V(0.82f, 2.3f, -1.55f), V(0.82f, 3.15f, -1.55f) }, t => 0.035f, Flat(Cream), 6, 3);
        }

        /// <summary>Roue centrée, axe le long de X.</summary>
        public static void Wheel(MeshKit kit)
        {
            kit.Push(Vector3.zero, Quaternion.Euler(0, 0, 90));
            kit.Patch((u, v) => Props.Torus(u, v, 0.38f, 0.17f), (u, v, p) => Mathf.Repeat(u * 12, 1) < 0.35f ? Hex("#5a3f8a") : Hex("#3a2a5a"), 26, 9, true);
            kit.Blob(Vector3.zero, V(0.27f, 0.14f, 0.27f), Flat(Yellow), 0.6f, 0, 0, 14);
            for (int i = 0; i < 3; i++) kit.Blob(V(Mathf.Cos(i * 2.1f) * 0.15f, 0, Mathf.Sin(i * 2.1f) * 0.15f), V(0.05f, 0.17f, 0.05f), Flat(Orange), 1, 0, 0, 8);
            kit.Pop();
        }

        /// <summary>Socle, bras et anneau de l'accumulateur ; le verre et la lumière sont à part.</summary>
        public static void Station(MeshKit kit)
        {
            kit.Lathe(new[] { V2(1.35f, 0), V2(1.3f, 0.28f), V2(1.05f, 0.42f), V2(0.95f, 0.62f), V2(0.001f, 0.62f) }, MeshKit.Rise(TealDark, Teal, 0, 0.5f), 32);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3;
                kit.Blob(V(Mathf.Sin(a) * 1.16f, 0.36f, Mathf.Cos(a) * 1.16f), Vector3.one * 0.13f, Flat(i % 2 == 0 ? Yellow : Rose), 1, 0, 0, 10);
            }
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2 / 3 + 0.5f;
                Vector3 way = V(Mathf.Sin(a), 0, Mathf.Cos(a));
                kit.Tube(new[] { way * 0.95f + V(0, 0.5f, 0), way * 0.98f + V(0, 1.4f, 0), way * 0.78f + V(0, 2.45f, 0) }, t => 0.1f, Flat(i == 0 ? Orange : i == 1 ? Rose : Yellow), 9, 8);
            }
            kit.Push(V(0, 2.42f, 0), Quaternion.identity);
            kit.Patch((u, v) => Props.Torus(u, v, 0.76f, 0.15f), Flat(Cream), 30, 9, true);
            kit.Pop();
        }

        /// <summary>Colonne de lumière de hauteur 1, à étirer selon la charge.</summary>
        public static void Charge(MeshKit kit) =>
            kit.Lathe(new[] { V2(0.001f, 0), V2(0.56f, 0), V2(0.6f, 0.5f), V2(0.56f, 1), V2(0.001f, 1.03f) }, (u, v, p) => Color.Lerp(Orange, Hex("#fff13a"), p.y), 24);

        /// <summary>Soleil à rayons qui tourne au sommet de la borne.</summary>
        public static void Sun(MeshKit kit)
        {
            kit.Blob(Vector3.zero, Vector3.one * 0.42f, MeshKit.Rise(Orange, Hex("#fff13a"), -0.3f, 0.2f), 1, 0, 0, 22);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4;
                Vector3 way = V(Mathf.Sin(a), 0.1f, Mathf.Cos(a));
                kit.Tube(new[] { way * 0.45f, way * 0.7f, way * 0.98f }, t => 0.15f * (1 - t * 0.85f), Flat(i % 2 == 0 ? Yellow : Orange), 9, 6);
            }
        }

        /// <summary>Batterie à rapporter, debout.</summary>
        public static void Cell(MeshKit kit)
        {
            kit.Lathe(new[] { V2(0.001f, 0), V2(0.34f, 0), V2(0.38f, 0.08f), V2(0.38f, 0.26f), V2(0.35f, 0.28f), V2(0.35f, 0.72f), V2(0.38f, 0.74f), V2(0.38f, 0.92f), V2(0.3f, 1), V2(0.16f, 1), V2(0.16f, 1.13f), V2(0.001f, 1.13f) },
                (u, v, p) => p.y > 0.98f ? Cream : p.y > 0.27f && p.y < 0.73f ? Hex("#fff13a") : Teal, 22);
            kit.Tube(new[] { V(0.06f, 0.68f, 0.36f), V(-0.08f, 0.5f, 0.37f), V(0.08f, 0.5f, 0.37f), V(-0.06f, 0.32f, 0.36f) }, t => 0.045f, Flat(Orange), 6, 9);
        }

        /// <summary>Drapeau d'arrivée du convoi.</summary>
        public static void Goal(MeshKit kit)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Tube(new[] { V(s * 2.6f, 0, 0), V(s * 2.6f, 4.2f, 0) }, t => 0.12f, Flat(s < 0 ? Rose : Teal), 10, 5);
                kit.Blob(V(s * 2.6f, 4.3f, 0), Vector3.one * 0.24f, Flat(Hex("#fff13a")), 1, 0, 0, 12);
                kit.Blob(V(s * 2.6f, 0.15f, 0), V(0.4f, 0.22f, 0.4f), Flat(Yellow), 0.6f, 0, 0, 14);
            }
            for (int i = 0; i < 9; i++)
            {
                float t = (i + 0.5f) / 9, y = 4.05f - Mathf.Sin(t * Mathf.PI) * 0.5f;
                kit.Push(V(Mathf.Lerp(-2.6f, 2.6f, t), y, 0), Quaternion.Euler(90, 0, 0));
                kit.Plate(new[] { V2(-0.26f, 0), V2(0.26f, 0), V2(0, 0.55f) }, 0.05f, Flat(Props.Paints[i % Props.Paints.Length]));
                kit.Pop();
            }
        }

        private static readonly Color Fur = Hex("#ff4fa3"), FurLight = Hex("#ff8cc6"), Stripe = Hex("#8a3df0"), Belly = Hex("#fff0d8"), Bright = Hex("#ffd21f"), Tomato = Hex("#ff4b3e");
        private static readonly Color[] Cars = { Hex("#1fc2ad"), Hex("#ff4f9a"), Hex("#3f6bff"), Hex("#ff8a1f"), Hex("#8a3df0"), Hex("#5fd23a") };
        public const int CarColours = 6;

        /// <summary>Pelage rayé, clair dessous.</summary>
        private static Color Coat(Vector3 p, float low, float high)
        {
            if (p.y < low) return Belly;
            bool band = Mathf.Sin(p.z * 5.2f + Mathf.Abs(p.x) * 2.2f) > 0.55f && p.y > (low + high) / 2;
            return band ? Stripe : Color.Lerp(Fur, FurLight, Mathf.InverseLerp(low, high, p.y));
        }

        /// <summary>Corps en miche de Matelas, sous son plaid de cellules solaires.</summary>
        public static void CatBody(MeshKit kit)
        {
            kit.Blob(V(0, 1.3f, -0.15f), V(1.5f, 1.12f, 1.95f), (u, v, p) => Coat(p, 0.75f, 2.3f), 0.92f, 0.02f, 4, 56);
            kit.Blob(V(0, 1.15f, -1.5f), V(1.25f, 0.95f, 0.8f), (u, v, p) => Coat(p, 0.7f, 2), 1, 0, 0, 30);
            const int across = 9, along = 7;
            kit.Patch((u, v) =>
            {
                float a = Mathf.Lerp(-1.12f, 1.12f, u), z = Mathf.Lerp(0.55f, -1.35f, v), k = Mathf.Sqrt(1 - Mathf.Pow((z + 0.15f) / 2.12f, 2));
                float wave = 0.03f * Mathf.Sin(u * 30) * Mathf.Abs(u - 0.5f) * 2;
                return V(Mathf.Sin(a) * 1.62f * k, 1.3f + Mathf.Cos(a) * 1.24f * k, z + wave);
            }, (u, v, p) =>
            {
                float edge = Mathf.Min(Mathf.Min(u, 1 - u) * 1.6f, Mathf.Min(v, 1 - v));
                if (edge < 0.07f) return Bright;
                float a = Mathf.Repeat(u * across, 1), b = Mathf.Repeat(v * along, 1);
                return a < 0.14f || b < 0.14f ? Hex("#9fd4ff") : ((int)(u * across) + (int)(v * along)) % 2 == 0 ? Solar : Glass;
            }, 90, 64, false);
        }

        public static void CatLeg(MeshKit kit)
        {
            kit.Blob(V(0, -0.4f, 0), V(0.42f, 0.62f, 0.46f), (u, v, p) => Coat(p, -0.72f, 0.2f), 1, 0, 0, 20);
            kit.Blob(V(0, -0.82f, 0.16f), V(0.44f, 0.26f, 0.56f), Flat(Belly), 0.9f, 0, 0, 18);
            for (int i = -1; i <= 1; i++) kit.Blob(V(i * 0.17f, -0.8f, 0.66f), V(0.035f, 0.13f, 0.05f), Flat(FurLight), 1, 0, 0, 8);
        }

        public static void CatTail(MeshKit kit) =>
            kit.Tube(new[] { V(0, 0, 0), V(0.1f, 0.15f, -0.8f), V(0.5f, 0.75f, -1.35f), V(0.45f, 1.5f, -1.45f), V(-0.1f, 1.9f, -1.2f) }, t => Mathf.Lerp(0.3f, 0.22f, t) * (t > 0.96f ? 0.75f : 1),
                (u, v, p) => Mathf.Repeat((p.y - p.z) * 1.6f, 1) < 0.38f ? Stripe : Fur, 14, 40);

        /// <summary>Tête de Matelas dans sa collerette de pétales, sans les yeux.</summary>
        public static void CatHead(MeshKit kit)
        {
            for (int i = 0; i < 12; i++)
            {
                Quaternion turn = Quaternion.Euler(0, 0, i * 30);
                kit.Push(turn * V(0, 1.0f, 0) + V(0, 0, -0.32f - 0.07f * (i % 2)), turn * Quaternion.Euler(-14, 0, 0));
                kit.Blob(V(0, 0.1f, 0), V(0.3f, 0.5f, 0.1f), MeshKit.Rise(Orange, Bright, -0.2f, 0.35f), 1, 0, 0, 14);
                kit.Pop();
            }
            kit.Blob(V(0, 0, 0.1f), V(1.12f, 0.95f, 0.88f), (u, v, p) => p.y > 0.42f && Mathf.Abs(Mathf.Repeat(p.x * 2.6f + 0.5f, 1) - 0.5f) < 0.2f && Mathf.Abs(p.x) < 0.55f ? Stripe : Color.Lerp(Fur, FurLight, Mathf.InverseLerp(-0.5f, 0.8f, p.y)), 0.95f, 0, 0, 44);
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Tube(new[] { V(s * 0.62f, 0.55f, 0), V(s * 0.78f, 0.95f, 0.02f), V(s * 0.84f, 1.25f, 0.06f) }, t => Mathf.Lerp(0.4f, 0.05f, t), Flat(Fur), 14, 14);
                kit.Tube(new[] { V(s * 0.63f, 0.62f, 0.17f), V(s * 0.77f, 0.93f, 0.15f), V(s * 0.82f, 1.12f, 0.12f) }, t => Mathf.Lerp(0.27f, 0.04f, t), Flat(Stripe), 12, 12);
                kit.Blob(V(s * 0.28f, -0.3f, 0.86f), V(0.36f, 0.28f, 0.24f), Flat(Belly), 1, 0, 0, 20);
                for (int i = 0; i < 3; i++)
                    kit.Tube(new[] { V(s * 0.45f, -0.25f - i * 0.08f, 0.98f), V(s * 0.95f, -0.17f - i * 0.14f, 1.02f), V(s * 1.4f, -0.1f - i * 0.24f, 0.85f) }, t => Mathf.Lerp(0.032f, 0.012f, t), Flat(Cream), 6, 10);
            }
            kit.Blob(V(0, -0.56f, 0.76f), V(0.26f, 0.16f, 0.2f), Flat(Belly), 1, 0, 0, 16);
            kit.Blob(V(0, -0.12f, 1.05f), V(0.16f, 0.11f, 0.1f), Flat(Teal), 1, 0, 0, 14);
        }

        public static void CatEyesOpen(MeshKit kit)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Blob(V(s * 0.46f, 0.12f, 0.86f), V(0.25f, 0.29f, 0.12f), Flat(Hex("#d9ff4a")), 1, 0, 0, 20);
                kit.Blob(V(s * 0.44f, 0.12f, 0.955f), V(0.09f, 0.23f, 0.05f), Flat(Ink), 1, 0, 0, 14);
                kit.Blob(V(s * 0.4f, 0.24f, 0.99f), V(0.05f, 0.06f, 0.03f), Flat(Color.white), 1, 0, 0, 8);
            }
        }

        public static void CatEyesShut(MeshKit kit)
        {
            for (int s = -1; s <= 1; s += 2)
                kit.Tube(new[] { V(s * 0.24f, 0.13f, 0.95f), V(s * 0.45f, 0.01f, 0.95f), V(s * 0.68f, 0.12f, 0.84f) }, t => 0.055f, Flat(Ink), 8, 14);
        }

        /// <summary>Tête de la Chenille : motrice de manège au grand sourire.</summary>
        public static void TrainHead(MeshKit kit)
        {
            kit.Blob(V(0, 1.45f, 0), V(1.28f, 1.2f, 1.22f), (u, v, p) => p.y < 0.95f ? Tomato : Color.Lerp(Orange, Bright, Mathf.InverseLerp(0.9f, 2.2f, p.y)), 0.9f, 0, 0, 44);
            Box(kit, V(0, 0.55f, -0.1f), V(1.05f, 0.25f, 1.2f), Tomato, 0.3f, 18);
            kit.Tube(Arc(0.92f, 1.16f, 1.02f), t => 0.2f * Mathf.Sin(Mathf.Clamp(t, 0.06f, 0.94f) * Mathf.PI), Flat(Ink), 12, 30);
            for (int i = 0; i < 7; i++)
            {
                float a = (i - 3) * 0.2f;
                Box(kit, V(Mathf.Sin(a) * 0.98f, 1.2f - 0.2f * Mathf.Cos(a * 1.6f), 0.03f + Mathf.Cos(a) * 1.18f), V(0.085f, 0.09f, 0.06f), Color.white, 0.4f, 10);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Eye(kit, V(s * 0.46f, 1.86f, 0.86f), 0.36f, V(-s * 0.12f, 0.02f, 1));
                kit.Blob(V(s * 0.95f, 1.32f, 0.72f), V(0.2f, 0.17f, 0.12f), Flat(Rose), 1, 0, 0, 14);
            }
            kit.Blob(V(0, 1.52f, 1.26f), V(0.23f, 0.21f, 0.2f), Flat(Tomato), 1, 0, 0, 18);
            kit.Lathe(new[] { new Vector2(0.86f, 2.36f), new Vector2(0.95f, 2.46f), new Vector2(0.86f, 2.56f), new Vector2(0.6f, 2.6f), new Vector2(0, 2.62f) },
                (u, v, p) => Mathf.Repeat(u * 12, 1) < 0.5f ? Cream : Teal, 48);
        }

        private static Vector3[] Arc(float half, float y, float z)
        {
            var path = new Vector3[7];
            for (int i = 0; i < path.Length; i++)
            {
                float k = i / 3f - 1;
                path[i] = V(half * Mathf.Sin(k * 1.1f) / Mathf.Sin(1.1f), y - 0.3f * (1 - k * k), z * (0.42f + 0.68f * Mathf.Cos(k * 1.05f)));
            }
            return path;
        }

        public static void Antenna(MeshKit kit)
        {
            kit.Tube(new[] { V(0, 0, 0), V(0, 0.45f, 0.05f), V(0, 0.8f, 0.3f) }, t => 0.055f, Flat(Teal), 8, 12);
            kit.Blob(V(0, 0.92f, 0.36f), V(0.2f, 0.2f, 0.2f), Flat(Hex("#fff36b")), 1, 0, 0, 14);
        }

        /// <summary>Nacelle du manège : une coque ouverte, sa banquette et sa barre.</summary>
        public static void Car(MeshKit kit, int colour)
        {
            Color main = Cars[colour % Cars.Length], dark = main * 0.72f;
            dark.a = 1;
            kit.Push(Matrix4x4.Scale(V(0.92f, 1, 1.08f)));
            kit.Lathe(new[] { new Vector2(0, 0.36f), new Vector2(0.72f, 0.36f), new Vector2(0.98f, 0.62f), new Vector2(1.06f, 1.0f), new Vector2(1.04f, 1.34f), new Vector2(0.96f, 1.42f), new Vector2(0.86f, 1.34f), new Vector2(0.8f, 0.9f), new Vector2(0, 0.84f) },
                (u, v, p) => p.y > 1.3f ? Cream : new Vector2(p.x, p.z).magnitude < 0.93f && p.y > 0.7f ? Ink : p.y > 0.86f && p.y < 1.04f ? Bright : Color.Lerp(dark, main, Mathf.InverseLerp(0.4f, 1, p.y)), 44, 0, 0, 40);
            kit.Pop();
            Box(kit, V(0, 1.32f, -0.78f), V(0.68f, 0.42f, 0.13f), main, 0.4f, 16);
            kit.Tube(new[] { V(-0.86f, 1.28f, 0.3f), V(-0.5f, 1.5f, 0.42f), V(0.5f, 1.5f, 0.42f), V(0.86f, 1.28f, 0.3f) }, t => 0.06f, Flat(Bright), 8, 20);
            Box(kit, V(0, 0.55f, 1.22f), V(0.1f, 0.08f, 0.4f), Ink, 0.4f, 10);
        }

        public static void CarWheel(MeshKit kit)
        {
            kit.Push(Vector3.zero, Quaternion.Euler(0, 0, 90));
            kit.Lathe(new[] { new Vector2(0, -0.13f), new Vector2(0.3f, -0.13f), new Vector2(0.38f, -0.06f), new Vector2(0.38f, 0.06f), new Vector2(0.3f, 0.13f), new Vector2(0, 0.13f) },
                (u, v, p) => p.x * p.x + p.z * p.z < 0.045f ? Bright : Mathf.Repeat(u * 5, 1) < 0.3f ? Cream : Ink, 30, 0, 0, 14);
            kit.Pop();
        }

        /// <summary>Passager du manège, les bras en l'air.</summary>
        public static void Rider(MeshKit kit)
        {
            kit.Blob(V(0, 0.32f, 0), V(0.44f, 0.48f, 0.4f), MeshKit.Rise(Rose, FurLight, 0, 0.7f), 1, 0, 0, 22);
            Eyes(kit, 0.44f, 0.36f);
            for (int s = -1; s <= 1; s += 2)
                kit.Tube(new[] { V(s * 0.36f, 0.4f, 0), V(s * 0.62f, 0.75f, 0.05f), V(s * 0.56f, 1.12f, 0.08f) }, t => Mathf.Lerp(0.1f, 0.12f, t), Flat(Rose), 8, 12);
        }
    }
}
