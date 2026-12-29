using UnityEngine;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>Ressort amorti à une valeur.</summary>
    public struct Spring
    {
        private const float MostStep = 1 / 60f;
        public float At, Speed;

        /// <param name="rate">Fréquence propre, en radians par seconde.</param>
        /// <param name="damping">1 : sans rebond ; en dessous, il dépasse puis revient.</param>
        public float Tick(float goal, float rate, float damping, float dt)
        {
            for (float left = dt; left > 1e-5f; left -= MostStep)
            {
                float step = Mathf.Min(left, MostStep);
                Speed += (rate * rate * (goal - At) - 2 * damping * rate * Speed) * step;
                At += Speed * step;
            }
            return At;
        }
    }

    /// <summary>
    /// Couche posée sur les os après la lecture des clips : raccords sans saut, bassin tourné vers la marche,
    /// inclinaison, écrasement et traîne de la tête et des cheveux.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class Supple : MonoBehaviour
    {
        private const float MostTwist = 75, BackFrom = 112, BackUntil = 82, TwistRate = 13, SpeedRate = 18;
        private const float LeanPerSpeed = 1.7f, LeanPerPush = 0.42f, MostLean = 17, LeanRate = 13, LeanDamping = 0.5f, BankPerTurn = 0.022f;
        private const float SquashRate = 24, SquashDamping = 0.36f, MostSquash = 0.2f, DragRate = 15, DragDamping = 0.32f, MostDrag = 24, Walking = 0.8f, MostGlance = 42, Middle = 0.95f, GlanceRate = 7, LifeRate = 4;
        private static readonly string[] Joined =
        {
            "hips", "spine", "chest", "neck", "head", "clav.L", "upper.L", "fore.L", "hand.L", "clav.R", "upper.R", "fore.R", "hand.R",
            "thigh.L", "shin.L", "foot.L", "thigh.R", "shin.R", "foot.R", "hair1", "hair2",
            "coude.L", "coude.R", "genou.L", "genou.R", "pouce.L", "pouce.R",
        };

        private Transform[] bones;
        private Quaternion[] raw, bare, gap;
        private Transform frame, hips, spine, chest, head, hair1, hair2;
        private Vector3 rawHips, bareHips, gapHips, before, pace;
        private Spring pitch, roll, squash, sway, nod;
        private float join, joinTime = 1, twist, facing, turning, dt;
        private bool cut, seen, started, watching;
        private float glance, life;
        private Vector3 target;
        private Vector3 stuntLift;
        private Quaternion stuntTurn = Quaternion.identity;
        private float stuntFlat;
        private bool stunting;
        private Quaternion glancing = Quaternion.identity;
        private float seed;

        /// <summary>Axe du visage dans le repère de l'os de la tête.</summary>
        public Vector3 Ahead { private get; set; }

        /// <summary>Vrai si le champion recule : la course se lit alors à l'envers.</summary>
        public bool Backward { get; private set; }
        /// <summary>Coupe la torsion du bassin : chute, plongeon, écran de sélection.</summary>
        public bool Still { get; set; }

        /// <param name="between">Nœud entre la racine et le modèle, réservé à l'inclinaison.</param>
        public static Supple On(Transform model, Transform between)
        {
            var layer = model.gameObject.AddComponent<Supple>();
            layer.frame = between;
            layer.seed = Random.value * 50;
            layer.Bind(model);
            return layer;
        }

        private void Bind(Transform model)
        {
            Transform[] all = model.GetComponentsInChildren<Transform>(true);
            bones = new Transform[Joined.Length];
            for (int i = 0; i < Joined.Length; i++) bones[i] = System.Array.Find(all, t => t.name == Joined[i]);
            raw = new Quaternion[bones.Length];
            bare = new Quaternion[bones.Length];
            gap = new Quaternion[bones.Length];
            hips = bones[0];
            spine = bones[1];
            chest = bones[2];
            head = bones[4];
            hair1 = bones[19];
            hair2 = bones[20];
        }

        /// <summary>Le prochain clip se raccorde à la pose affichée.</summary>
        /// <param name="time">Durée du raccord, en secondes.</param>
        public void Join(float time)
        {
            cut = true;
            joinTime = time;
        }

        /// <summary>Tourne la tête vers un point du monde.</summary>
        public void Watch(Vector3 point)
        {
            target = point;
            watching = true;
        }

        /// <summary>Figure posée par-dessus le geste, autour du milieu du corps. Tout à zéro : aucune.</summary>
        /// <param name="lift">Décalage dans le repère du champion.</param>
        /// <param name="turn">Angles en degrés.</param>
        /// <param name="flat">Écrasement ; négatif, le corps s'étire.</param>
        public void Stunt(Vector3 lift, Vector3 turn, float flat)
        {
            stuntLift = lift;
            stuntTurn = Quaternion.Euler(turn);
            stuntFlat = flat;
            stunting = lift != Vector3.zero || turn != Vector3.zero;
        }

        /// <summary>Écrase le corps, ou l'étire si la force est négative ; il rebondit ensuite.</summary>
        public void Squash(float force) => squash.Speed -= force * SquashRate;

        /// <summary>Pousse le buste dans une direction du monde.</summary>
        public void Push(Vector3 way, float force)
        {
            Vector3 local = Quaternion.Inverse(frame.parent.rotation) * way;
            pitch.Speed += local.z * force;
            roll.Speed -= local.x * force;
            nod.Speed += local.z * force * 1.4f;
        }

        /// <summary>Oublie l'élan et la pose affichée.</summary>
        public void Rest()
        {
            pitch = roll = squash = sway = nod = default;
            pace = Vector3.zero;
            twist = turning = join = 0;
            cut = seen = started = Backward = false;
            Stunt(Vector3.zero, Vector3.zero, 0);
            frame.localPosition = Vector3.zero;
            frame.localRotation = Quaternion.identity;
            frame.localScale = Vector3.one;
        }

        /// <summary>Rend aux os la pose des clips, avant la lecture suivante : un os sans courbe garderait sinon la couche.</summary>
        private void Update()
        {
            if (!seen) return;
            for (int i = 0; i < bones.Length; i++)
                if (bones[i] != null) bones[i].localRotation = raw[i];
            hips.localPosition = rawHips;
        }

        /// <summary>Suit le déplacement affiché, une fois par image.</summary>
        /// <param name="at">Position affichée du champion.</param>
        /// <param name="angle">Angle affiché, en radians.</param>
        public void Drive(Vector3 at, float angle, float step)
        {
            dt = step;
            float degrees = angle * Mathf.Rad2Deg;
            if (step <= 0) return;
            Vector3 speed = started ? (at - before) / step : Vector3.zero;
            speed.y = 0;
            if (speed.sqrMagnitude > 900) speed = pace;
            float turned = started ? Mathf.DeltaAngle(facing, degrees) / step : 0;
            before = at;
            facing = degrees;
            started = true;
            Vector3 old = pace;
            pace = Vector3.Lerp(pace, speed, Damp(SpeedRate, step));
            Lean((pace - old) / step, Quaternion.Euler(0, -degrees, 0), turned);
            Twist(degrees);
        }

        private void Lean(Vector3 push, Quaternion toLocal, float turned)
        {
            Vector3 flow = toLocal * pace, kick = toLocal * push;
            turning = Mathf.Lerp(turning, Mathf.Clamp(turned, -540, 540), Damp(12, dt));
            float forward = Mathf.Clamp(flow.z * LeanPerSpeed + kick.z * LeanPerPush, -MostLean, MostLean);
            float side = Mathf.Clamp(-flow.x * LeanPerSpeed - kick.x * LeanPerPush - turning * BankPerTurn * Mathf.Min(1, pace.magnitude), -MostLean, MostLean);
            if (Still) forward = side = 0;
            pitch.Tick(forward, LeanRate, LeanDamping, dt);
            roll.Tick(side, LeanRate, LeanDamping, dt);
            squash.Tick(0, SquashRate, SquashDamping, dt);
            nod.Tick(Mathf.Clamp(-kick.z * 0.7f, -MostDrag, MostDrag), DragRate, DragDamping, dt);
            sway.Tick(Mathf.Clamp(kick.x * 0.7f - turning * 0.05f, -MostDrag, MostDrag), DragRate, DragDamping, dt);
            float flat = Mathf.Clamp(squash.At, -MostSquash, MostSquash) - stuntFlat;
            Vector3 middle = Vector3.up * Middle;
            frame.localPosition = stuntLift + (stunting ? middle - stuntTurn * middle : Vector3.zero);
            frame.localRotation = stuntTurn * Quaternion.Euler(pitch.At, 0, roll.At);
            frame.localScale = new Vector3(1 - flat * 0.55f, 1 + flat, 1 - flat * 0.55f);
        }

        /// <summary>Tourne le bassin vers la marche ; au-delà d'un quart de tour, le champion recule.</summary>
        private void Twist(float degrees)
        {
            float goal = 0;
            if (!Still && pace.magnitude > Walking)
            {
                float way = Mathf.DeltaAngle(degrees, Mathf.Atan2(pace.x, pace.z) * Mathf.Rad2Deg), off = Mathf.Abs(way);
                Backward = off > (Backward ? BackUntil : BackFrom);
                goal = Mathf.Clamp(Backward ? way - Mathf.Sign(way) * 180 : way, -MostTwist, MostTwist);
            }
            else Backward = false;
            twist = Mathf.Lerp(twist, goal, Damp(TwistRate, dt));
        }

        private void LateUpdate()
        {
            if (hips == null) return;
            for (int i = 0; i < bones.Length; i++)
                if (bones[i] != null) raw[i] = bones[i].localRotation;
            rawHips = hips.localPosition;
            Blend();
            for (int i = 0; i < bones.Length; i++)
                if (bones[i] != null) bare[i] = bones[i].localRotation;
            bareHips = hips.localPosition;
            Pose();
            seen = true;
            dt = 0;
        }

        /// <summary>Écart entre la pose quittée et la nouvelle, résorbé en douceur.</summary>
        private void Blend()
        {
            if (cut && seen)
            {
                for (int i = 0; i < bones.Length; i++)
                    if (bones[i] != null) gap[i] = bare[i] * Quaternion.Inverse(raw[i]);
                gapHips = bareHips - rawHips;
                join = 1;
            }
            cut = false;
            if (join <= 0) return;
            join = Mathf.Max(0, join - dt / joinTime);
            float k = join * join * (3 - 2 * join);
            for (int i = 0; i < bones.Length; i++)
                if (bones[i] != null) bones[i].localRotation = Quaternion.Slerp(Quaternion.identity, gap[i], k) * raw[i];
            hips.localPosition = rawHips + gapHips * k;
        }

        private void Pose()
        {
            Vector3 up = frame.up, right = frame.right, ahead = frame.forward;
            if (Mathf.Abs(twist) > 0.1f && spine != null)
            {
                Turn(hips, up, twist);
                Turn(spine, up, -twist * 0.45f);
                Turn(chest, up, -twist * 0.55f);
            }
            Breathe(up, right, ahead);
            Glance();
            Drag(head, right, ahead, 0.35f);
            Drag(hair1, right, ahead, 0.8f);
            Drag(hair2, right, ahead, 1.2f);
        }

        /// <summary>Souffle et transferts de poids lents, à l'arrêt seulement.</summary>
        private void Breathe(Vector3 up, Vector3 right, Vector3 ahead)
        {
            life = Mathf.Lerp(life, Still || pace.magnitude > Walking ? 0 : 1, Damp(LifeRate, dt));
            if (life < 0.02f) return;
            float t = Time.time + seed, air = Mathf.Sin(t * 2.3f), lean = Drift(t * 0.55f, 0), twirl = Drift(t * 0.42f, 7);
            Turn(spine, ahead, 2.5f * lean * life);
            Turn(spine, up, 3.5f * twirl * life);
            Turn(chest, right, -2.2f * air * life);
            Turn(chest, ahead, -1.2f * lean * life);
            Turn(bones[5], ahead, 3.6f * air * life);
            Turn(bones[9], ahead, -3.6f * air * life);
            Turn(bones[3], ahead, -2 * lean * life);
        }

        private static float Drift(float t, float row) => Mathf.PerlinNoise(t, row) * 2 - 1;

        /// <summary>Tourne le cou et la tête vers la cible, plus ou moins selon le moment.</summary>
        private void Glance()
        {
            if (!watching || head == null) return;
            float goal = stunting ? 0 : Still ? 0.35f : 0.62f + 0.3f * Drift(Time.time * 0.4f + seed, 3);
            glance = Mathf.Lerp(glance, goal, Damp(LifeRate, dt));
            Quaternion full = Quaternion.FromToRotation(head.rotation * Ahead, target - head.position);
            Quaternion wanted = Quaternion.RotateTowards(Quaternion.identity, Quaternion.Slerp(Quaternion.identity, full, glance), MostGlance);
            glancing = dt > 0 ? Quaternion.Slerp(glancing, wanted, Damp(GlanceRate, dt)) : glancing;
            Quaternion half = Quaternion.Slerp(Quaternion.identity, glancing, 0.4f);
            if (bones[3] != null) bones[3].rotation = half * bones[3].rotation;
            head.rotation = Quaternion.Slerp(Quaternion.identity, glancing, 0.6f) * head.rotation;
        }

        private void Drag(Transform bone, Vector3 right, Vector3 ahead, float part)
        {
            if (bone == null) return;
            Turn(bone, right, nod.At * part);
            Turn(bone, ahead, sway.At * part);
        }

        private static void Turn(Transform bone, Vector3 axis, float degrees)
        {
            if (bone != null) bone.rotation = Quaternion.AngleAxis(degrees, axis) * bone.rotation;
        }
    }
}
