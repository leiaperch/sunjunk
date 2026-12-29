using System;
using System.Collections.Generic;
using Coop.Sim;
using UnityEngine;
using static Coop.Game.Space3;
using Object = UnityEngine.Object;

namespace Coop.Game
{
    /// <summary>Bête affichée : suit une <see cref="Critter"/> et clignote quand elle est touchée.</summary>
    public abstract class BeastPuppet
    {
        private const string Veil = "COOP_FADE";
        private const float Sheer = 0.38f, VeilRate = 9, Solid = 0.99f, Bulk = 0.7f, Snug = 0.85f, HeroHeight = 1.2f;
        private static readonly int FlashId = Shader.PropertyToID("_Flash"), FadeId = Shader.PropertyToID("_Fade");
        public readonly Critter Critter;
        protected readonly Transform Root;
        protected readonly Material Look;
        private readonly List<(Transform At, Bounds Box)> masses = new List<(Transform, Bounds)>();
        private const float FlinchRate = 26, FlinchDamping = 0.35f, FlinchSpeed = 620;
        private Spring flinch;
        private double hp;
        private float presence = 1;

        protected BeastPuppet(string name, Critter critter, Library look, Transform parent)
        {
            Critter = critter;
            hp = critter.Hp;
            Look = new Material(look.paint);
            Root = new GameObject(name).transform;
            Root.SetParent(parent, false);
        }

        /// <summary>Force de l'éclat blanc, de 0 à 1.</summary>
        protected float Glow { get; private set; }

        public static BeastPuppet Of(Critter critter, Library look, Transform parent) => critter switch
        {
            Crab crab => new CrabPuppet(crab, look, parent),
            Ostrich ostrich => new OstrichPuppet(ostrich, look, parent),
            OstrichHead head => new HeadPuppet(head, look, parent),
            Cat cat => new CatPuppet(cat, look, parent),
            Caterpillar train => new TrainPuppet(train, look, parent),
            Octopus octopus => new OctopusPuppet(octopus, look, parent),
            Mole mole => new MolePuppet(mole, look, parent),
            Wagon wagon => new WagonPuppet(wagon, look, parent),
            Nest nest => new NestPuppet(nest, look, parent),
            _ => new CritterPuppet(critter, look, parent),
        };

        /// <summary>Trame la bête quand elle passe entre la caméra et le champion du joueur.</summary>
        public void Reveal(Vector3 eye, Hero hero, float dt)
        {
            if (masses.Count == 0) return;
            bool hides = hero != null && Hides(eye, Space3.At(hero.X, HeroHeight, hero.Z));
            float next = Mathf.Lerp(presence, hides ? Sheer : 1, 1 - Mathf.Exp(-VeilRate * dt));
            if (next > Solid) next = 1;
            if (next == presence) return;
            if (next < 1 != presence < 1)
            {
                if (next < 1) Look.EnableKeyword(Veil);
                else Look.DisableKeyword(Veil);
            }
            presence = next;
            Look.SetFloat(FadeId, presence);
        }

        public void Tick(float dt)
        {
            if (Critter.Hp < hp)
            {
                Glow = Critter is Boss ? 0.45f : 0.8f;
                flinch.Speed = Critter is Boss ? -FlinchSpeed * 0.12f : -FlinchSpeed;
            }
            hp = Critter.Hp;
            Glow = Mathf.Max(0, Glow - dt * 5);
            Look.SetColor(FlashId, new Color(1, 1, 1, Glow));
            Move(dt);
            Root.localRotation *= Quaternion.Euler(flinch.Tick(0, FlinchRate, FlinchDamping, dt), 0, 0);
        }

        /// <summary>Vrai si l'une des grosses pièces coupe la ligne de l'œil au point visé.</summary>
        private bool Hides(Vector3 eye, Vector3 target)
        {
            foreach ((Transform at, Bounds box) in masses)
            {
                Vector3 from = at.InverseTransformPoint(eye), way = at.InverseTransformPoint(target) - from;
                if (box.IntersectRay(new Ray(from, way), out float distance) && distance < way.magnitude) return true;
            }
            return false;
        }

        protected abstract void Move(float dt);

