using Coop.Sim;
using UnityEngine;
using static Coop.Game.Space3;

namespace Coop.Game
{
    public static partial class Beasts
    {
        private const int NestRings = 4, NestSides = 32;
        private static readonly Color[] NestTints = { Hex("#7a3fe0"), Hex("#ff5fa8"), Hex("#12b5c9"), Hex("#ff8a2a") };

        /// <summary>Panier du nid : quatre boudins tressés sur un bourrelet de sable.</summary>
        public static void NestBasket(MeshKit kit)
        {
            Mound(kit, Vector3.zero, 1.45f, 5);
            kit.Blob(V(0, 0.55f, 0), V(1.12f, 0.35f, 1.12f), Flat(Ink), 1, 0, 0, 22);
            for (int ring = 0; ring < NestRings; ring++)
            {
                var path = new Vector3[NestSides + 1];
                float r = 1.12f + 0.11f * ring, y = 0.24f + 0.25f * ring;
                for (int i = 0; i <= NestSides; i++)
                {
                    float a = i * Mathf.PI * 2 / NestSides, wave = Mathf.Sin(a * 8 + ring * Mathf.PI);
                    path[i] = V(Mathf.Cos(a) * (r + 0.07f * wave), y + 0.05f * wave, Mathf.Sin(a) * (r + 0.07f * wave));
                }
                Color tint = NestTints[ring];
                kit.Tube(path, t => 0.19f, (u, v, p) => Color.Lerp(tint, Color.white, Mathf.Clamp01(Mathf.Sin(Mathf.Atan2(p.z, p.x) * 16) - 0.72f) * 1.6f), 9, 96);
            }
        }

        /// <summary>Œufs rayés qui dépassent du panier.</summary>
        public static void NestEggs(MeshKit kit)
        {
            Egg(kit, V(0.42f, 1.02f, 0.2f), 0.44f, Yellow, Hex("#ff5470"));
            Egg(kit, V(-0.4f, 1.08f, 0.28f), 0.48f, Cream, Hex("#12b5c9"));
            Egg(kit, V(0, 1, -0.45f), 0.46f, Hex("#c9f53a"), Hex("#7a3fe0"));
        }

        private static void Egg(MeshKit kit, Vector3 at, float r, Color shell, Color stripe) =>
            kit.Blob(at, V(r, r * 1.3f, r), (u, v, p) => Mathf.Sin(p.y * 15 + Mathf.Sin(p.x * 9) * 0.8f) > 0.45f ? stripe : shell, 1, 0, 0, 24);
    }

    /// <summary>Nid affiché : il gonfle, ses œufs remuent, et il s'affaisse avec les coups.</summary>
    public sealed class NestPuppet : BeastPuppet
    {
        private const float Sag = 0.28f;
        private static Mesh basketMesh, eggMesh;
        private readonly Transform basket, eggs;
        private readonly float shift = Random.value * 10;
        private float rise;

        public NestPuppet(Critter nest, Library look, Transform parent) : base("Nid", nest, look, parent)
        {
            basket = Piece("Panier", Bake(ref basketMesh, "Panier", Beasts.NestBasket), Vector3.zero);
            eggs = Piece("Œufs", Bake(ref eggMesh, "Œufs", Beasts.NestEggs), Vector3.zero);
        }

        protected override void Move(float dt)
        {
            rise = Mathf.Min(1, rise + dt * 2);
            float now = Time.time + shift, worn = 1 - (float)Critter.Life, breath = Mathf.Sin(now * (2.4f + worn * 3)) * (0.025f + worn * 0.03f);
            Root.SetLocalPositionAndRotation(At(Critter, (rise - 1) * 1.6f), Quaternion.Euler(0, shift * 36, 0));
            basket.localScale = new Vector3(1 + breath + worn * 0.06f, 1 - breath - worn * Sag, 1 + breath + worn * 0.06f);
            eggs.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(now * 3.1f)) * 0.07f - worn * Sag, 0);
            eggs.localRotation = Quaternion.Euler(Mathf.Sin(now * 5.3f) * (3 + worn * 5), 0, Mathf.Sin(now * 4.1f) * (3 + worn * 5));
        }
    }
}
