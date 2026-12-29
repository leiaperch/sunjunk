using UnityEngine;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>Décor de la fête foraine : chapiteaux, stands, guirlandes et grande roue.</summary>
    public static partial class Props
    {
        public const int Cabins = 12;
        public const float WheelRadius = 7.5f, WheelAxle = 8.6f;
        private const float Lit = 1.7f;
        private static readonly Color[] Neon = { Hex("#ff4fa3"), Hex("#ffd84a"), Hex("#35e0ff"), Hex("#8dff5a"), Hex("#b57bff") };

        private static Color Glowing(Color c) => new Color(c.r * Lit, c.g * Lit, c.b * Lit, 1);

        private static bool Half(float u, int count) => Mathf.Repeat(u * count, 1) < 0.5f;

        /// <summary>Chapiteau rayé à deux pentes, porte ouverte vers +Z.</summary>
        public static void BigTop(MeshKit kit, int seed)
        {
            Color main = Paints[seed % Paints.Length], light = Cream;
            kit.Lathe(new[] { new Vector2(2.7f, -0.4f), new Vector2(2.75f, 2.1f) }, (u, v, p) => p.z > 2.1f && Mathf.Abs(p.x) < 1.0f && p.y < 1.8f ? Night : Half(u, 10) ? main : light, 60, 0, 0, 20);
            kit.Lathe(new[] { new Vector2(3.05f, 1.95f), new Vector2(3.15f, 2.12f), new Vector2(2.2f, 2.75f), new Vector2(1.0f, 3.7f), new Vector2(0.2f, 5.1f), new Vector2(0.001f, 5.2f) }, (u, v, p) => p.y < 2.14f ? Yellow : Half(u, 10) ? main : light, 60, 0, 0, 26);
            for (int i = 0; i < 20; i++)
                kit.Blob(Direction(i * Mathf.PI / 10) * 3.12f + Vector3.up * 1.95f, new Vector3(0.16f, 0.16f, 0.16f), MeshKit.Flat(Glowing(Neon[i % Neon.Length])), 1, 0, 0, 8);
            kit.Tube(new[] { new Vector3(0, 5, 0), new Vector3(0, 5.6f, 0), new Vector3(0, 6.3f, 0) }, t => 0.05f, MeshKit.Flat(Cream), 6, 4);
            Pennant(kit, new Vector3(0, 6.05f, 0), 1.4f, Paints[(seed + 2) % Paints.Length]);
        }

        /// <summary>Stand de tir, comptoir vers +Z, lots accrochés au fond.</summary>
        public static void Booth(MeshKit kit, int seed)
        {
            Color main = Paints[(seed + 1) % Paints.Length], other = Paints[(seed + 3) % Paints.Length];
            kit.Blob(new Vector3(0, 0.55f, 0.95f), new Vector3(1.8f, 0.6f, 0.28f), (u, v, p) => p.y > 1.02f ? Cream : Half(p.x * 0.5f, 3) ? main : Cream, 0.2f, 0, 0, 34);
            kit.Blob(new Vector3(0, 1.4f, -1), new Vector3(1.8f, 1.5f, 0.12f), MeshKit.Flat(other), 0.15f, 0, 0, 14);
            for (int s = -1; s <= 1; s += 2)
                for (int k = -1; k <= 1; k += 2)
                    kit.Tube(new[] { new Vector3(s * 1.7f, -0.2f, k), new Vector3(s * 1.7f, 1.4f, k), new Vector3(s * 1.7f, 2.8f, k) }, t => 0.08f, MeshKit.Flat(Cream), 7, 4);
            kit.Push(new Vector3(0, 2.95f, 0.15f), Quaternion.Euler(14, 0, 0));
            kit.Blob(Vector3.zero, new Vector3(2.15f, 0.13f, 1.7f), (u, v, p) => Half(p.x * 0.5f + 0.25f, 3) ? main : Cream, 0.2f, 0, 0, 40);
            for (int i = 0; i < 9; i++) kit.Blob(new Vector3(-2 + i * 0.5f, -0.1f, 1.72f), Vector3.one * 0.12f, MeshKit.Flat(Glowing(Neon[i % Neon.Length])), 1, 0, 0, 8);
            kit.Pop();
            for (int i = 0; i < 6; i++)
                kit.Blob(new Vector3(-1.2f + (i % 3) * 1.2f, 1.45f + (i / 3) * 0.7f, -0.7f), Vector3.one * 0.27f, MeshKit.Flat(Neon[(i + seed) % Neon.Length]), 0.9f, 0.1f, i, 12);
        }

        /// <summary>Podium de cirque à trois étages, coiffé d'un ballon étoilé.</summary>
        public static void Podium(MeshKit kit, float radius, int seed)
        {
            float y = -0.15f;
            for (int k = 0; k < 3; k++)
            {
                float r = radius * (1.04f - 0.24f * k), h = radius * (0.5f - 0.06f * k), floor = y;
                Color main = Paints[(seed + k * 2) % Paints.Length];
                int panels = 7 - k;
                kit.Lathe(new[] { new Vector2(r * 1.03f, y), new Vector2(r * 0.95f, y + h * 0.8f), new Vector2(r * 1.02f, y + h * 0.84f), new Vector2(r * 1.02f, y + h), new Vector2(0.001f, y + h + 0.01f) },
                    (u, v, p) => p.y > floor + h * 0.99f ? Color.Lerp(main, Cream, 0.55f) : p.y > floor + h * 0.8f ? Yellow : Half(u, panels) ? main : Cream, 56, 0, 0, 24);
                for (int i = 0; i < panels * 2; i++)
                    kit.Blob(Direction(i * Mathf.PI / panels) * (r * 1.03f) + Vector3.up * (y + h * 0.92f), Vector3.one * 0.12f, MeshKit.Flat(Glowing(Neon[(i + seed) % Neon.Length])), 1, 0, 0, 8);
                y += h;
            }
            float ball = radius * 0.42f;
            Color skin = Paints[(seed + 3) % Paints.Length];
            kit.Push(new Vector3(0, y + ball * 0.95f, 0), Quaternion.Euler(24, seed * 50, 16));
            kit.Blob(Vector3.zero, Vector3.one * ball, (u, v, p) => Mathf.Abs(p.y) < ball * 0.22f ? Yellow : Half(Mathf.Atan2(p.z, p.x) / (Mathf.PI * 2) + 1, 4) ? skin : Cream, 1, 0, 0, 30);
            kit.Pop();
        }

        /// <summary>Guirlande d'ampoules entre deux mâts.</summary>
        public static void Garland(MeshKit kit, Vector3 from, Vector3 to, int seed)
        {
            const float mast = 4.6f, sag = 1.1f;
            Vector3 a = from + Vector3.up * mast, b = to + Vector3.up * mast;
            foreach (Vector3 foot in new[] { from, to })
                kit.Tube(new[] { foot - Vector3.up * 0.4f, foot + Vector3.up * mast * 0.5f, foot + Vector3.up * (mast + 0.2f) }, t => 0.09f, (u, v, p) => Mathf.Repeat(p.y * 0.8f, 1) < 0.5f ? Pink : Cream, 8, 16);
            Vector3 At01(float t) => Vector3.Lerp(a, b, t) + Vector3.down * (4 * sag * t * (1 - t));
            kit.Tube(new[] { At01(0), At01(0.25f), At01(0.5f), At01(0.75f), At01(1) }, t => 0.035f, MeshKit.Flat(Night), 5, 16);
            int bulbs = Mathf.RoundToInt(Vector3.Distance(a, b) / 0.95f);
            for (int i = 1; i < bulbs; i++) kit.Blob(At01((float)i / bulbs) + Vector3.down * 0.17f, new Vector3(0.15f, 0.2f, 0.15f), MeshKit.Flat(Glowing(Neon[(i + seed) % Neon.Length])), 1, 0, 0, 8);
        }

        /// <summary>Pieds de la grande roue.</summary>
        public static void WheelStand(MeshKit kit)
        {
            for (int k = -1; k <= 1; k += 2)
                for (int s = -1; s <= 1; s += 2)
                    kit.Tube(new[] { new Vector3(s * 4.2f, -1, k * 1.5f), new Vector3(s * 2.1f, 4, k * 1.25f), new Vector3(0, WheelAxle, k * 1.1f) }, t => 0.26f - 0.08f * t, (u, v, p) => Mathf.Repeat(p.y * 0.5f, 1) < 0.5f ? Pink : Cream, 9, 26);
            kit.Blob(new Vector3(0, WheelAxle, 0), new Vector3(0.7f, 0.7f, 1.35f), MeshKit.Flat(Yellow), 0.7f, 0, 0, 18);
        }

        /// <summary>Jantes, rayons et ampoules de la grande roue, autour de l'axe Z.</summary>
        public static void WheelRim(MeshKit kit)
        {
            for (int k = -1; k <= 1; k += 2)
            {
                float side = k * 0.75f;
                kit.Push(new Vector3(0, 0, side), Quaternion.Euler(90, 0, 0));
                kit.Patch((u, v) => Torus(u, v, WheelRadius, 0.16f), (u, v, p) => Half(u, 24) ? Hex("#35c3ff") : Hex("#8a3df0"), 72, 7, true);
                kit.Patch((u, v) => Torus(u, v, WheelRadius * 0.55f, 0.1f), MeshKit.Flat(Yellow), 48, 6, true);
                kit.Pop();
                for (int i = 0; i < Cabins; i++)
                {
                    float a = i * Mathf.PI * 2 / Cabins;
                    var way = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                    kit.Tube(new[] { Vector3.forward * side, way * (WheelRadius * 0.5f) + Vector3.forward * side, way * WheelRadius + Vector3.forward * side }, t => 0.07f, MeshKit.Flat(Cream), 5, 3);
                    if (k < 0) continue;
                    for (int b = 1; b <= 5; b++) kit.Blob(way * (WheelRadius * b / 5) + Vector3.forward * (side + 0.18f), Vector3.one * 0.17f, MeshKit.Flat(Glowing(Neon[(b + i) % Neon.Length])), 1, 0, 0, 8);
                }
            }
        }

        /// <summary>Cabines de la grande roue, à leur place pour ce tour de roue.</summary>
        public static void Cabin(MeshKit kit, int colour)
        {
            Color main = Paints[colour % Paints.Length];
            kit.Lathe(new[] { new Vector2(0, -1.75f), new Vector2(0.62f, -1.7f), new Vector2(0.82f, -1.2f), new Vector2(0.8f, -0.95f), new Vector2(0.001f, -0.92f) }, (u, v, p) => p.y > -1.02f ? Night : main, 18, 0, 0, 10);
            for (int s = -1; s <= 1; s += 2) kit.Tube(new[] { new Vector3(s * 0.7f, -1, 0), new Vector3(s * 0.6f, -0.5f, 0), new Vector3(0, 0, 0) }, t => 0.05f, MeshKit.Flat(Cream), 5, 5);
            kit.Lathe(new[] { new Vector2(0.95f, -0.42f), new Vector2(0.5f, -0.15f), new Vector2(0.001f, -0.02f) }, (u, v, p) => Half(u, 5) ? main : Cream, 18, 0, 0, 6);
        }
    }

    /// <summary>Grande roue qui tourne au loin.</summary>
    public sealed class BigWheel
    {
        private const float Turn = 9, Swing = 6;
        private static Mesh stand, rim;
        private static readonly Mesh[] shapes = new Mesh[3];
        private readonly Transform wheel;
        private readonly Transform[] cabins = new Transform[Props.Cabins];
        private readonly float shift;

        public BigWheel(Vector3 at, float yaw, float size, Library look, Transform parent)
        {
            shift = at.x;
            Transform root = new GameObject("Grande roue").transform;
            root.SetParent(parent, false);
            root.SetLocalPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            root.localScale = Vector3.one * size;
            World.Solid("Pieds", Shape(ref stand, Props.WheelStand), look.paint, root, false);
            wheel = World.Solid("Jante", Shape(ref rim, Props.WheelRim), look.paint, root, false).transform;
            wheel.localPosition = Vector3.up * Props.WheelAxle;
            for (int i = 0; i < cabins.Length; i++)
            {
                int colour = i % shapes.Length;
                cabins[i] = World.Solid("Cabine", Shape(ref shapes[colour], k => Props.Cabin(k, colour * 2)), look.paint, root, false).transform;
            }
        }

        private static Mesh Shape(ref Mesh kept, System.Action<MeshKit> shape)
        {
            if (kept != null) return kept;
            var kit = new MeshKit();
            shape(kit);
            return kept = kit.Build("Grande roue");
        }

        public void Tick(float time)
        {
            float turn = time * Turn + shift;
            wheel.localRotation = Quaternion.Euler(0, 0, turn);
            for (int i = 0; i < cabins.Length; i++)
            {
                float a = (turn + i * 360f / cabins.Length) * Mathf.Deg2Rad;
                cabins[i].localPosition = new Vector3(Mathf.Cos(a) * Props.WheelRadius, Props.WheelAxle + Mathf.Sin(a) * Props.WheelRadius, 0);
                cabins[i].localRotation = Quaternion.Euler(0, 0, Swing * Mathf.Sin(time * 1.3f + i));
            }
        }
    }
}