        protected Transform Piece(string name, Mesh mesh, Vector3 at, Transform under = null)
        {
            Transform t = World.Solid(name, mesh, Look, under == null ? Root : under).transform;
            t.localPosition = at;
            Bounds box = mesh.bounds;
            if (box.extents.magnitude > Bulk)
            {
                box.extents *= Snug;
                masses.Add((t, box));
            }
            return t;
        }

        /// <summary>Forme gardée d'une partie à l'autre.</summary>
        protected static Mesh Bake(ref Mesh kept, string name, Action<MeshKit> shape)
        {
            if (kept != null) return kept;
            var kit = new MeshKit();
            shape(kit);
            return kept = kit.Build(name);
        }

        public void Remove()
        {
            Object.Destroy(Root.gameObject);
            Object.Destroy(Look);
        }
    }

    /// <summary>Crabe-tram : marche de côté, claque de la pince, se ferme et roule comme une toupie.</summary>
    public sealed class CrabPuppet : BeastPuppet
    {
        private const float Size = 1.12f, HipX = 1.05f, HipY = 1.0f, SpinRate = 780, ShellY = 1.45f;
        private static Mesh body, eye, leg, arm, thumb, tram;
        private readonly Boss boss;
        private readonly Transform flesh, shell, big, bigThumb, small, smallThumb;
        private readonly Transform[] legs = new Transform[6], eyes = new Transform[2];
        private float shut, phase, spin, dazed;

        public CrabPuppet(Crab crab, Library look, Transform parent) : base("Crabe-tram", crab, look, parent)
        {
            boss = crab;
            Root.localScale = Vector3.one * Size;
            flesh = new GameObject("Chair").transform;
            flesh.SetParent(Root, false);
            Piece("Corps", Bake(ref body, "Corps du crabe", Beasts.CrabBody), Vector3.zero, flesh);
            for (int i = 0; i < legs.Length; i++)
            {
                float side = i % 2 == 0 ? 1 : -1;
                legs[i] = Piece("Patte", Bake(ref leg, "Patte de crabe", Beasts.CrabLeg), new Vector3(side * HipX, HipY, 0.45f - 0.75f * (i / 2)), flesh);
                legs[i].localScale = new Vector3(side, 1, 1);
            }
            for (int i = 0; i < 2; i++) eyes[i] = Piece("Œil", Bake(ref eye, "Œil du crabe", Beasts.CrabEye), new Vector3(i == 0 ? 0.42f : -0.42f, 1.35f, 1.15f), flesh);
            big = Piece("Grande pince", Bake(ref arm, "Pince", Beasts.CrabArm), new Vector3(1.05f, 0.95f, 0.75f), flesh);
            bigThumb = Piece("Doigt", Bake(ref thumb, "Doigt de pince", Beasts.CrabThumb), new Vector3(0.68f, 0.16f, 1.65f), big);
            small = Piece("Petite pince", arm, new Vector3(-1.05f, 0.85f, 0.85f), flesh);
            small.localScale = new Vector3(-0.52f, 0.52f, 0.52f);
            smallThumb = Piece("Petit doigt", thumb, new Vector3(0.68f, 0.16f, 1.65f), small);
            shell = Piece("Wagon", Bake(ref tram, "Wagon", Beasts.Tram), new Vector3(0, ShellY, -0.55f));
        }

