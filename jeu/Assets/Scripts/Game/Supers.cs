using Coop.Sim;
using UnityEngine;
using EventType = Coop.Sim.EventType;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>Mise en scène des supers : une par champion, en partie comme dans sa fiche.</summary>
    public sealed class Supers
    {
        private readonly Signature[] all;
        private int turn;

        /// <param name="area">Échelle des portées : 1 en partie, moins quand la caméra est proche.</param>
        public Supers(HeroPuppet[] heroes, Library look, Transform parent, Effects effects, float area = 1)
        {
            all = new Signature[heroes.Length];
            for (int i = 0; i < all.Length; i++) all[i] = Signature.Of(heroes[i], look, parent, effects, area);
        }

        public void Begin(int index) => all[index].Begin(++turn);

        public void Stop(int index) => all[index].Stop();

        /// <summary>Lance l'impact du super que raconte l'événement. Les autres événements sont ignorés.</summary>
        public void React(in SimEvent e)
        {
            Vector3 at = At(new Vec(e.X, e.Z));
            Signature who = null;
            switch (e.Type)
            {
                // Magpie n'inscrit pas son nom dans l'explosion : elle arrive avec la valeur par défaut, Roz.
                case EventType.Blast: who = Near(e.Hero == HeroId.Roz ? HeroId.Magpie : e.Hero, at); break;
                case EventType.Door: who = Last(HeroId.Roz); break;
                case EventType.Bet: who = Last(HeroId.Carom); break;
                case EventType.PaintSplash when e.Radius > Signature.BigSplash: who = Last(e.Hero == HeroId.Mizzle ? HeroId.Mizzle : HeroId.Drip); break;
            }
            who?.Strike(at, (float)e.Angle, (float)e.Radius, e.Flag);
        }

        public void Tick(float dt, Camera camera)
        {
            foreach (Signature s in all) s.Tick(dt, camera);
        }

        private Signature Near(HeroId id, Vector3 at)
        {
            Signature best = null;
            foreach (Signature s in all)
                if (s.Id == id && (best == null || s.Away(at) < best.Away(at))) best = s;
            return best;
        }

        private Signature Last(HeroId id)
        {
            Signature best = null;
            foreach (Signature s in all)
                if (s.Id == id && (best == null || s.Turn > best.Turn)) best = s;
            return best;
        }
    }

    /// <summary>Déroulé d'un super : l'élan, l'impact, puis la suite.</summary>
    public abstract class Signature
    {
        public const float BigSplash = 3;
        private const float Forgotten = 4, CloseBurst = 0.6f;
        protected readonly HeroPuppet Hero;
        protected readonly Effects Fx;
        protected readonly float Area;
        /// <summary>Temps depuis le début, puis depuis l'impact.</summary>
        protected float T, Since;
        protected Vector3 At;
        protected float Angle, Radius;
        protected bool Won, Struck;
        private bool on, due;

        /// <summary>Rang de lancement, pour retrouver le dernier parti.</summary>
        public int Turn { get; private set; }
        public HeroId Id => Hero.Id;
        protected Vector3 Feet => Hero.Root.position;
        /// <summary>Élan le plus court avant l'impact, puis durée de la suite.</summary>
        protected abstract float Wind { get; }
        protected abstract float Life { get; }

        protected Signature(HeroPuppet hero, Effects fx, float area)
        {
            Hero = hero;
            Fx = fx;
            Area = area;
        }

        public static Signature Of(HeroPuppet hero, Library look, Transform parent, Effects fx, float area) => hero.Id switch
        {
            HeroId.Roz => new Skid(hero, look, parent, fx, area),
            HeroId.Magpie => new Magnet(hero, look, parent, fx, area),
            HeroId.Carom => new Toss(hero, look, parent, fx, area),
            HeroId.Drip => new Masterpiece(hero, look, parent, fx, area),
            HeroId.Bumper => new Deflate(hero, fx, area),
            HeroId.Lido => new Shark(hero, look, parent, fx, area),
            HeroId.Glare => new Sunstroke(hero, look, parent, fx, area),
            _ => new Rainbow(hero, look, parent, fx, area),
        };

        public float Away(Vector3 at) => (Feet - at).sqrMagnitude;

        public void Begin(int turn)
        {
            Stop();
            Turn = turn;
            on = true;
            T = Since = 0;
            Angle = Hero.Root.eulerAngles.y * Mathf.Deg2Rad;
            Start();
        }

        public void Strike(Vector3 at, float angle, float radius, bool won)
        {
            if (!on) Begin(Turn);
            At = at;
            Angle = angle;
            Radius = radius * Area;
            Won = won;
            due = true;
        }

        public void Stop()
        {
            on = due = Struck = false;
            Hero.Air = null;
            Hero.Stunt(Vector3.zero, Vector3.zero, 0);
            Hide();
        }

        public void Tick(float dt, Camera camera)
        {
            if (!on) return;
            T += dt;
            if (due && T >= Wind)
            {
                due = false;
                Struck = true;
                Since = 0;
                Hit();
            }
            else if (Struck) Since += dt;
            Play(dt, camera);
            if (Struck ? Since >= Life : T >= Forgotten) Stop();
        }

        protected virtual void Start() { }
        protected abstract void Hit();
        protected abstract void Play(float dt, Camera camera);
        protected virtual void Hide() { }

        /// <summary>Vrai dans la fiche, où la caméra est à deux pas du champion.</summary>
        protected bool Close => Area < 1;

        protected void Burst(Vector3 at, string hex, float size, float y) => Fx.Flash(at, hex, size * (Close ? CloseBurst : 1), y);

        protected static float Out(float k) => 1 - Mathf.Pow(1 - Mathf.Clamp01(k), 3);
        /// <summary>Vrai environ toutes les `every` secondes, quelle que soit la cadence d'affichage.</summary>
        protected static bool Every(float every, float t, float dt) => (int)(t / every) != (int)((t - dt) / every);
    }

    /// <summary>Bumper gonfle trop, perce et part en vrille comme un ballon lâché, puis finit à plat.</summary>
    internal sealed class Deflate : Signature
    {
        private const float Full = 1.8f, Empty = -0.9f, Flight = 1.15f, FlatFor = 0.45f, Rise = 0.4f, High = 1.7f, LowHigh = 0.7f, Wide = 0.75f, Spins = 4, Loops = 2.5f, Pancake = 0.42f, JetEvery = 0.022f;
        private static readonly Color[] Air = Effects.Tints("#ffffff", "#bff1ff", "#7fdcff");
        private Vector3 last;

        public Deflate(HeroPuppet hero, Effects fx, float area) : base(hero, fx, area) { }

        protected override float Wind => 0.16f;
        protected override float Life => Flight + FlatFor + Rise;

        protected override void Hit()
        {
            Burst(At, "#ffffff", 3.6f, 1.2f);
            Fx.Ring(At, Radius / Area, "#6fd3ff", 0.5f, 1);
            Fx.Ring(At, Radius / Area * 0.7f, "#ffe14a", 0.38f, 0.7f);
            Fx.Pieces(At, 12, Effects.Paints, 0.34f, 11, 10, 1.2f);
            Fx.Throw(At, 26, new Effects.Spray { Colours = Air, Size = 0.8f, Speed = 14, Up = 2, Life = 0.6f });
            last = Vector3.zero;
        }

        protected override void Play(float dt, Camera camera)
        {
            if (!Struck)
            {
                Hero.Air = Full + 0.14f * Mathf.Sin(T * 90);
                Hero.Stunt(Vector3.zero, new Vector3(0, 0, 3 * Mathf.Sin(T * 70)), -0.12f * Mathf.Clamp01(T / Wind));
                return;
            }
            if (Since < Flight) Fly(Since / Flight, dt);
            else Slump(Since - Flight);
        }

        private void Fly(float k, float dt)
        {
            float up = Mathf.Sin(k * Mathf.PI), way = k * Loops * Mathf.PI * 2;
            Vector3 lift = new Vector3(Mathf.Sin(way) * Wide * up * (Close ? 0.6f : 1), (Close ? LowHigh : High) * up * (1 + 0.22f * Mathf.Sin(k * 19)), Mathf.Cos(way) * Wide * up);
            Hero.Air = Mathf.Lerp(Full, Empty, Out(k * 1.1f)) + 0.35f * Mathf.Sin(Since * 75) * (1 - k);
            Hero.Stunt(lift, new Vector3(75 * up, 360 * Spins * Out(k), 28 * Mathf.Sin(Since * 24) * up), Pancake * Mathf.InverseLerp(0.88f, 1, k));
            Vector3 trail = last - lift;
            last = lift;
            if (!Every(JetEvery, Since, dt)) return;
            float back = trail.sqrMagnitude > 1e-6f ? Mathf.Atan2(trail.x, trail.z) + Hero.Root.eulerAngles.y * Mathf.Deg2Rad : way;
            Vector3 from = Hero.Root.TransformPoint(lift);
            Fx.Throw(from, 2, new Effects.Spray { Colours = Air, Size = 0.75f * (1 - k * 0.6f), Speed = 8, Up = 1, Life = 0.42f, Y = from.y + 0.9f, Angle = back, Spread = 0.7f });
        }

        /// <summary>À plat comme une bouée vide, puis il se redresse en accordéon.</summary>
        private void Slump(float t)
        {
            float k = Mathf.Clamp01((t - FlatFor) / Rise);
            float flat = Pancake * (1 - k) * (1 + 0.22f * Mathf.Sin(t * 26) * Mathf.Exp(-t * 7)) - 0.12f * Mathf.Sin(k * Mathf.PI);
            Hero.Air = Mathf.Lerp(Empty, 0, k);
            Hero.Stunt(Vector3.zero, Vector3.zero, flat);
            if (t < 0.02f) Fx.Throw(Feet, 10, new Effects.Spray { Size = 0.5f, Speed = 5, Up = 1, Life = 0.4f, Y = 0.15f });
        }
    }

    /// <summary>Roz tire le frein à main : tête-à-queue, traces de pneus, et la portière clignote en feux de détresse.</summary>
    internal sealed class Skid : Signature
    {
        private const float Spin = 0.55f, Blink = 0.17f, Reach = 1.9f;
        private static readonly Color Rubber = Hex("#41207a");
        private static readonly Color[] Smoke = Effects.Tints("#ffffff", "#ffd0dc", "#e6d5ff");
        private readonly Mark tracks;
        private Vector3 centre;
        private float from;

        public Skid(HeroPuppet hero, Library look, Transform parent, Effects fx, float area) : base(hero, fx, area) =>
            tracks = new Mark(parent, look.mark, FlatShapes.Tracks(), Rubber, null, 3);

        protected override float Wind => 0;
        protected override float Life => 1.7f;

        protected override void Start()
        {
            centre = Feet;
            from = Hero.Root.eulerAngles.y;
        }

        protected override void Hit()
        {
            Burst(At, "#ffb14a", 3.2f, 1);
            Fx.Ring(At, 3.6f, "#ffb14a", 0.4f);
            Fx.Pieces(At, 10, Effects.Paints, 0.3f, 7, 9);
            Fx.Sparkle(At, 18, 15, 0.5f);
        }

        protected override void Play(float dt, Camera camera)
        {
            float k = T / Spin, open = Out(k), size = Reach * Mathf.Sqrt(Area);
            Color c = Rubber;
            c.a = 0.8f * Mathf.Clamp01((Life - T) / 0.6f);
            tracks.Colour = c;
            tracks.Place(centre + Vector3.up * 0.105f, Quaternion.Euler(0, from + 540 * open, 0), new Vector3(size, 1, size) * (0.55f + 0.45f * open));
            if (k < 1)
            {
                Hero.Stunt(Vector3.zero, new Vector3(0, 540 * (open - 1), -20 * (1 - k)), 0.1f * (1 - k));
                if (Every(0.02f, T, dt))
                {
                    float wheel = (from + 540 * open) * Mathf.Deg2Rad;
                    Fx.Throw(centre + Direction(wheel) * size * 0.8f, 2, new Effects.Spray { Colours = Smoke, Size = 0.85f, Speed = 3, Up = 2.4f, Life = 0.7f, Y = 0.2f, Angle = wheel - 1.2f, Spread = 0.8f });
                }
            }
            else Hero.Stunt(Vector3.zero, Vector3.zero, 0);
            if (!Struck || !Every(Blink, Since, dt) || Since > Blink * 7) return;
            Vector3 aside = Direction(Angle + Mathf.PI / 2) * (Close ? 0.55f : 1.35f);
            Burst(At + aside, "#ff9a1f", 1.5f, 1.35f);
            Burst(At - aside, "#ff9a1f", 1.5f, 1.35f);
        }

        protected override void Hide() => tracks.Visible = false;
    }

    /// <summary>Magpie aimante la ferraille autour d'elle, puis lâche tout devant.</summary>
    internal sealed class Magnet : Signature
    {
        private const int Many = 12;
        private const float Far = 3.4f, Flight = 0.95f;
        private readonly Transform[] bits = new Transform[Many];
        private static readonly Color[] Poles = Effects.Tints("#2f7dff", "#ff3f8f", "#8fd0ff");

        public Magnet(HeroPuppet hero, Library look, Transform parent, Effects fx, float area) : base(hero, fx, area)
        {
            var kit = new MeshKit();
            Props.Scrap(kit);
            Mesh gear = kit.Build("Ferraille aimantée");
            for (int i = 0; i < Many; i++) bits[i] = World.Solid("Ferraille aimantée", gear, look.paint, parent).transform;
            Hide();
        }

        protected override float Wind => 0.24f;
        protected override float Life => Flight;

        protected override void Hit()
        {
            Vector3 ahead = At + Direction(Angle) * 1.4f;
            Burst(ahead, "#ffd23a", 4.4f, 1.4f);
            Burst(ahead, "#2f7dff", 3, 1.4f);
            Fx.Ring(ahead, 3.4f, "#2f7dff", 0.34f, 0.7f);
            Fx.Pieces(At, 26, Effects.Paints, 0.5f, 17, 7, 1.2f, Angle, 1.6f);
            Fx.Sparkle(ahead, 14, 22, 1.2f);
        }

        protected override void Play(float dt, Camera camera)
        {
            float pull = Mathf.Clamp01(T / Mathf.Max(Wind, 0.3f)), near = Mathf.Lerp(0.6f, 1, Area);
            for (int i = 0; i < Many; i++)
            {
                float share = (float)i / Many, a = share * Mathf.PI * 2 + T * 15;
                bits[i].gameObject.SetActive(true);
                if (!Struck)
                {
                    float r = Mathf.Lerp(Far, 0.75f, Out(pull)) * near;
                    bits[i].position = Feet + Direction(a) * r + Vector3.up * (0.4f + 1.7f * share + 0.5f * pull);
                    bits[i].localScale = Vector3.one * ((Close ? 0.42f : 0.75f) * Mathf.Clamp01(T * 14));
                }
                else
                {
                    float k = Since / Flight, side = share - 0.5f, spread = Angle + (Close ? side * 1.4f + Mathf.Sign(side) * 1.1f : side * 1.7f), far = (3.2f + 3.4f * Mathf.Repeat(i * 0.618f, 1)) * (Close ? 0.4f : 1);
                    bits[i].position = At + Direction(spread) * (0.8f + far * Out(k)) + Vector3.up * Mathf.Abs(Mathf.Sin(Mathf.Sqrt(k) * Mathf.PI * 2)) * (1.8f - 1.4f * k);
                    bits[i].localScale = Vector3.one * ((Close ? 0.5f : 0.85f) * Mathf.Clamp01((1 - k) * 5));
                }
                bits[i].rotation = Quaternion.Euler(T * 700 + i * 40, T * 500 + i * 70, i * 33);
            }
            if (Struck) return;
            Vector3 heart = Feet + Vector3.up * 1.5f;
            if (Every(0.09f, T, dt)) Fx.Pull(Feet, Far * near, (int)(T / 0.09f) % 2 == 0 ? "#2f7dff" : "#ff3f8f", 0.28f);
            if (Every(Close ? 0.04f : 0.016f, T, dt)) Fx.Gather(heart, 3, Far * near * 0.8f, Poles);
            Color field = Poles[0];
            field.a = 0.7f * pull;
            Fx.Shine(heart, field, 2.2f * near * pull);
        }

        protected override void Hide()
        {
            foreach (Transform t in bits) t.gameObject.SetActive(false);
        }
    }

    /// <summary>Carom joue à pile ou face : la pièce tourne en l'air, puis l'impact paie le jackpot ou la fait retomber grise.</summary>
    internal sealed class Toss : Signature
    {
        private static readonly int Tint = Shader.PropertyToID("_BaseColor");
        private const float Up = 0.75f;
        private readonly Transform coin;
        private readonly Material look;

        public Toss(HeroPuppet hero, Library library, Transform parent, Effects fx, float area) : base(hero, fx, area)
        {
            look = new Material(library.paint);
            coin = World.Solid("Pièce", Shapes.Coin(), look, parent).transform;
            Hide();
        }

        protected override float Wind => 0.1f;
        protected override float Life => 1.25f;

        protected override void Start() => look.SetColor(Tint, Color.white);

        protected override void Hit()
        {
            look.SetColor(Tint, Won ? Color.white : Hex("#8d7fc4"));
            Burst(At, Won ? "#fff13a" : "#8a7ab0", Won ? 5 : 1.6f, 1.6f);
            if (!Won) return;
            Fx.Ring(At, 5, "#fff13a");
            Fx.Ring(At, 3.2f, "#ff4fa0", 0.55f);
            Fx.Coins(At, 34);
            Fx.Sparkle(At, 14, 20, 1.6f);
        }

        protected override void Play(float dt, Camera camera)
        {
            coin.gameObject.SetActive(true);
            if (!Struck)
            {
                float k = Mathf.Clamp01(T / Up), y = Close ? 1.75f + 0.45f * Mathf.Sin(k * Mathf.PI * 0.8f) : 2.3f + 1.3f * Mathf.Sin(k * Mathf.PI * 0.8f);
                coin.SetPositionAndRotation(Feet + Vector3.up * y + camera.transform.right * (Close ? 0.6f : 0), camera.transform.rotation * Quaternion.Euler(90 + T * 1500, 0, 0));
                coin.localScale = Vector3.one * ((Close ? 0.24f : 0.42f) * Mathf.Clamp01(T * 10) * Mathf.Clamp01((Up + 0.25f - T) * 6));
                if (T < Up && Every(0.05f, T, dt)) Fx.Coins(coin.position, 1, 0.5f);
                return;
            }
            float s = Since / Life, near = Close ? 0.8f : 1;
            // De près, la grosse pièce passe derrière le champion.
            Vector3 behind = Close ? Feet - At + camera.transform.forward * 1.1f : Vector3.zero;
            Color gold = Hex("#ffc21f").linear;
            gold.a = Won ? 0.75f * Mathf.Clamp01((1 - s) * 3) : 0;
            if (Won)
            {
                coin.SetPositionAndRotation(At + behind + Vector3.up * (Close ? 0.9f + 0.5f * Out(s * 1.6f) : 1.4f + 2.2f * Out(s * 1.6f)), camera.transform.rotation * Quaternion.Euler(90, 0, 0) * Quaternion.Euler(0, 0, 1080 * Out(s * 1.3f)));
                coin.localScale = Vector3.one * (1.15f * near * Mathf.Min(1, Since * 9) * Mathf.Clamp01((1 - s) * 6));
                if (!Close) Fx.Shine(coin.position, gold, 3.4f);
                Fx.Shine(At, gold, 4.5f * near, true);
                if (s < 0.6f && Every(0.06f, Since, dt)) Fx.Coins(At, 3);
            }
            else
            {
                float fall = Mathf.Abs(Mathf.Cos(Mathf.Min(1, s * 1.5f) * Mathf.PI * 1.5f)) * (1 - Mathf.Min(1, s * 1.5f));
                coin.SetPositionAndRotation(At + Vector3.up * (0.2f + 2 * fall), Quaternion.Euler(Mathf.Max(0, 1 - s * 1.5f) * 900, 40, 0));
                coin.localScale = Vector3.one * (0.6f * near * Mathf.Clamp01((1 - s) * 5));
            }
        }

        protected override void Hide() => coin.gameObject.SetActive(false);
    }

    /// <summary>Drip signe une toile : une couronne de peinture jaillit, et un cadre doré tombe autour.</summary>
    internal sealed class Masterpiece : Signature
    {
        private const float FrameAt = 0.3f, Drop = 0.22f, Splash = 0.75f;
        private readonly Volume crown;
        private readonly Transform frame;
        private bool landed;

        public Masterpiece(HeroPuppet hero, Library look, Transform parent, Effects fx, float area) : base(hero, fx, area)
        {
            crown = new Volume(parent, look.liquid, Shapes.Crown(15, "#ff3f8f", "#ffd21f", "#29c7ff", "#4ce8a8"));
            frame = World.Solid("Cadre", Shapes.Frame(), look.paint, parent).transform;
            Hide();
        }

        protected override float Wind => 0.08f;
        protected override float Life => 2.3f;

        protected override void Hit()
        {
            landed = false;
            Burst(At, "#ffffff", 4, 1);
            Fx.Ring(At, 5.4f, "#4ce8a8", 0.5f);
            Fx.Ring(At, 3.6f, "#ff5fa8", 0.42f);
            Fx.Throw(At, 44, new Effects.Spray { Colours = Effects.Paints, Size = 0.6f, Speed = 9, Up = 15, Life = 0.95f, Wet = true });
        }

        protected override void Play(float dt, Camera camera)
        {
            if (!Struck) return;
            float k = Since / Splash;
            crown.Visible = k < 1;
            if (k < 1)
            {
                float wide = Radius * Mathf.Lerp(0.3f, 0.95f, Out(k)), high = 3.1f * (Close ? 0.42f : 1) * Mathf.Sin(Mathf.Pow(k, 0.55f) * Mathf.PI);
                crown.Set("_Melt", Mathf.Clamp01((k - 0.4f) / 0.6f)).Place(At, Quaternion.Euler(0, 25 * k, 0), new Vector3(wide, Mathf.Max(0.01f, high), wide));
            }
            float t = Since - FrameAt;
            frame.gameObject.SetActive(t > 0);
            if (t <= 0) return;
            float fall = 1 - Mathf.Clamp01(t / Drop), end = Mathf.Clamp01((Life - Since) / 0.3f), shake = Mathf.Exp(-Mathf.Max(0, t - Drop) * 9) * Mathf.Sin(t * 45) * 4;
            // De près, le cadre se dresse derrière lui comme un portrait.
            if (Close) frame.SetPositionAndRotation(At + camera.transform.forward * 0.35f + Vector3.up * (1 + 2.5f * fall * fall), Quaternion.Euler(0, camera.transform.eulerAngles.y, 0) * Quaternion.Euler(-90, 0, 0) * Quaternion.Euler(0, 4 + shake * (1 - fall), 0));
            else frame.SetPositionAndRotation(At + Vector3.up * (0.12f + 5 * fall * fall), Quaternion.Euler(shake * (1 - fall), 9 + 60 * fall, 0));
            frame.localScale = Vector3.one * ((Close ? 1.05f : Radius) * (1 + 0.08f * Mathf.Exp(-Mathf.Max(0, t - Drop) * 8)) * Mathf.SmoothStep(0, 1, end));
            if (landed || t < Drop) return;
            landed = true;
            for (int i = 0; !Close && i < 4; i++)
            {
                Vector3 corner = At + Quaternion.Euler(0, 9 + 45 + 90 * i, 0) * Vector3.forward * (Radius * 1.3f);
                Burst(corner, "#ffd23a", 1.8f, 0.5f);
                Fx.Throw(corner, 5, new Effects.Spray { Size = 0.6f, Speed = 4 });
            }
        }

        protected override void Hide()
        {
            crown.Visible = false;
            frame.gameObject.SetActive(false);
        }
    }

    /// <summary>Lido file sous le sable, aileron dehors, puis jaillit dans un geyser en faisant un saut périlleux.</summary>
    internal sealed class Shark : Signature
    {
        private const float Leap = 0.6f, Geyser = 0.34f, Loop = 0.6f;
        private readonly Transform fin;
        private float deep;

        public Shark(HeroPuppet hero, Library look, Transform parent, Effects fx, float area) : base(hero, fx, area)
        {
            fin = World.Solid("Aileron", Shapes.Fin(), look.paint, parent).transform;
            Hide();
        }

        protected override float Wind => 0;
        protected override float Life => 0.95f;

        protected override void Start() => deep = 0;

        protected override void Hit()
        {
            fin.gameObject.SetActive(false);
            Burst(At, "#ffffff", 3.4f, 1.2f);
            Fx.Ring(At, Radius / Area, "#ff7d62", 0.42f, 0.8f);
            Fx.Ring(At, Radius / Area * 0.65f, "#ffffff", 0.5f, 0.5f);
            Fx.Throw(At, 40, new Effects.Spray { Size = 0.7f, Speed = 8, Up = 15, Life = 0.95f });
            Fx.Pieces(At, 12, Effects.Dust, 0.4f, 8, 15);
        }

        protected override void Play(float dt, Camera camera)
        {
            if (!Struck)
            {
                deep = Mathf.Lerp(deep, Hero.Buried ? 1 : 0, Damp(14, dt));
                fin.gameObject.SetActive(deep > 0.03f);
                if (Close) Hero.Stunt(Vector3.down * (0.4f * deep), Vector3.zero, 0);
                // Dans la fiche, le champion reste en place : l'aileron tourne autour de lui.
                float a = T * 5, heading = Close ? a + Mathf.PI / 2 : Hero.Root.eulerAngles.y * Mathf.Deg2Rad;
                Vector3 at = Feet + (Close ? Direction(a) * Loop : Vector3.zero);
                fin.SetPositionAndRotation(at + Vector3.up * (1.05f * deep - 1.05f), Facing(heading) * Quaternion.Euler(0, 0, 14 * Mathf.Sin(T * 9)));
                fin.localScale = Vector3.one * Mathf.Lerp(0.75f, 1.15f, Area);
                if (deep < 0.5f || !Every(0.035f, T, dt)) return;
                for (int s = -1; s <= 1; s += 2)
                    Fx.Throw(at, 1, new Effects.Spray { Size = 0.65f, Speed = 5, Up = 3, Life = 0.55f, Y = 0.15f, Angle = heading + Mathf.PI + s * 0.75f, Spread = 0.2f });
                return;
            }
            float k = Since / Geyser;
            // Colonne de sable : les bouffées partent d'un cercle qui s'élargit, de moins en moins haut.
            if (k < 1 && Every(0.016f, Since, dt))
            {
                Vector3 vent = At + Direction(Random.value * Mathf.PI * 2) * (Radius * 0.28f * k);
                Fx.Throw(vent, 3, new Effects.Spray { Size = Close ? 0.55f : 0.95f, Speed = 1.8f + 3 * k, Up = (Close ? 8 : 19) * (1 - 0.6f * k), Life = 0.75f, Y = 0.3f });
                Fx.Pieces(vent, 1, Effects.Dust, 0.22f, 4, Close ? 9 : 19);
            }
            float j = Mathf.Clamp01(Since / Leap), land = Mathf.Clamp01((Since - Leap) / 0.3f);
            Hero.Stunt(Vector3.up * ((Close ? 0.55f : 2.1f) * 4 * j * (1 - j)), new Vector3(360 * Mathf.SmoothStep(0, 1, j), 0, 0), j < 1 ? -0.1f * Mathf.Sin(j * Mathf.PI) : 0.2f * Mathf.Sin(land * Mathf.PI));
        }

        protected override void Hide()
        {
            fin.gameObject.SetActive(false);
        }
    }

    /// <summary>Glare allume un petit soleil dans son dos, tire, et laisse un couloir de sable brûlé.</summary>
    internal sealed class Sunstroke : Signature
    {
        private const float Shot = 0.5f, SunSize = 1.5f, LaneHalf = 1.2f, Behind = 0.7f, High = 1.75f;
        private static readonly Color Glow = Hex("#ff6a14"), Surface = Hex("#ff9a1a"), Aura = Hex("#ff8a1f");
        private static readonly Color[] Embers = Effects.Tints("#ffe14a", "#ff9d3a", "#ff4f6a");
        private readonly Volume sun, corona, lane;
        private readonly BeamView beam;

        public Sunstroke(HeroPuppet hero, Library look, Transform parent, Effects fx, float area) : base(hero, fx, area)
        {
            Mesh square = GlowShapes.Square();
            sun = new Volume(parent, look.energy, GlowShapes.Ball(24), -4).Set("_Boil", 0.1f).Set("_Soft", 0.3f).Set("_White", 1.05f).Set("_Cover", 1);
            corona = new Volume(parent, look.glow, square, -30).Set("_Pull", 0).Set("_Core", 0).Set("_Cover", 0.6f);
            corona.Colour = Aura;
            sun.Colour = Surface;
            lane = new Volume(parent, look.scorch, square);
            beam = new BeamView(look, parent);
        }

        protected override float Wind => 0.12f;
        protected override float Life => 1.9f;

        protected override void Hit()
        {
            Burst(At + Direction(Angle) * 1.2f, "#fff6b0", 3.4f, High * 0.8f);
            Fx.Ring(At, 3, "#ffe14a", 0.3f, 0.6f);
            // Dans la fiche, le tir viendrait droit dans la caméra.
            if (!Close) beam.Fire(At, Angle, Radius, LaneHalf * Mathf.Lerp(0.3f, 1, Area), 0.35f, Shot);
        }

        protected override void Play(float dt, Camera camera)
        {
            float grow = Struck ? 1 + 0.5f * Mathf.Exp(-Since * 9) : Out(T / 0.36f), fade = Struck ? Mathf.Clamp01((Shot + 0.25f - Since) * 4) : 1;
            float size = SunSize * (Close ? 0.72f : 1) * grow * fade * (1 + 0.06f * Mathf.Sin(T * 50));
            Vector3 at = Feet + Vector3.up * High + camera.transform.forward * Behind;
            if (size > 0.01f)
            {
                sun.Place(at, Quaternion.Euler(20, T * 90, 0), Vector3.one * (size * 0.52f));
                corona.Place(at + camera.transform.forward * 0.1f, camera.transform.rotation, Vector3.one * (size * 1.9f));
                Color floor = Aura.linear;
                floor.a = 0.55f * Mathf.Clamp01(size);
                Fx.Shine(Feet, floor, size * 2.2f, true);
                if (Every(0.02f, T, dt)) Fx.Flames(at, size * 0.52f, 3, Embers);
            }
            else sun.Visible = corona.Visible = false;
            if (!Struck)
            {
                if (Every(0.02f, T, dt)) Fx.Gather(at, 2, Close ? 1.4f : 2.6f, Embers);
                return;
            }
            beam.Follow(At);
            beam.Tick(dt, T);
            float k = Since / Life, wide = LaneHalf * Mathf.Lerp(0.3f, 1, Area);
            Color c = Glow;
            c.a = Mathf.Clamp01(1 - k * 1.35f);
            lane.Colour = c;
            float along = Radius * Mathf.Min(1, Since * 9) * 0.5f;
            lane.Set("_Left", Mathf.Clamp01((1 - k) * 2.4f)).Place(At + Direction(Angle) * (0.6f + along) + Vector3.up * 0.107f, Facing(Angle) * Quaternion.Euler(90, 0, 0), new Vector3(wide * 1.25f, along, 1));
            if (k > 0.6f || !Every(0.03f, Since, dt)) return;
            Vector3 spot = At + Direction(Angle) * (Random.value * Radius) + Direction(Angle + Mathf.PI / 2) * ((Random.value - 0.5f) * 2 * wide);
            Fx.Embers(spot, 2, new Effects.Spray { Colours = Embers, Size = 0.26f, Speed = 1.5f, Up = 9, Y = 0.2f, Life = 0.6f });
        }

        protected override void Hide()
        {
            sun.Visible = corona.Visible = lane.Visible = false;
            beam.Tick(Forever, 0);
        }

        private const float Forever = 1000;
    }

    /// <summary>Mizzle fait crever son nuage : une gerbe d'eau, puis un arc-en-ciel au-dessus de l'abri.</summary>
    internal sealed class Rainbow : Signature
    {
        private const float Splash = 0.6f, ArcAt = 0.18f;
        private static readonly Color[] Water = Effects.Tints("#5ff0dc", "#29c7e0", "#ffffff");
        private readonly Volume crown, arc, aura;
        private static readonly Color[] Shimmer = Effects.Tints("#ffffff", "#ffe98a", "#8fe8ff", "#ff9fd0");

        public Rainbow(HeroPuppet hero, Library look, Transform parent, Effects fx, float area) : base(hero, fx, area)
        {
            crown = new Volume(parent, look.liquid, Shapes.Crown(13, "#4fd0ff", "#a8f0ff", "#1fa8f0")).Set("_Clear", 0.6f);
            arc = new Volume(parent, look.energy, GlowShapes.Arch("#ff2f5a", "#ff8a1f", "#ffdc2a", "#2fe08a", "#1fa0ff", "#8a4bff"), -6).Set("_Boil", 0.012f).Set("_Soft", 0.8f).Set("_White", 0.5f).Set("_Flow", 1.5f).Set("_Cover", 0.8f);
            arc.Material.SetVector("_Freq", new Vector4(3.5f, 3.5f, 5, 0));
            aura = new Volume(parent, look.glow, GlowShapes.Square(), -40).Set("_Pull", 0).Set("_Core", 0).Set("_Cover", 0.25f);
            Hide();
        }

        protected override float Wind => 0.05f;
        protected override float Life => 2.6f;

        protected override void Hit()
        {
            Fx.Ring(At, 4.6f, "#8fe0ff", 0.5f);
            Fx.Ring(At, 3, "#ffffff", 0.4f, 0.4f);
            Fx.Throw(At, 40, new Effects.Spray { Colours = Water, Size = 0.55f, Speed = 9, Up = 12, Life = 0.85f, Wet = true });
        }

        protected override void Play(float dt, Camera camera)
        {
            if (!Struck) return;
            float k = Since / Splash;
            crown.Visible = k < 1;
            if (k < 1)
            {
                float wide = Radius * Mathf.Lerp(0.35f, 1, Out(k));
                crown.Set("_Melt", Mathf.Clamp01((k - 0.35f) / 0.65f)).Place(At, Quaternion.Euler(0, 30 * k, 0), new Vector3(wide, Mathf.Max(0.01f, 2.4f * (Close ? 0.4f : 1) * Mathf.Sin(Mathf.Pow(k, 0.55f) * Mathf.PI)), wide));
            }
            float t = Since - ArcAt;
            if (t <= 0) return;
            float rise = 1 - Mathf.Exp(-t * 8) * Mathf.Cos(t * 13), end = Mathf.Clamp01((Life - Since) / 0.6f);
            arc.Colour = new Color(1, 1, 1, end);
            float size = Radius * (Close ? 1.3f : 1.05f);
            Quaternion facing = Quaternion.Euler(0, camera.transform.eulerAngles.y, 0);
            Vector3 foot = (Close ? Feet + facing * Vector3.forward * 1.3f : At + facing * Vector3.forward * (Radius * 0.4f)) + Vector3.up * 0.05f;
            arc.Place(foot, facing, new Vector3(size * Mathf.Lerp(0.7f, 1, rise), size * 0.95f * rise, size));
            aura.Colour = new Color(1, 0.86f, 0.6f, 0.4f * end);
            aura.Place(foot + Vector3.up * (size * 0.85f), camera.transform.rotation, Vector3.one * (size * 1.2f));
            if (end < 1 || !Every(0.04f, Since, dt)) return;
            float turn = Random.value * Mathf.PI;
            Vector3 spot = foot + facing * new Vector3(Mathf.Cos(turn), 0, 0) * (size * 0.84f) + Vector3.up * (Mathf.Sin(turn) * size * 0.8f);
            Fx.Embers(spot, 2, new Effects.Spray { Colours = Shimmer, Size = 0.3f, Speed = 1.2f, Up = 2, Y = spot.y, Life = 0.5f });
        }

        protected override void Hide()
        {
            crown.Visible = arc.Visible = aura.Visible = false;
        }
    }

    /// <summary>Volumes propres aux supers, tous dans un rayon de 1.</summary>
    internal static class Shapes
    {
        /// <summary>Couronne d'éclaboussure : une nappe mince dont les langues s'étirent en gouttes.</summary>
        public static Mesh Crown(int tongues, params string[] tones)
        {
            const float Base = 0.26f, Sharp = 1.7f, Neck = 0.36f;
            Color[] colours = System.Array.ConvertAll(tones, Hex);
            var kit = new MeshKit();
            kit.Patch((u, v) =>
            {
                float a = u * Mathf.PI * 2, at = u * tongues, tip = Mathf.Pow(Mathf.Abs(Mathf.Sin(at * Mathf.PI)), Sharp), tall = Tall((int)at % tongues, tip);
                float r = Lean(v * tall) + 0.012f * Mathf.Sin(a * 23 + v * 9);
                return new Vector3(Mathf.Sin(a) * r, v * tall, Mathf.Cos(a) * r);
            }, (u, v, p) => Tone(u), tongues * 9, 14, true);
            for (int i = 0; i < tongues; i++)
            {
                float a = (i + 0.5f) / tongues * Mathf.PI * 2, top = Tall(i, 1), size = 0.03f + 0.03f * Props.Rand(i, 7);
                for (int bead = 0; bead < 3; bead++)
                {
                    float y = top + bead * (0.09f + 0.06f * Props.Rand(i, bead)), r = Lean(y);
                    kit.Blob(new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r), new Vector3(size, size * 1.35f, size) * (1 - bead * 0.27f), MeshKit.Flat(Tone((i + 0.5f) / tongues)), 1, 0, 0, 8);
                }
            }
            return kit.Build("Couronne");

            float Tall(int i, float tip) => Base + (Neck + 0.4f * Props.Rand(i, 3)) * tip;
            float Lean(float y) => 0.7f + 0.34f * y * y;
            // Les teintes voisines se mêlent sur un quart de langue.
            Color Tone(float u)
            {
                float f = u * tongues;
                int i = (int)f;
                return Color.Lerp(colours[i % tongues % colours.Length], colours[(i + 1) % tongues % colours.Length], Mathf.SmoothStep(0, 1, (f - i - 0.75f) * 4));
            }
        }

        /// <summary>Grande pièce dorée, frappée d'une étoile sur ses deux faces.</summary>
        public static Mesh Coin()
        {
            Color gold = Hex("#ffc21f"), light = Hex("#ffe873");
            var kit = new MeshKit();
            kit.Lathe(new[] { new Vector2(0, -0.07f), new Vector2(0.8f, -0.07f), new Vector2(0.84f, -0.13f), new Vector2(1, -0.1f), new Vector2(1, 0.1f), new Vector2(0.84f, 0.13f), new Vector2(0.8f, 0.07f), new Vector2(0, 0.07f) },
                (u, v, p) => new Vector2(p.x, p.z).magnitude > 0.82f ? light : gold, 36);
            var star = new Vector2[10];
            for (int i = 0; i < star.Length; i++)
            {
                float a = i * Mathf.PI / 5, r = i % 2 == 0 ? 0.62f : 0.28f;
                star[i] = new Vector2(Mathf.Sin(a) * r, Mathf.Cos(a) * r);
            }
            kit.Plate(star, 0.24f, MeshKit.Flat(Hex("#ff4fa0")));
            return kit.Build("Pièce");
        }

        /// <summary>Cadre doré à moulure, posé à plat, de demi-côté 1.</summary>
        public static Mesh Frame()
        {
            Color gold = Hex("#ffc21f"), light = Hex("#fff0a0"), pink = Hex("#ff5fa8");
            var kit = new MeshKit();
            for (int side = 0; side < 4; side++)
            {
                kit.Push(Vector3.zero, Quaternion.Euler(0, side * 90, 0));
                kit.Blob(new Vector3(0, 0.05f, 1), new Vector3(1.04f, 0.055f, 0.085f), MeshKit.Flat(gold), 0.25f, 0, 0, 24);
                kit.Blob(new Vector3(0, 0.1f, 1), new Vector3(1, 0.03f, 0.03f), MeshKit.Flat(light), 0.4f, 0, 0, 18);
                kit.Blob(new Vector3(1, 0.1f, 1), new Vector3(0.14f, 0.06f, 0.14f), MeshKit.Flat(pink), 0.8f, 0, 0, 14);
                kit.Pop();
            }
            return kit.Build("Cadre");
        }

        /// <summary>Aileron couché vers l'arrière, haut de 1.</summary>
        public static Mesh Fin()
        {
            Color coral = Hex("#ff5f5a"), stripe = Hex("#ffe14a");
            var kit = new MeshKit();
            kit.Patch((u, v) =>
            {
                float a = u * Mathf.PI * 2, slim = Mathf.Pow(1 - v, 0.7f), back = -0.75f * v * v;
                return new Vector3(Mathf.Sin(a) * 0.1f * slim, v, back + Mathf.Cos(a) * 0.52f * slim);
            }, (u, v, p) => v > 0.42f && v < 0.6f ? stripe : coral, 20, 14, true);
            return kit.Build("Aileron");
        }
    }
}
