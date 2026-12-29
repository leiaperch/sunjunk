using System;
using System.Collections.Generic;
using Coop.Sim;
using UnityEngine;
using static Coop.Game.Space3;
using Object = UnityEngine.Object;

namespace Coop.Game
{
    /// <summary>Objets de passage : billes, crachats, flaques, peinture, portière plantée et dangers.</summary>
    public sealed class Things
    {
        private const int Splats = 4;
        private const float MarbleY = 0.9f, SpitArc = 5, DoorDrop = 4;
        private static readonly int ColourId = Shader.PropertyToID("_BaseColor"), TeamId = Shader.PropertyToID("_Team");
        private static readonly Color[] Rebounds = { Hex("#29c7ff"), Hex("#7dff5a"), Hex("#ffd21f"), Hex("#ff4f4f") };
        private static readonly Color Rain = Clear(Hex("#38bdff"), 0.86f);
        private static readonly Color[] Paints = { Hex("#4ce8a8"), Hex("#ffd21f"), Hex("#ff5fa8"), Hex("#29c7ff") };
        /// <summary>En affrontement, la peinture alliée reste froide et celle d'en face est chaude.</summary>
        private static readonly Color[] Cold = { Hex("#4ce8a8"), Hex("#29c7ff"), Hex("#5f8bff") }, Hot = { Hex("#ff4a5f"), Hex("#ff7a3a"), Hex("#ff3f8f") };
        private static readonly Color HotRain = Clear(Hex("#ff5f86"), 0.86f);
        private static readonly Color Venom = Hex("#8a2be2"), Danger = Hex("#ff2b5e"), Rim = Hex("#fff3c4");

        private readonly Hunt hunt;
        private readonly List<Ball> marbles = new List<Ball>(), spits = new List<Ball>();
        private readonly List<Mark> puddles = new List<Mark>(), paints = new List<Mark>(), landings = new List<Mark>();
        private readonly Func<Ball> newMarble, newSpit;
        private readonly Func<int, Mark> newPuddle, newPaint, newLanding;
        private readonly Mark lane, sweep;
        private readonly List<Mark> rounds = new List<Mark>(), lanes = new List<Mark>();
        private readonly Func<int, Mark> newRound, newLane;
        private const float EmberHeight = 16, EmberDrift = 5, EmberSlack = 0.06f;
        private readonly List<Ball> embers = new List<Ball>();
        private readonly Func<Ball> newEmber;
        private readonly Transform[] doors = new Transform[Versus.Sides];
        private readonly float[] doorY = new float[Versus.Sides];

        private sealed class Ball
        {
            public GameObject Go;
            public Transform T;
            public Material Look;
            public TrailRenderer Trail;
        }

        public Things(Hunt hunt, Library look, Transform parent, Mesh doorMesh)
        {
            this.hunt = hunt;
            var kit = new MeshKit();
            Props.Marble(kit);
            Mesh marble = kit.Build("Bille");
            var splats = new Mesh[Splats];
            for (int i = 0; i < Splats; i++) splats[i] = FlatShapes.Splat(i * 5 + 1);
            Mesh disc = FlatShapes.Disc();
            var hot = new MeshKit();
            Color core = Hex("#fff13a"), skin = Hex("#ff5a1f");
            hot.Blob(Vector3.zero, Vector3.one * 0.62f, (u, v, p) => Mathf.Sin(p.x * 13 + Mathf.Sin(p.y * 9) * 2) > 0.2f ? core : skin, 1, 0.22f, 4, 18);
            Mesh coal = hot.Build("Braise");
            newEmber = () =>
            {
                Ball ball = MakeBall(coal, look, parent, "Braise", 0.3f);
                ball.Trail.startWidth = 1;
                ball.Trail.endWidth = 0;
                ball.Trail.startColor = Clear(core, 0.8f);
                ball.Trail.endColor = Clear(skin, 0);
                ball.Go.SetActive(false);
                return ball;
            };
            newMarble = () => MakeBall(marble, look, parent, "Bille", 0.14f);
            newSpit = () => MakeBall(marble, look, parent, "Crachat", 0.3f);
            newPuddle = i => new Mark(parent, look.puddle, splats[i % Splats], Clear(Venom, 0.94f), null, 2);
            newPaint = i => new Mark(parent, look.puddle, splats[i % Splats], Clear(Paints[i % Paints.Length], 0.94f), null, 1);
            newLanding = _ => new Mark(parent, look.mark, disc, Clear(Danger, 0.5f), Rim, 4);
            Mesh strip = FlatShapes.Lane();
            newRound = i => new Mark(parent, look.mark, disc, Clear(Danger, 0.5f), Rim, 4);
            newLane = i => new Mark(parent, look.mark, strip, Clear(Danger, 0.5f), Rim, 4);
            lane = new Mark(parent, look.mark, strip, Clear(Danger, 0.55f), Rim, 4);
            sweep = new Mark(parent, look.mark, FlatShapes.Fan((float)Config.Lizard.SweepHalf), Clear(Danger, 0.55f), Rim, 4);
            for (int i = 0; i < doors.Length; i++)
            {
                Material gear = look.heroes[(int)HeroId.Roz].gear;
                if (hunt.Versus != null && i != (hunt.Player?.Side ?? 0))
                {
                    gear = new Material(gear);
                    gear.SetColor(TeamId, Goals.Theirs);
                }
                doors[i] = World.Solid("Portière plantée", doorMesh, gear, parent).transform;
                doors[i].gameObject.SetActive(false);
            }
        }