        protected override void Move(float dt)
        {
            bool closed = boss.Mood == BossMood.Aim || boss.Mood == BossMood.Roll, stunned = boss.Mood == BossMood.Stun;
            shut = Mathf.MoveTowards(shut, closed ? 1 : 0, dt * 4.5f);
            dazed = Mathf.MoveTowards(dazed, stunned ? 1 : 0, dt * 5);
            if (boss.Walking) phase += dt * 11;
            spin = boss.Mood == BossMood.Roll ? spin + dt * SpinRate : Mathf.LerpAngle(spin, 0, Damp(10, dt));
            float now = Time.time, k = Mathf.SmoothStep(0, 1, shut);
            Root.SetLocalPositionAndRotation(At(Critter, Critter.Hp <= 0 ? -0.4f : 0), Facing(Critter.Angle) * Quaternion.Euler(0, spin, 0));
            flesh.localScale = Vector3.one * Mathf.Lerp(1, 0.35f, k);
            flesh.localPosition = new Vector3(0, Mathf.Sin(phase * 2) * 0.05f - 0.25f * dazed, -0.4f * k);
            for (int i = 0; i < legs.Length; i++)
            {
                float step = phase + (i / 2 + i % 2) * Mathf.PI, side = i % 2 == 0 ? 1 : -1;
                float lift = boss.Walking ? Mathf.Max(0, Mathf.Sin(step)) * 20 : 0, sway = boss.Walking ? Mathf.Cos(step) * 16 : 0;
                legs[i].localRotation = Quaternion.Euler(0, side * (14 - 16 * (i / 2)) * -1 + sway, side * (lift + 24 * dazed));
            }
            for (int i = 0; i < 2; i++) eyes[i].localRotation = Quaternion.Euler(8 + 50 * dazed + Mathf.Sin(now * 2 + i) * 5, 0, (i == 0 ? -10 : 10) + Mathf.Sin(now * 3.1f + i * 2) * (5 + 14 * dazed));
            Claws(now);
            bool aiming = boss.Mood == BossMood.Aim;
            shell.localPosition = new Vector3(aiming ? Mathf.Sin(now * 60) * 0.05f : 0, Mathf.Lerp(ShellY - 0.3f * dazed, 0.12f, k), Mathf.Lerp(-0.55f, 0, k));
            shell.localRotation = Quaternion.Euler(Mathf.Lerp(-13 + 6 * dazed, 0, k), 0, Mathf.Sin(phase) * 3 * (1 - k) + 9 * dazed);
        }

        /// <summary>La grande pince se lève pendant l'annonce, puis s'abat.</summary>
        private void Claws(float now)
        {
            float raise = 0, open = 18 + Mathf.Sin(now * 2.4f) * 8;
            if (boss.Mood == BossMood.Strike)
            {
                float t = (float)boss.T;
                raise = t < 0.8f ? Mathf.SmoothStep(0, 1, t / 0.55f) : 1 - Mathf.Clamp01((t - 0.8f) / 0.13f) * 1.25f;
                open = t < 0.8f ? 34 : 4;
            }
            big.localRotation = Quaternion.Euler(-72 * raise + 30 * dazed, -20 - 14 * raise, 0);
            bigThumb.localRotation = Quaternion.Euler(0, -open, 0);
            small.localRotation = Quaternion.Euler(-10 + Mathf.Sin(now * 3) * 10, 20, 0);
            smallThumb.localRotation = Quaternion.Euler(0, -open, 0);
        }
    }

    /// <summary>Autruche : tête dans le sable, roue solaire ouverte ; dressée quand elle court.</summary>
    public sealed class OstrichPuppet : BeastPuppet
    {
        private const float HipY = 1.45f, FanY = 2.85f, FanZ = -1.35f, Spread = 23;
        private static Mesh body, leg, plunge, neck, feather;
        private readonly Boss boss;
        private readonly Transform trunk, sunk, tall;
        private readonly Transform[] legs = new Transform[2], feathers = new Transform[Beasts.Feathers];
        private float open = 1, phase, lean;

        public OstrichPuppet(Ostrich ostrich, Library look, Transform parent) : base("Autruche", ostrich, look, parent)
        {
            boss = ostrich;
            trunk = new GameObject("Tronc").transform;
            trunk.SetParent(Root, false);
            Piece("Corps", Bake(ref body, "Corps d'autruche", Beasts.OstrichBody), Vector3.zero, trunk);
            for (int i = 0; i < 2; i++) legs[i] = Piece("Jambe", Bake(ref leg, "Jambe", Beasts.OstrichLeg), new Vector3(i == 0 ? 0.58f : -0.58f, HipY, 0.05f));
            sunk = Piece("Cou enfoui", Bake(ref plunge, "Cou enfoui", Beasts.OstrichPlunge), Vector3.zero);
            tall = Piece("Cou dressé", Bake(ref neck, "Cou dressé", Beasts.OstrichNeck), new Vector3(0, 2.65f, 1.05f), trunk);
            for (int i = 0; i < feathers.Length; i++) feathers[i] = Piece("Plume", Bake(ref feather, "Plume solaire", Beasts.Feather), new Vector3(0, FanY, FanZ), trunk);
        }

