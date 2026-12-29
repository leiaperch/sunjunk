using UnityEngine;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>Formes des monstres de la fête foraine.</summary>
    public static partial class Beasts
    {
        private static readonly Color Violet = Hex("#7b35f0"), VioletLight = Hex("#b57bff"), Lilac = Hex("#ffd0f0"), Hot = Hex("#ff3f97"), Lime = Hex("#c9f53a"), Sky = Hex("#35c3ff");
        private static readonly Color Indigo = Hex("#3f4fe8"), IndigoLight = Hex("#7f9bff"), Chrome = Hex("#e4e9ff"), ChromeDark = Hex("#9aa4ea");
        /// <summary>Longueur des deux tronçons d'un bras de la Pieuvre.</summary>
        public const float ArmUpper = 2.9f, ArmLower = 3.1f;

        private static bool Stripe2(float u, int count) => Mathf.Repeat(u * count, 1) < 0.5f;

        /// <summary>Socle de manège : plateau rayé et couronne d'ampoules.</summary>
        public static void OctopusBase(MeshKit kit)
        {
            kit.Lathe(new[] { V2(2.05f, -0.05f), V2(2.1f, 0.2f), V2(1.95f, 0.42f), V2(1.5f, 0.55f), V2(1.2f, 0.95f), V2(1.05f, 1.2f) },
                (u, v, p) => p.y < 0.24f ? Yellow : p.y < 0.5f ? (Stripe2(u, 12) ? Hot : Cream) : Violet, 48, 0, 0, 18);
            for (int i = 0; i < 12; i++)
                kit.Blob(Direction(i * Mathf.PI / 6) * 2.06f + V(0, 0.27f, 0), Vector3.one * 0.13f, Flat(i % 2 == 0 ? Hex("#fff36b") : Sky), 1, 0, 0, 10);
        }

        /// <summary>Tête ronde aux joues roses, sous un chapiteau rayé.</summary>
        public static void OctopusHead(MeshKit kit)
        {
            kit.Blob(V(0, 1.15f, 0), V(1.42f, 1.35f, 1.36f), MeshKit.Rise(Violet, VioletLight, 0.2f, 2.3f), 0.95f, 0.015f, 3, 40);
            for (int s = -1; s <= 1; s += 2)
            {
                Eye(kit, V(s * 0.52f, 1.32f, 1.12f), 0.42f, V(-s * 0.12f, -0.04f, 1));
                kit.Blob(V(s * 0.98f, 0.86f, 0.94f), V(0.25f, 0.16f, 0.12f), Flat(Hex("#ff6fb8")), 1, 0, 0, 14);
                kit.Tube(new[] { V(s * 0.14f, 1.86f, 1.24f), V(s * 0.52f, 1.96f, 1.24f), V(s * 0.92f, 1.8f, 1.06f) }, t => 0.09f, Flat(Ink), 8, 12);
            }
            kit.Blob(V(0, 0.68f, 1.27f), V(0.42f, 0.2f, 0.14f), Flat(Ink), 0.9f, 0, 0, 18);
            kit.Blob(V(0, 0.6f, 1.35f), V(0.26f, 0.09f, 0.09f), Flat(Hot), 1, 0, 0, 12);
            for (int i = 0; i < 5; i++)
                kit.Blob(V(-0.9f + 0.42f * i, 1.72f + 0.16f * (i % 2), -1.02f + 0.1f * Mathf.Abs(i - 2)), Vector3.one * 0.16f, Flat(Lilac), 1, 0, 0, 10);
            kit.Lathe(new[] { V2(1.62f, 2.02f), V2(1.72f, 2.12f), V2(1.66f, 2.24f), V2(1.2f, 2.62f), V2(0.6f, 3.0f), V2(0.14f, 3.45f), V2(0.001f, 3.5f) },
                (u, v, p) => p.y < 2.24f ? Yellow : Stripe2(u, 8) ? Hot : Cream, 48, 0, 0, 24);
            for (int i = 0; i < 16; i++)
                kit.Blob(Direction(i * Mathf.PI / 8) * 1.7f + V(0, 2.04f, 0), V(0.18f, 0.2f, 0.08f), Flat(i % 2 == 0 ? Sky : Yellow), 0.8f, 0, 0, 8);
            kit.Blob(V(0, 3.62f, 0), Vector3.one * 0.2f, Flat(Yellow), 1, 0, 0, 14);
        }

        /// <summary>Tronçon de bras le long de +Z, ventouses dessous et épaule ronde à la base.</summary>
        public static void OctopusArm(MeshKit kit, float length, float from, float to)
        {
            kit.Tube(new[] { Vector3.zero, V(0, 0.12f, length * 0.33f), V(0, 0.1f, length * 0.66f), V(0, 0, length) }, t => Mathf.Lerp(from, to, t),
                (u, v, p) => Mathf.Repeat(p.z * 0.85f, 1) < 0.22f ? VioletLight : Violet, 14, 26);
            kit.Blob(Vector3.zero, Vector3.one * (from * 1.08f), Flat(Violet), 1, 0, 0, 14);
            for (int i = 0; i < 5; i++)
            {
                float t = (i + 0.6f) / 5, r = Mathf.Lerp(from, to, t);
                kit.Blob(V(0, 0.08f - r, length * t), V(r * 0.55f, 0.07f, r * 0.55f), Flat(Lilac), 1, 0, 0, 10);
            }
        }

        /// <summary>Nacelle au bout d'un bras, avec son phare.</summary>
        public static void OctopusCup(MeshKit kit, int colour)
        {
            Color main = Cars[colour % Cars.Length], dark = Color.Lerp(main, Ink, 0.25f);
            kit.Lathe(new[] { V2(0, -0.42f), V2(0.5f, -0.4f), V2(0.78f, -0.12f), V2(0.86f, 0.26f), V2(0.8f, 0.36f), V2(0.7f, 0.26f), V2(0.6f, -0.05f), V2(0, -0.1f) },
                (u, v, p) => p.y > 0.24f ? Cream : new Vector2(p.x, p.z).magnitude < 0.72f && p.y > -0.12f ? Color.Lerp(Cream, main, 0.45f) : Mathf.Abs(p.y - 0.06f) < 0.07f ? Yellow : Color.Lerp(dark, main, Mathf.InverseLerp(-0.4f, 0, p.y)), 30, 0, 0, 26);
            kit.Blob(V(0, 0, 0.84f), Vector3.one * 0.17f, Flat(Hex("#fff36b")), 1, 0, 0, 12);
        }

        /// <summary>Corps de la Taupe, casque de chantier et lunettes compris.</summary>
        public static void MoleBody(MeshKit kit)
        {
            kit.Blob(V(0, 1.05f, 0), V(1.18f, 1.5f, 1.08f), (u, v, p) => p.z > 0.5f && Mathf.Abs(p.x) < 0.68f && p.y < 1.25f ? Belly : Color.Lerp(Indigo, IndigoLight, Mathf.InverseLerp(0.2f, 2.4f, p.y)), 0.95f, 0.02f, 4, 44);
            kit.Blob(V(0, 1.55f, 1.05f), V(0.56f, 0.42f, 0.5f), MeshKit.Rise(Belly, IndigoLight, 1.3f, 1.8f), 1, 0, 0, 24);
            kit.Blob(V(0, 1.7f, 1.55f), V(0.27f, 0.22f, 0.2f), Flat(Hot), 1, 0, 0, 18);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(kit, V(s * 0.12f, 1.17f, 1.36f), V(0.1f, 0.17f, 0.05f), Color.white, 0.4f, 10);
                kit.Push(V(s * 0.44f, 2.02f, 0.84f), Quaternion.Euler(76, s * 14, 0));
                kit.Lathe(new[] { V2(0.36f, -0.12f), V2(0.42f, 0.02f), V2(0.36f, 0.12f), V2(0.29f, 0.1f) }, Flat(Yellow), 24, 0, 0, 10);
                kit.Blob(V(0, 0.02f, 0), V(0.33f, 0.09f, 0.33f), Flat(Sky), 1, 0, 0, 18);
                kit.Blob(V(-0.1f, 0.1f, -0.12f), V(0.09f, 0.03f, 0.12f), Flat(Color.white), 1, 0, 0, 8);
                kit.Pop();
                kit.Tube(new[] { V(s * 0.3f, 1.42f, 1.42f), V(s * 0.85f, 1.5f, 1.35f), V(s * 1.2f, 1.62f, 1.1f) }, t => 0.035f * (1 - 0.7f * t), Flat(Ink), 6, 8);
            }
            kit.Lathe(new[] { V2(1.0f, 2.16f), V2(1.22f, 2.2f), V2(1.2f, 2.28f), V2(1.0f, 2.34f), V2(0.86f, 2.68f), V2(0.5f, 2.95f), V2(0.001f, 3.02f) },
                (u, v, p) => p.y < 2.3f ? Orange : Mathf.Abs(p.x) < 0.16f ? Hot : Yellow, 40, 0, 0, 22);
            kit.Push(V(0, 2.6f, 0.86f), Quaternion.Euler(72, 0, 0));
            kit.Lathe(new[] { V2(0.24f, -0.1f), V2(0.3f, 0.12f), V2(0.22f, 0.16f), V2(0.001f, 0.18f) }, (u, v, p) => p.y > 0.13f ? Hex("#fff9b0") : Ink, 20, 0, 0, 10);
            kit.Pop();
        }

        /// <summary>Bras de la Taupe et sa pelle à trois griffes, le long de +Z.</summary>
        public static void MolePaw(MeshKit kit)
        {
            kit.Tube(new[] { Vector3.zero, V(0, 0.08f, 0.45f), V(0, 0, 0.9f) }, t => Mathf.Lerp(0.3f, 0.26f, t), Flat(Indigo), 12, 12);
            kit.Blob(V(0, 0, 1.15f), V(0.52f, 0.24f, 0.46f), MeshKit.Rise(Hot, Hex("#ff8cc6"), -0.2f, 0.25f), 0.8f, 0, 0, 22);
            for (int i = -1; i <= 1; i++)
                kit.Tube(new[] { V(i * 0.3f, 0.04f, 1.5f), V(i * 0.35f, 0.05f, 1.75f), V(i * 0.36f, -0.08f, 1.98f) }, t => 0.13f * (1 - 0.85f * t), Flat(Belly), 8, 8);
        }

        /// <summary>Trou de tape-taupe : bourrelet de sable et anneau rayé.</summary>
        public static void MoleHole(MeshKit kit)
        {
            Mound(kit, Vector3.zero, 1.65f, 6);
            kit.Patch((u, v) => Props.Torus(u, v, 1.5f, 0.2f) + V(0, 0.34f, 0), (u, v, p) => Stripe2(u, 9) ? Hot : Cream, 54, 10, true);
            kit.Blob(V(0, 0.2f, 0), V(1.36f, 0.08f, 1.36f), Flat(Ink), 1, 0, 0, 30);
        }

        /// <summary>Taupinière qui file, un fanion planté dessus.</summary>
        public static void MoleTrail(MeshKit kit)
        {
            Color low = Hex("#ff7f9e");
            for (int i = 0; i < 4; i++)
                kit.Blob(V(0, 0, 0.35f - i * 0.8f), V(1.15f - 0.2f * i, 0.72f - 0.14f * i, 0.95f - 0.12f * i), MeshKit.Rise(low, Sand, 0, 0.7f), 0.9f, 0.16f, i + 2, 20);
            kit.Tube(new[] { V(0, 0.6f, 0.3f), V(0, 1.2f, 0.28f), V(0, 1.75f, 0.22f) }, t => 0.045f, Flat(Cream), 6, 6);
            Props.Pennant(kit, V(0, 1.55f, 0.2f), -0.9f, Yellow);
        }

        /// <summary>Bouclière : trottine derrière un enjoliveur chromé.</summary>
        public static void Shield(MeshKit kit)
        {
            Props.CritterBody(kit, Hex("#3f6bff"), Lime);
            kit.Push(V(0, 0.42f, 0.92f), Quaternion.Euler(82, 0, 0));
            kit.Lathe(new[] { V2(0.68f, -0.06f), V2(0.72f, 0), V2(0.66f, 0.07f), V2(0.5f, 0.05f), V2(0.24f, 0.12f), V2(0.16f, 0.2f), V2(0.001f, 0.23f) },
                (u, v, p) =>
                {
                    float r = new Vector2(p.x, p.z).magnitude;
                    return r < 0.21f ? Hot : r < 0.27f ? Yellow : r > 0.6f ? Chrome : Mathf.Repeat(u * 7, 1) < 0.36f ? ChromeDark : Chrome;
                }, 42, 0, 0, 18);
            kit.Blob(V(0, -0.06f, 0), V(0.66f, 0.05f, 0.66f), Flat(ChromeDark), 1, 0, 0, 20);
            kit.Pop();
        }

        /// <summary>Lampion : lanterne de papier plissée, son pompon et ses yeux doux.</summary>
        public static void Lantern(MeshKit kit)
        {
            kit.Lathe(new[] { V2(0.2f, 0.3f), V2(0.44f, 0.4f), V2(0.6f, 0.66f), V2(0.62f, 0.9f), V2(0.46f, 1.18f), V2(0.22f, 1.28f) },
                (u, v, p) => Mathf.Repeat(p.y * 7, 1) < 0.18f ? Yellow : Color.Lerp(Hex("#ff3f6f"), Hex("#ff9a3c"), Mathf.InverseLerp(0.35f, 1.2f, p.y)), 28, 0, 0, 34);
            for (int s = -1; s <= 1; s += 2) kit.Lathe(new[] { V2(0.001f, 0.79f + s * 0.56f), V2(0.27f, 0.79f + s * 0.55f), V2(0.27f, 0.79f + s * 0.46f), V2(0.001f, 0.79f + s * 0.45f) }, Flat(Violet), 20);
            kit.Tube(new[] { V(0, 0.25f, 0), V(0, 0.05f, 0), V(0.03f, -0.18f, 0) }, t => 0.05f + 0.09f * t, Flat(Yellow), 8, 8);
            kit.Patch((u, v) => Quaternion.Euler(90, 0, 0) * Props.Torus(u, v, 0.15f, 0.035f) + V(0, 1.48f, 0), Flat(Yellow), 18, 6, true);
            Eyes(kit, 0.86f, 0.52f);
            for (int s = -1; s <= 1; s += 2) kit.Blob(V(s * 0.38f, 0.66f, 0.45f), V(0.09f, 0.05f, 0.05f), Flat(Hex("#ffd0e0")), 1, 0, 0, 8);
        }

        /// <summary>Sauteuse : boule à casquette, posée sur un ressort à part.</summary>
        public static void Hopper(MeshKit kit)
        {
            kit.Blob(V(0, 1.02f, 0), V(0.54f, 0.5f, 0.54f), (u, v, p) => p.y < 0.88f ? Cream : Mathf.Repeat(u * 6, 1) < 0.5f ? Hex("#19d6b0") : Hex("#8bf0c8"), 1, 0, 0, 30);
            Eyes(kit, 1.12f, 0.45f);
            kit.Blob(V(0, 1.42f, -0.02f), V(0.4f, 0.2f, 0.4f), Flat(Hot), 1, 0, 0, 20);
            kit.Blob(V(0, 1.38f, 0.4f), V(0.3f, 0.04f, 0.26f), Flat(Yellow), 0.8f, 0, 0, 14);
            kit.Blob(V(0, 0.86f, 0.5f), V(0.15f, 0.08f, 0.06f), Flat(Ink), 1, 0, 0, 10);
        }

        /// <summary>Ressort de la Sauteuse, haut de 0,6.</summary>
        public static void Coil(MeshKit kit)
        {
            var path = new Vector3[29];
            for (int i = 0; i < path.Length; i++)
            {
                float a = i * Mathf.PI * 2 / 8;
                path[i] = V(Mathf.Cos(a) * 0.27f, 0.06f + 0.5f * i / (path.Length - 1), Mathf.Sin(a) * 0.27f);
            }
            kit.Tube(path, t => 0.055f, Flat(Yellow), 7, 84);
            kit.Blob(V(0, 0.05f, 0), V(0.36f, 0.06f, 0.36f), Flat(Violet), 0.8f, 0, 0, 18);
        }
    }
}