        public static Color Clear(Color c, float alpha)
        {
            c.a = alpha;
            return c;
        }

        private static Ball MakeBall(Mesh mesh, Library look, Transform parent, string name, float trail)
        {
            var ball = new Ball { Look = new Material(look.paint) };
            ball.Go = World.Solid(name, mesh, ball.Look, parent);
            ball.T = ball.Go.transform;
            ball.Trail = ball.Go.AddComponent<TrailRenderer>();
            ball.Trail.sharedMaterial = look.trail;
            ball.Trail.time = trail;
            ball.Trail.minVertexDistance = 0.15f;
            ball.Trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ball;
        }

        public void Tick(float dt, float time)
        {
            Marbles();
            Spit();
            Grounds(time);
            Blows();
            if (hunt.Foe) Warnings();
            for (int i = 0; i < doors.Length; i++) Door(i, dt);
        }

        private void Marbles()
        {
            Fit(marbles, hunt.Marbles.Count, newMarble);
            for (int i = 0; i < hunt.Marbles.Count; i++)
            {
                Marble m = hunt.Marbles[i];
                bool lucky = m.Lucky != null;
                Show(marbles[i], At(m, MarbleY), (float)m.R * (lucky ? 1.5f : 1.1f + m.Bounces * 0.28f), lucky ? Rebounds[2] : Goals.Rival(hunt, m.Owner) ? Goals.Theirs : Rebounds[Mathf.Min(3, m.Bounces)]);
            }
        }

        private void Spit()
        {
            Fit(spits, hunt.Spits.Count, newSpit);
            for (int i = 0; i < hunt.Spits.Count; i++)
            {
                Spit s = hunt.Spits[i];
                float k = Mathf.Clamp01((float)(s.T / s.Flight));
                Vector3 at = Vector3.Lerp(At(s.From, 1.6f), At(s, 0.2f), k) + Vector3.up * (SpitArc * 4 * k * (1 - k));
                Show(spits[i], at, 0.55f, Venom);
                Mark mark = Get(landings, i, newLanding);
                mark.Fill = k;
                mark.Place(At(s, 0.09f), Quaternion.identity, Vector3.one * (float)Config.Lizard.SpitRadius);
            }
            for (int i = hunt.Spits.Count; i < landings.Count; i++) landings[i].Visible = false;
        }

        private void Grounds(float time)
        {
            for (int i = 0; i < hunt.Puddles.Count; i++)
            {
                Puddle p = hunt.Puddles[i];
                float r = (float)p.R * Spread(p.T, Config.Lizard.Puddle) * (1 + Mathf.Sin(time * 5 + i) * 0.03f);
                Get(puddles, i, newPuddle).Place(At(p, 0.07f + i * 0.002f), Quaternion.Euler(0, (float)p.X * 90, 0), Vector3.one * r);
            }
            for (int i = hunt.Puddles.Count; i < puddles.Count; i++) puddles[i].Visible = false;
            for (int i = 0; i < hunt.Paints.Count; i++)
            {
                Paint p = hunt.Paints[i];
                Mark mark = Get(paints, i, newPaint);
                bool rain = p.Owner != null && p.Owner.Id == HeroId.Mizzle;
                bool rival = Goals.Rival(hunt, p.Owner);
                Color[] tones = hunt.Versus == null ? Paints : rival ? Hot : Cold;
                mark.Colour = rain ? rival ? HotRain : Rain : Clear(tones[Mathf.Abs((int)(p.X * 7 + p.Z * 13)) % tones.Length], 0.94f);
                mark.Place(At(p, 0.055f + i * 0.0015f), Quaternion.Euler(0, rain ? i * 40 : (float)p.X * 170, 0), Vector3.one * ((float)p.R * 1.12f * (rain && !p.Revives ? 1 : Spread(p.T, p.Duration))));
            }
            for (int i = hunt.Paints.Count; i < paints.Count; i++) paints[i].Visible = false;
        }