        protected override void Move(float dt)
        {
            bool up = boss.Mood == BossMood.Run || boss.Mood == BossMood.Aim, running = boss.Mood == BossMood.Run;
            float now = Time.time, wide = boss.Mood == BossMood.Asleep ? 0.12f : running ? 0.35f : boss.Mood == BossMood.Stun ? 0.7f : 1;
            open = Mathf.Lerp(open, wide, Damp(7, dt));
            lean = Mathf.Lerp(lean, up ? 0 : 9, Damp(9, dt));
            phase += dt * (running ? 21 : 0);
            Root.SetLocalPositionAndRotation(At(Critter), Facing(Critter.Angle));
            if (sunk.gameObject.activeSelf == up) sunk.gameObject.SetActive(!up);
            if (tall.gameObject.activeSelf != up) tall.gameObject.SetActive(up);
            float breath = Mathf.Sin(now * (boss.Mood == BossMood.Asleep ? 1.6f : 3)) * 0.05f, shake = boss.Mood == BossMood.Stun ? Mathf.Sin(now * 38) * 5 : 0;
            trunk.localPosition = new Vector3(0, breath + (running ? Mathf.Abs(Mathf.Sin(phase)) * 0.22f : 0), 0);
            trunk.localRotation = Quaternion.Euler(lean, shake, running ? Mathf.Sin(phase) * 4 : 0);
            for (int i = 0; i < 2; i++) legs[i].localRotation = Quaternion.Euler(running ? Mathf.Sin(phase + i * Mathf.PI) * 48 : 0, 0, 0);
            tall.localRotation = Quaternion.Euler(running ? 14 + Mathf.Sin(phase * 2) * 6 : -4, 0, 0);
            float middle = (feathers.Length - 1) / 2f;
            for (int i = 0; i < feathers.Length; i++)
                feathers[i].localRotation = Quaternion.Euler(-38 - 30 * (1 - open), 0, (i - middle) * Spread * open + Mathf.Sin(now * 1.7f + i) * 1.5f);
        }
    }

    /// <summary>Tête de l'Autruche qui jaillit du sable et donne du bec.</summary>
    public sealed class HeadPuppet : BeastPuppet
    {
        private static Mesh head, mound;
        private readonly OstrichHead tip;
        private readonly Transform neck;
        private float rise;

        public HeadPuppet(OstrichHead head, Library look, Transform parent) : base("Tête d'autruche", head, look, parent)
        {
            tip = head;
            neck = Piece("Cou", Bake(ref HeadPuppet.head, "Tête", Beasts.OstrichHead), Vector3.zero);
            Piece("Sable", Bake(ref mound, "Bourrelet", k => Beasts.Mound(k, Vector3.zero, 0.95f, 3)), Vector3.zero);
        }

        protected override void Move(float dt)
        {
            rise = Mathf.Min(1, rise + dt * 6);
            float now = Time.time, back = 1 + 1.7f * Mathf.Sin(rise * Mathf.PI) * 0.18f;
            Root.SetLocalPositionAndRotation(At(tip), Facing(tip.Angle));
            neck.localPosition = new Vector3(0, (rise * back - 1) * 2.4f, 0);
            neck.localRotation = Quaternion.Euler(Mathf.Sin(now * 5) * 7 + Glow * 25, 0, Mathf.Sin(now * 3.3f) * 7);
        }
    }

    /// <summary>Matelas : ronronne en miche, boude en boule, se dandine et bondit.</summary>
    public sealed class CatPuppet : BeastPuppet
    {
        private const float HipX = 0.88f, HipY = 1.08f, LeapHeight = 4.2f, Swat = 0.16f;
        private static Mesh body, leg, tail, head, open, shut;
        private readonly Boss boss;
        private readonly Transform trunk, face, plume, awake, drowsy;
        private readonly Transform[] legs = new Transform[4];
        private float low = 1, phase, curl, wet;

        public CatPuppet(Cat cat, Library look, Transform parent) : base("Matelas", cat, look, parent)
        {
            boss = cat;
            trunk = new GameObject("Tronc").transform;
            trunk.SetParent(Root, false);
            Piece("Corps", Bake(ref body, "Corps de chat", Beasts.CatBody), Vector3.zero, trunk);
            for (int i = 0; i < 4; i++) legs[i] = Piece("Patte", Bake(ref leg, "Patte de chat", Beasts.CatLeg), new Vector3(i % 2 == 0 ? HipX : -HipX, HipY, i < 2 ? 1.05f : -1.25f), trunk);
            plume = Piece("Queue", Bake(ref tail, "Queue de chat", Beasts.CatTail), new Vector3(0, 1.35f, -2), trunk);
            face = Piece("Tête", Bake(ref head, "Tête de chat", Beasts.CatHead), new Vector3(0, 2.05f, 1.75f), trunk);
            awake = Piece("Yeux ouverts", Bake(ref open, "Yeux ouverts", Beasts.CatEyesOpen), Vector3.zero, face);
            drowsy = Piece("Yeux fermés", Bake(ref shut, "Yeux fermés", Beasts.CatEyesShut), Vector3.zero, face);
        }

