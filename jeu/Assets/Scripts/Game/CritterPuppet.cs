using Coop.Sim;
using UnityEngine;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>Petite bête ronde qui trottine, mord, chaparde, crache ou éclate.</summary>
    public sealed class CritterPuppet : BeastPuppet
    {
        /// <summary>Carapace et rayures des trois premières espèces de <see cref="CritterKind"/>.</summary>
        private static readonly Color[][] Shells = { new[] { Hex("#ff8a2a"), Hex("#ffd05a") }, new[] { Hex("#12b5c9"), Hex("#c9f53a") }, new[] { Hex("#7a3fe0"), Hex("#ff5fa8") } };
        private static readonly Color[] Feet = { Hex("#d96f18"), Hex("#0f94a5"), Hex("#6433b8"), Hex("#4a26ab"), Hex("#6fbf1f"), Hex("#ffd23a"), Hex("#2a49c8"), Hex("#ffd23a"), Hex("#ffd23a") };
        private const float BaseRadius = 0.55f, BigGrowth = 1.15f, HopTime = 0.75f, HopHeight = 2.3f, Hover = 0.85f;
        private static Mesh coilMesh;
        private static readonly Mesh[] bodies = new Mesh[9], legMeshes = new Mesh[9];
        private readonly Transform shell;
        private readonly Transform[] legs = new Transform[4];
        private readonly Transform coil;
        private readonly bool walks;
        private readonly float size, pace;
        private readonly float phaseShift = Random.value * 10;
        private float rise, phase;

        public CritterPuppet(Critter critter, Library look, Transform parent) : base("Bête", critter, look, parent)
        {
            int kind = (int)critter.Kind;
            if (bodies[kind] == null) Shape(kind);
            size = (float)critter.R / BaseRadius * (critter.Kind == CritterKind.Big ? BigGrowth : 1);
            pace = critter.Kind == CritterKind.Big ? 9 : critter.Kind == CritterKind.Runner ? 24 : 17;
            shell = Piece("Corps", bodies[kind], Vector3.zero);
            walks = critter.Kind != CritterKind.Lantern && critter.Kind != CritterKind.Hopper;
            if (critter.Kind == CritterKind.Hopper) coil = Piece("Ressort", Bake(ref coilMesh, "Ressort", Beasts.Coil), Vector3.zero);
            for (int i = 0; i < 4 && walks; i++) legs[i] = Piece("Patte", legMeshes[kind], new Vector3(i % 2 == 0 ? -0.42f : 0.42f, 0.36f, i < 2 ? 0.32f : -0.32f));
        }

        /// <summary>Nombre d'espèces de petites bêtes.</summary>
        public static int Kinds => bodies.Length;

        /// <summary>Calcule d'avance la forme d'une espèce, pour que sa première apparition ne coûte rien en jeu.</summary>
        public static void Warm(int kind)
        {
            if (bodies[kind] == null) Shape(kind);
        }

        private static void Shape(int kind)
        {
            var kit = new MeshKit();
            switch ((CritterKind)kind)
            {
                case CritterKind.Thief: Beasts.Thief(kit); break;
                case CritterKind.Spitter: Beasts.Spitter(kit); break;
                case CritterKind.Popper: Beasts.Popper(kit); break;
                case CritterKind.Shield: Beasts.Shield(kit); break;
                case CritterKind.Lantern: Beasts.Lantern(kit); break;
                case CritterKind.Hopper: Beasts.Hopper(kit); break;
                default: Props.CritterBody(kit, Shells[kind][0], Shells[kind][1]); break;
            }
            bodies[kind] = kit.Build("Bête");
            kit = new MeshKit();
            Props.CritterLeg(kit, Feet[kind]);
            legMeshes[kind] = kit.Build("Patte");
        }

        protected override void Move(float dt)
        {
            rise = Mathf.Min(1, rise + dt * 3);
            if (Critter.Kind == CritterKind.Lantern) { Float(); return; }
            if (Critter.Kind == CritterKind.Hopper) { Bound(dt); return; }
            if (Critter.Walking) phase += dt * pace;
            float hop = Critter.Walking ? Mathf.Abs(Mathf.Sin(phase)) * 0.14f : 0, bite = Mathf.Clamp01((float)(Critter.Bite / Critter.BiteWindup));
            Root.SetLocalPositionAndRotation(At(Critter, (1 - rise) * -1.2f), Facing(Critter.Angle));
            Root.localScale = Vector3.one * size;
            shell.localPosition = new Vector3(0, hop, -0.25f * bite);
            shell.localRotation = Quaternion.Euler(-22 * bite, 0, Critter.Walking ? Mathf.Sin(phase) * 6 : 0);
            float swell = Critter.Kind == CritterKind.Popper ? bite * (0.35f + 0.1f * Mathf.Sin(Time.time * 40)) : 0;
            shell.localScale = new Vector3(1 + Glow * 0.2f + swell, 1 - Glow * 0.2f + swell, 1 + Glow * 0.2f + swell);
            for (int i = 0; i < 4; i++) legs[i].localRotation = Quaternion.Euler(Critter.Walking ? Mathf.Sin(phase + (i == 0 || i == 3 ? 0 : Mathf.PI)) * 38 : 0, 0, i % 2 == 0 ? -14 : 14);
        }

        /// <summary>Le lampion flotte, et enfle tant qu'il soigne.</summary>
        private void Float()
        {
            float now = Time.time + phaseShift, mend = Critter.Bite > 0 ? 1 : 0, beat = 1 + 0.12f * mend * Mathf.Sin(now * 9) + Glow * 0.2f;
            Root.SetLocalPositionAndRotation(At(Critter, (1 - rise) * -1.8f), Facing(Critter.Angle));
            Root.localScale = Vector3.one * size;
            shell.localPosition = new Vector3(0, Hover + Mathf.Sin(now * 2.4f) * 0.14f, 0);
            shell.localRotation = Quaternion.Euler(Critter.Walking ? 12 : 0, Mathf.Sin(now * 1.3f) * 12, Mathf.Sin(now * 1.9f) * 9);
            shell.localScale = Vector3.one * beat;
        }

        /// <summary>La Sauteuse avance par petits bonds, et s'envole pour écraser.</summary>
        private void Bound(float dt)
        {
            bool leaps = Critter.Bite > 0;
            if (Critter.Walking || leaps) phase += dt * 9;
            float k = leaps ? 1 - Mathf.Clamp01((float)Critter.Bite / HopTime) : 0;
            float high = leaps ? 4 * HopHeight * k * (1 - k) : Critter.Walking ? Mathf.Abs(Mathf.Sin(phase)) * 0.45f : 0;
            float squash = leaps ? Mathf.Lerp(1.35f, 0.75f, k) : Critter.Walking ? 0.7f + 0.55f * Mathf.Abs(Mathf.Sin(phase)) : 1 + 0.06f * Mathf.Sin(Time.time * 4 + phaseShift);
            Root.SetLocalPositionAndRotation(At(Critter, (1 - rise) * -1.6f + high), Facing(Critter.Angle));
            Root.localScale = Vector3.one * size;
            coil.localScale = new Vector3(1, squash, 1);
            shell.localPosition = new Vector3(0, 0.56f * (squash - 1), 0);
            shell.localRotation = Quaternion.Euler(leaps ? Mathf.Lerp(-22, 24, k) : 0, 0, Mathf.Sin(phase) * 5);
            shell.localScale = new Vector3(1 + Glow * 0.2f, 1 - Glow * 0.2f, 1 + Glow * 0.2f);
        }
    }
}