        /// <summary>S'étale vite, puis se rétracte à la fin de sa vie.</summary>
        private static float Spread(double t, double life) => Mathf.Clamp01((float)t * 5) * Mathf.Clamp01((float)(life - t) * 2.5f) + 0.01f;

        private void Blows()
        {
            int circles = 0, strips = 0;
            int fires = 0;
            foreach (Blow b in hunt.Blows)
            {
                if (Ember(b)) Fall(Ember(fires++), b);
                Mark mark = b.Lane ? Get(lanes, strips++, newLane) : Get(rounds, circles++, newRound);
                mark.Fill = (float)b.Ripeness;
                mark.Place(At(b, 0.1f), Facing(b.Angle), b.Lane ? new Vector3((float)b.R, 1, (float)b.Length) : Vector3.one * (float)b.R);
            }
            for (int i = fires; i < embers.Count; i++) embers[i].Go.SetActive(false);
            for (int i = circles; i < rounds.Count; i++) rounds[i].Visible = false;
            for (int i = strips; i < lanes.Count; i++) lanes[i].Visible = false;
        }

        /// <summary>Vrai pour une braise de l'aléa ; le serveur n'envoie que la forme du coup, d'où le rayon.</summary>
        private bool Ember(Blow b) => hunt.Rules.Hazard == Hazard.Embers && !b.Lane && Math.Abs(b.R - Climate.EmberRadius) < EmberSlack;

        private static void Fall(Ball ball, Blow b)
        {
            float left = 1 - (float)b.Ripeness;
            ball.T.localPosition = At(b, 0.5f) + new Vector3(EmberDrift, EmberHeight, 0) * left;
            ball.T.localRotation = Quaternion.Euler(left * 700, left * 420, 0);
        }

        private Ball Ember(int i)
        {
            while (embers.Count <= i) embers.Add(newEmber());
            Ball ball = embers[i];
            if (ball.Go.activeSelf) return ball;
            ball.Go.SetActive(true);
            ball.Trail.Clear();
            return ball;
        }

        private void Warnings()
        {
            Lizard lizard = hunt.Lizard;
            LizardAttack a = lizard.State == LizardState.Attack ? lizard.Attack : null;
            bool ready = a != null && !a.Released;
            float fill = ready ? Mathf.Clamp01((float)(a.T / a.Windup)) : 0;
            if (ready && a.Kind == AttackKind.Charge)
            {
                lane.Fill = fill;
                lane.Place(At(lizard, 0.1f), Facing(a.Angle), new Vector3((float)a.Half + 0.5f, 1, (float)a.Reach + 2.5f));
            }
            else lane.Visible = false;
            if (ready && a.Kind == AttackKind.Sweep)
            {
                sweep.Fill = fill;
                sweep.Place(At(lizard, 0.1f), Facing(lizard.Angle + Math.PI), Vector3.one * (float)a.Radius);
            }
            else sweep.Visible = false;
        }

        private void Door(int side, float dt)
        {
            Door d = hunt.Doors[side];
            Transform door = doors[side];
            if (d == null)
            {
                if (door.gameObject.activeSelf) door.gameObject.SetActive(false);
                return;
            }
            if (!door.gameObject.activeSelf)
            {
                doorY[side] = DoorDrop;
                door.gameObject.SetActive(true);
            }
            doorY[side] = Mathf.Lerp(doorY[side], 0, Damp(18, dt));
            door.SetPositionAndRotation(At(d, doorY[side]), Facing(d.Angle));
        }

        private static void Show(Ball ball, Vector3 at, float size, Color colour)
        {
            bool fresh = !ball.Go.activeSelf;
            ball.T.localPosition = at;
            ball.T.localScale = Vector3.one * size;
            ball.Look.SetColor(ColourId, colour);
            if (!fresh) return;
            ball.Go.SetActive(true);
            ball.Trail.Clear();
            ball.Trail.startWidth = size * 2.4f;
            ball.Trail.endWidth = 0;
            ball.Trail.startColor = Clear(colour, 0.95f);
            ball.Trail.endColor = Clear(colour, 0);
        }

        private static void Fit(List<Ball> balls, int count, Func<Ball> make)
        {
            while (balls.Count < count)
            {
                balls.Add(make());
                balls[balls.Count - 1].Go.SetActive(false);
            }
            for (int i = count; i < balls.Count; i++)
                if (balls[i].Go.activeSelf) balls[i].Go.SetActive(false);
        }

        private static Mark Get(List<Mark> marks, int i, Func<int, Mark> make)
        {
            while (marks.Count <= i) marks.Add(make(marks.Count));
            return marks[i];
        }
    }
}