        protected override void Move(float dt)
        {
            bool sulking = boss.Mood == BossMood.Asleep, stunned = boss.Mood == BossMood.Stun, resting = boss.Mood == BossMood.Planted, aiming = boss.Mood == BossMood.Aim, leaping = boss.Mood == BossMood.Run;
            float now = Time.time, bite = (float)boss.Bite, air = leaping ? Mathf.Clamp01((float)(boss.T / Cat.Flight)) : 0;
            low = Mathf.Lerp(low, resting || sulking ? 1 : aiming ? 0.75f : stunned ? 0.9f : 0, Damp(9, dt));
            curl = Mathf.Lerp(curl, sulking ? 1 : 0, Damp(6, dt));
            wet = Mathf.Lerp(wet, stunned ? 1 : 0, Damp(9, dt));
            if (boss.Walking) phase += dt * 12;
            Root.SetLocalPositionAndRotation(At(Critter, 4 * LeapHeight * air * (1 - air)), Facing(Critter.Angle));
            float breath = Mathf.Sin(now * (resting || sulking ? 1.8f : 4)) * 0.03f, wag = aiming ? Mathf.Sin(now * 22) * 7 : wet * Mathf.Sin(now * 34) * 4;
            trunk.localPosition = new Vector3(0, -0.72f * low + (boss.Walking ? Mathf.Abs(Mathf.Sin(phase)) * 0.12f : 0), 0);
            trunk.localScale = new Vector3(1 + breath + 0.04f * low, 1 - breath, leaping ? 1.1f : 1 - 0.06f * curl);
            trunk.localRotation = Quaternion.Euler(leaping ? Mathf.Lerp(-24, 26, air) : aiming ? 7 : 0, wag, 16 * curl);
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                float swing = boss.Walking ? Mathf.Sin(phase + (i == 0 || i == 3 ? 0 : Mathf.PI)) * 32 : leaping ? (front ? -70 : 65) : 0;
                float swat = i == 0 && bite > 0 ? bite > Swat ? -115 : Mathf.Lerp(-20, -115, bite / Swat) : 0;
                legs[i].localPosition = new Vector3(i % 2 == 0 ? HipX : -HipX, HipY + 0.62f * low * (swat < 0 ? 0.2f : 1), (front ? 1.05f : -1.25f) + (swat < 0 ? 0.7f : 0));
                legs[i].localRotation = Quaternion.Euler(swing + swat, 0, 0);
            }
            plume.localRotation = Quaternion.Euler(-28 * wet + 30 * curl, Mathf.Sin(now * (aiming ? 9 : 1.6f)) * (aiming ? 26 : 16) + 70 * curl, 0);
            face.localPosition = new Vector3(0.35f * curl, 2.05f - 0.55f * curl - 0.1f * wet, 1.75f);
            face.localRotation = Quaternion.Euler((resting ? 6 + Mathf.Sin(now * 1.8f) * 2 : 0) + 18 * curl + 12 * wet, Mathf.Sin(now * 30) * 10 * wet, -12 * curl + (resting ? Mathf.Sin(now * 0.9f) * 4 : 0));
            bool dozing = sulking || resting && bite <= 0;
            if (drowsy.gameObject.activeSelf != dozing)
            {
                drowsy.gameObject.SetActive(dozing);
                awake.gameObject.SetActive(!dozing);
            }
        }
    }

    /// <summary>Tête de la Chenille.</summary>
    public sealed class TrainPuppet : BeastPuppet
    {
        private const float WheelTurn = 640;
        private static Mesh head, antenna, wheel;
        private readonly Boss boss;
        private readonly Transform face;
        private readonly Transform[] horns = new Transform[2], wheels = new Transform[4];
        private float dazed, roll;

        public TrainPuppet(Caterpillar train, Library look, Transform parent) : base("Chenille", train, look, parent)
        {
            boss = train;
            face = Piece("Tête", Bake(ref head, "Tête de chenille", Beasts.TrainHead), Vector3.zero);
            for (int i = 0; i < 2; i++) horns[i] = Piece("Antenne", Bake(ref antenna, "Antenne", Beasts.Antenna), new Vector3(i == 0 ? 0.42f : -0.42f, 2.55f, 0), face);
            for (int i = 0; i < 4; i++) wheels[i] = Piece("Roue", Bake(ref wheel, "Roue de nacelle", Beasts.CarWheel), new Vector3(i % 2 == 0 ? 1 : -1, 0.38f, i < 2 ? 0.7f : -0.8f));
        }

        protected override void Move(float dt)
        {
            bool aiming = boss.Mood == BossMood.Aim, rushing = boss.Mood == BossMood.Run, circling = boss.Mood == BossMood.Roll || boss.Mood == BossMood.Strike;
            float now = Time.time, speed = rushing ? 2.4f : circling ? 1.9f : boss.Walking ? 1 : 0;
            dazed = Mathf.MoveTowards(dazed, boss.Mood == BossMood.Stun ? 1 : 0, dt * 5);
            roll += dt * WheelTurn * speed;
            Root.SetLocalPositionAndRotation(At(Critter), Facing(Critter.Angle));
            face.localPosition = new Vector3(aiming ? Mathf.Sin(now * 55) * 0.05f : 0, Mathf.Abs(Mathf.Sin(now * 9)) * 0.08f * Mathf.Min(1, speed), aiming ? -0.25f : 0);
            face.localRotation = Quaternion.Euler(rushing ? 10 : aiming ? -14 : 9 * dazed, Mathf.Sin(now * 5) * 14 * dazed, Mathf.Sin(now * 4.5f) * (2 + 9 * dazed));
            for (int i = 0; i < 2; i++) horns[i].localRotation = Quaternion.Euler((rushing ? -42 : 0) + 70 * dazed + Mathf.Sin(now * 7 + i) * 7, 0, i == 0 ? -20 : 20);
            foreach (Transform w in wheels) w.localRotation = Quaternion.Euler(roll % 360, 0, 0);
        }
    }

    /// <summary>Nacelle de la Chenille ; une sur deux emmène un passager ravi.</summary>
    public sealed class WagonPuppet : BeastPuppet
    {
        private const float WheelTurn = 640;
        private static readonly Mesh[] cars = new Mesh[Beasts.CarColours];
        private static Mesh wheel, rider;
        private readonly Wagon wagon;
        private readonly Transform car, guest;
        private readonly Transform[] wheels = new Transform[4];
        private float roll, loose;

        public WagonPuppet(Wagon wagon, Library look, Transform parent) : base("Nacelle", wagon, look, parent)
        {
            this.wagon = wagon;
            int colour = wagon.Rank % Beasts.CarColours;
            car = Piece("Coque", Bake(ref cars[colour], "Nacelle", kit => Beasts.Car(kit, colour)), Vector3.zero);
            if (wagon.Rank % 2 == 0) guest = Piece("Passager", Bake(ref rider, "Passager", Beasts.Rider), new Vector3(0, 0.95f, -0.2f), car);
            for (int i = 0; i < 4; i++) wheels[i] = Piece("Roue", Bake(ref wheel, "Roue de nacelle", Beasts.CarWheel), new Vector3(i % 2 == 0 ? 0.88f : -0.88f, 0.38f, i < 2 ? 0.55f : -0.55f));
        }

        protected override void Move(float dt)
        {
            float now = Time.time + wagon.Rank * 0.35f;
            loose = Mathf.MoveTowards(loose, wagon.Weak ? 1 : 0, dt * 5);
            if (wagon.Walking) roll += dt * WheelTurn;
            Root.SetLocalPositionAndRotation(At(Critter), Facing(Critter.Angle));
            car.localPosition = new Vector3(0, wagon.Walking ? Mathf.Abs(Mathf.Sin(now * 8)) * 0.07f : 0, 0);
            car.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(now * 26) * 6 * loose + Mathf.Sin(now * 4) * 2);
            if (guest != null) guest.localPosition = new Vector3(0, 0.95f + Mathf.Abs(Mathf.Sin(now * 5)) * 0.22f, -0.2f);
            foreach (Transform w in wheels) w.localRotation = Quaternion.Euler(roll % 360, 0, 0);
        }
    }
}
