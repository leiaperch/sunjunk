using System.Collections.Generic;
using Coop.Sim;
using UnityEngine;
using EventType = Coop.Sim.EventType;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>Ce que chaque bricolage laisse voir : éclats sur l'instant, objets portés en continu.</summary>
    public sealed class TinkerView
    {
        private const int Bubbles = 10, Rays = 28, Bits = 5, Lamps = 2, Blisters = 14, BoltParts = 5, MostPlates = 5, PrismKind = 18, HeroCount = 8;
        private const float RayHigh = 1.15f, CloudHigh = 2.5f, CanopyLift = 0.95f, OrbitWide = 1.75f, OrbitTurn = 3.6f, PlateWide = 0.62f, BagTime = 1.5f, FrostTime = 1.2f, EmberTime = 0.85f, BlisterEvery = 0.06f, BlisterTime = 0.75f, Spacing = 0.05f;
        private static readonly Color[] Ice = Effects.Tints("#ffffff", "#bff2ff", "#6fd8ff"), Fire = Effects.Tints("#ff5a1f", "#ffb01f", "#fff0a0"), Rust = Effects.Tints("#ff8a1f", "#ffd23a", "#c9d3e6"),
            Party = Effects.Tints("#ff3f8f", "#29c7ff", "#ffd21f", "#4ce8a8", "#a06bff"), Air = Effects.Tints("#ffffff", "#e6f6ff", "#ffd9ec"), Goo = Effects.Tints("#ff5fa8", "#ff9fd0", "#4ce8a8"),
            Meat = Effects.Tints("#ff5a6a", "#ffb0a0", "#fff0d8");
        private static readonly string[] Split = { "#ff3f6a", "#29c7ff", "#7dff5a" };

        /// <summary>Boule ou lueur qui grossit puis se dissipe.</summary>
        private struct Bubble
        {
            public Volume Body;
            public Vector3 At;
            public Color Colour;
            public float From, To, Age, Life, Flat;
            public Transform Follow;
        }

        private struct Ray
        {
            public Volume Body;
            public Vector3 From, To;
            public Color Colour;
            public float Wide, Age, Life;
        }

        private struct Blister
        {
            public Volume Body;
            public Vector3 At;
            public float Size, Age;
            public Color Colour;
        }

        /// <summary>Objets portés par un champion tant qu'il a le bricolage.</summary>
        private sealed class Worn
        {
            public Transform[] Bits, Plates;
            public Volume[] Lamps;
            public Volume Pool, Bag;
            public Transform Canopy;
            public float BagLeft, Beat;
        }

        private readonly Hunt hunt;
        private readonly HeroPuppet[] heroes;
        private readonly Effects fx;
        private readonly Worn[] worn;
        private readonly Bubble[] domes = new Bubble[Bubbles], glows = new Bubble[Bubbles];
        private readonly Ray[] rays = new Ray[Rays];
        private readonly Blister[] blisters = new Blister[Blisters];
        private int nextDome, nextGlow, nextRay, nextBlister;
        private float time, brew;
        /// <summary>Dernier instant de chaque effet, pour espacer ceux qui se répètent.</summary>
        private readonly float[] lately = new float[HeroCount * Tinkers.PerHero];

        public TinkerView(Hunt hunt, HeroPuppet[] heroes, Library look, Transform parent, Effects fx)
        {
            this.hunt = hunt;
            this.heroes = heroes;
            this.fx = fx;
            worn = new Worn[heroes.Length];
            if (hunt.Versus != null) return;
            Mesh ball = GlowShapes.Ball(18), square = GlowShapes.Square(), tube = GlowShapes.Tube(), small = GlowShapes.Ball(10);
            for (int i = 0; i < Bubbles; i++)
            {
                domes[i].Body = new Volume(parent, look.energy, ball, -8).Set("_Boil", 0.05f).Set("_Soft", 0.9f).Set("_White", 0.35f).Set("_Cover", 0.35f);
                glows[i].Body = new Volume(parent, look.glow, square, -90).Set("_Pull", 0).Set("_Core", 0).Set("_Cover", 0.45f);
            }
            for (int i = 0; i < Rays; i++) rays[i].Body = new Volume(parent, look.energy, tube, 3).Set("_Soft", 0.6f).Set("_White", 1.5f).Set("_Boil", 0.12f).Set("_Flow", 20);
            for (int i = 0; i < Blisters; i++) blisters[i].Body = new Volume(parent, look.liquid, small);
            for (int i = 0; i < heroes.Length; i++) worn[i] = Dress(heroes[i].Id, look, parent, ball, square);
        }

        private static Worn Dress(HeroId id, Library look, Transform parent, Mesh ball, Mesh square)
        {
            var w = new Worn();
            switch (id)
            {
                case HeroId.Magpie:
                    var junk = new MeshKit();
                    Props.Scrap(junk);
                    Mesh gear = junk.Build("Ferraille en orbite");
                    w.Bits = Many(gear, look.paint, parent, Bits);
                    w.Plates = Many(PlateMesh(), look.paint, parent, MostPlates);
                    break;
                case HeroId.Roz:
                    w.Lamps = new Volume[Lamps];
                    Mesh cone = Cone();
                    for (int i = 0; i < Lamps; i++) w.Lamps[i] = new Volume(parent, look.energy, cone, -6).Set("_Boil", 0).Set("_Soft", 1).Set("_White", 0.5f).Set("_Cover", 0.12f);
                    w.Pool = Lying(look, parent, square);
                    w.Bag = new Volume(parent, look.liquid, ball).Set("_Clear", 0.95f);
                    break;
                case HeroId.Mizzle:
                    w.Pool = Lying(look, parent, square);
                    w.Canopy = World.Solid("Parapluie", Canopy(), look.paint, parent).transform;
                    w.Canopy.gameObject.SetActive(false);
                    break;
                case HeroId.Glare:
                    w.Pool = new Volume(parent, look.energy, ball, 1).Set("_Boil", 0.16f).Set("_Soft", 0.5f).Set("_White", 1.2f);
                    break;
            }
            return w;
        }

        private static Volume Lying(Library look, Transform parent, Mesh square) =>
            new Volume(parent, look.glow, square, -110).Set("_Pull", 0).Set("_Core", 0).Set("_Cover", 0.4f);

        private static Transform[] Many(Mesh mesh, Material material, Transform parent, int many)
        {
            var all = new Transform[many];
            for (int i = 0; i < many; i++)
            {
                all[i] = World.Solid(mesh.name, mesh, material, parent).transform;
                all[i].gameObject.SetActive(false);
            }
            return all;
        }

        /// <summary>Cône de lumière couché sur Z, long de 1, large de 1 au bout.</summary>
        private static Mesh Cone()
        {
            var kit = new MeshKit();
            kit.Patch((u, v) =>
            {
                float a = u * Mathf.PI * 2, r = Mathf.Lerp(0.12f, 1, v);
                return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.55f, v);
            }, (u, v, p) => Color.Lerp(Color.white, new Color(1, 0.8f, 0.4f), v), 20, 10, true);
            return kit.Build("Phare");
        }

        /// <summary>Tôle bombée aux bords arrondis.</summary>
        private static Mesh PlateMesh()
        {
            var kit = new MeshKit();
            kit.Blob(Vector3.zero, new Vector3(0.34f, 0.42f, 0.07f), MeshKit.Rise(Hex("#7f8fb8"), Hex("#e6eeff"), -0.4f, 0.4f), 0.45f, 0.05f, 3, 12);
            kit.Blob(new Vector3(0.18f, 0.24f, 0.07f), Vector3.one * 0.05f, MeshKit.Flat(Hex("#ffd23a")), 1, 0, 0, 6);
            kit.Blob(new Vector3(-0.18f, -0.24f, 0.07f), Vector3.one * 0.05f, MeshKit.Flat(Hex("#ffd23a")), 1, 0, 0, 6);
            return kit.Build("Tôle");
        }

        /// <summary>Toile de parapluie à huit quartiers creusés entre les baleines, et sa pointe.</summary>
        private static Mesh Canopy()
        {
            const int Panels = 8;
            Color[] tones = { Hex("#ff4f9a"), Hex("#ffd21f") };
            var kit = new MeshKit();
            kit.Patch((u, v) =>
            {
                float a = u * Mathf.PI * 2, rib = Mathf.Abs(Mathf.Cos(a * Panels / 2f)), r = Mathf.Sin(v * 1.35f) * (0.9f + 0.1f * rib);
                return new Vector3(Mathf.Cos(a) * r, Mathf.Cos(v * 1.35f) * 0.62f - v * v * 0.1f * (1 - rib), Mathf.Sin(a) * r);
            }, (u, v, p) => tones[Mathf.FloorToInt(u * Panels + 0.5f) % 2] * (0.82f + 0.18f * (1 - v)), 64, 14, true);
            kit.Blob(new Vector3(0, 0.68f, 0), new Vector3(0.05f, 0.14f, 0.05f), MeshKit.Flat(Hex("#fff6e0")), 1, 0, 0, 8);
            return kit.Build("Parapluie");
        }

        public void React(in SimEvent e)
        {
            if (hunt.Versus != null) return;
            if (e.Type == EventType.Tinker) Taken(e);
            else if (e.Type == EventType.Trick) Play(e, At(new Vec(e.X, e.Z)), (float)e.Angle, (float)e.Radius);
        }

        /// <summary>Le bricolage choisi se monte sur le champion.</summary>
        private void Taken(in SimEvent e)
        {
            Vector3 at = At(new Vec(e.X, e.Z)), heart = at + Vector3.up * 1.4f;
            fx.Gather(heart, 26, 3.4f, Party);
            fx.Flash(at, "#ffd21f", e.Flag ? 4.2f : 3, 1.4f);
            fx.Ring(at, 3.2f, "#ffd21f", 0.45f);
            if (e.Flag) fx.Ring(at, 4.6f, "#c9f53a", 0.55f, 0.3f);
            fx.Pieces(at, 12, Rust, 0.3f, 5, 11, 1);
            fx.Sparkle(at, 14, 10, 1.6f);
            heroes[e.Index].Flash(Hex("#ffd21f"), 0.6f);
        }

        private void Play(in SimEvent e, Vector3 at, float angle, float radius)
        {
            int kind = (int)e.Hero * Tinkers.PerHero + e.Index;
            if (time - lately[kind] < Spacing && kind != PrismKind) return;
            lately[kind] = time;
            switch (kind)
            {
                case 0: Chime(at, angle, radius); break;
                case 1: fx.Embers(at, 5, new Effects.Spray { Colours = Fire, Size = 0.24f, Speed = 4, Up = 5, Y = 0.4f, Life = 0.4f }); break;
                case 2: Airbag(e, at, radius); break;
                case 3: Explode(at, radius, "#ff8a1f", Rust); break;
                case 4: Sparks(at, radius); break;
                case 5: fx.Sparkle(at, 8, 9, 1.2f); break;
                case 6: fx.Flash(at, "#ff4f9a", 1.5f, 0.9f); fx.Throw(at, 8, new Effects.Spray { Colours = Goo, Size = 0.24f, Speed = 5, Up = 5, Y = 0.9f, Wet = true, Life = 0.4f }); break;
                case 7: Firework(at, radius); break;
                case 8: fx.Flash(at, "#29c7ff", 1.2f, 0.9f); Whirl(at, angle); break;
                case 9: Jump(at, radius); break;
                case 11: Dried(at, radius); break;
                case 12: Dome(at, radius, "#ff4f9a", 0.34f); fx.Ring(at, radius, "#ff4f9a", 0.36f); fx.Flash(at, "#ffb3d6", 2, 1.1f); break;
                case 13: fx.Flash(at + Direction(angle), "#ffd23a", 2, 1); fx.Sparkle(at, 9, 13, 0.7f); fx.Ring(at, radius, "#29c7ff", 0.25f, 0.6f); break;
                case 14: Gust(at, radius); break;
                case 15: Sand(at, radius); break;
                case 16: Claw(at, angle); break;
                case 17: Bite(at); break;
                case PrismKind: Prism(at, angle, radius); break;
                case 19: Ember(at, radius); break;
                case 22: Bolt(at, radius); break;
                case 23: Hail(at, radius); break;
            }
        }

        private void Chime(Vector3 at, float angle, float radius)
        {
            fx.Flash(at, "#ffd23a", 2.8f, 1.4f);
            Dome(at, radius, "#ffd23a", 0.32f);
            for (int i = 0; i < 3; i++) fx.Ring(at + Direction(angle) * (0.5f * i), radius * (0.55f + 0.3f * i), i == 1 ? "#fff3c4" : "#ffb01f", 0.26f + 0.1f * i, 0.4f);
            fx.Sparkle(at, 12, 14, 1.4f);
        }

        private void Airbag(in SimEvent e, Vector3 at, float radius)
        {
            int who = Near(HeroId.Roz, at);
            if (who >= 0) worn[who].BagLeft = BagTime;
            fx.Flash(at, "#ffffff", 4, 1.2f);
            fx.Ring(at, radius, "#ffffff", 0.4f);
            fx.Throw(at, 30, new Effects.Spray { Colours = Air, Size = 0.8f, Speed = 9, Up = 4 });
        }

        private void Explode(Vector3 at, float radius, string colour, Color[] bits)
        {
            Dome(at, radius, colour, 0.26f);
            fx.Flash(at, "#ffd23a", radius * 1.7f, 0.9f);
            fx.Ring(at, radius, colour, 0.34f);
            fx.Pieces(at, 14, bits, 0.36f, 10, 10, 0.8f);
            fx.Throw(at, 8, new Effects.Spray { Size = 0.8f, Speed = 5, Up = 5 });
            Glow(at, radius * 1.3f, colour, 0.4f);
        }

        private void Sparks(Vector3 at, float radius)
        {
            for (int i = 0; i < 3; i++) fx.Embers(at + Direction(time * OrbitTurn + i * 2.1f) * radius * 0.8f, 2, new Effects.Spray { Colours = Rust, Size = 0.2f, Speed = 7, Up = 3, Y = 1, Life = 0.22f });
        }

        private void Firework(Vector3 at, float radius)
        {
            Dome(at, radius, "#ff3f8f", 0.24f);
            fx.Flash(at, "#ffffff", 2.6f, 1.1f);
            fx.Embers(at, 26, new Effects.Spray { Colours = Party, Size = 0.3f, Speed = 13, Up = 11, Y = 1, Life = 0.5f });
            fx.Ring(at, radius, "#29c7ff", 0.3f, 0.35f);
        }

        /// <summary>Étincelles en spirale là où la bille fait demi-tour.</summary>
        private void Whirl(Vector3 at, float angle)
        {
            for (int i = 0; i < 6; i++) fx.Embers(at + Direction(angle + i) * (0.25f + 0.1f * i), 1, new Effects.Spray { Colours = Ice, Size = 0.24f, Speed = 8, Up = 2, Y = 0.9f, Life = 0.3f, Angle = angle + i + 1.4f, Spread = 0.2f });
        }

        private void Jump(Vector3 at, float radius)
        {
            Blow(at, radius, Goo[Random.Range(0, Goo.Length)]);
            fx.Ring(at, radius * 1.5f, "#ff5fa8", 0.3f, 0.4f);
            fx.Throw(at, 9, new Effects.Spray { Colours = Goo, Size = 0.34f, Speed = 3, Up = 12, Wet = true });
        }

        private void Dried(Vector3 at, float radius)
        {
            fx.Flash(at, "#ffffff", 2.2f, 0.6f);
            fx.Ring(at, radius, "#4ce8a8", 0.4f);
            fx.Ring(at, radius * 0.7f, "#ffd21f", 0.32f, 0.4f);
            fx.Pieces(at, 18, Effects.Paints, 0.34f, 8, 11, 0.3f);
            fx.Throw(at, 14, new Effects.Spray { Colours = Party, Size = 0.3f, Speed = 7, Up = 8, Wet = true });
        }

        private void Gust(Vector3 at, float radius)
        {
            Dome(at, radius, "#bfe9ff", 0.45f);
            fx.Ring(at, radius, "#ffffff", 0.45f);
            fx.Ring(at, radius * 0.65f, "#ff9fc8", 0.36f, 0.4f);
            fx.Throw(at, 34, new Effects.Spray { Colours = Air, Size = 1, Speed = 13, Up = 4 });
        }

        private void Sand(Vector3 at, float radius)
        {
            fx.Throw(at, 12, new Effects.Spray { Size = 0.8f, Speed = 6, Up = 10 });
            fx.Ring(at, radius, "#ffd79a", 0.3f, 0.45f);
            fx.Embers(at, 5, new Effects.Spray { Colours = Ice, Size = 0.24f, Speed = 6, Up = 8, Life = 0.35f });
        }

        /// <summary>Deux griffures croisées sur une proie affaiblie.</summary>
        private void Claw(Vector3 at, float angle)
        {
            Vector3 side = Direction(angle + Mathf.PI / 2), high = at + Vector3.up * 1.2f;
            for (int i = -1; i <= 1; i++) Line(high + side * (0.3f * i - 0.6f) + Vector3.up * 0.9f, high + side * (0.3f * i + 0.6f) - Vector3.up * 0.7f, "#ff2b5e", 0.09f, 0.2f);
            fx.Embers(at, 6, new Effects.Spray { Colours = Meat, Size = 0.24f, Speed = 9, Up = 4, Y = 1.2f, Life = 0.3f });
        }

        private void Bite(Vector3 at)
        {
            fx.Gather(at + Vector3.up * 1.4f, 14, 2.4f, Meat);
            fx.Ring(at, 1.6f, "#7dff5a", 0.35f, 0.4f);
            fx.Mend(at);
        }

        private void Prism(Vector3 at, float angle, float reach)
        {
            Vector3 from = at + Vector3.up * RayHigh, way = Direction(angle), side = Direction(angle + Mathf.PI / 2) * 0.1f;
            for (int i = 0; i < Split.Length; i++) Line(from, from + way * reach + side * (i - 1), Split[i], 0.075f, 0.2f);
            fx.Embers(at + way * reach, 2, new Effects.Spray { Colours = Party, Size = 0.22f, Speed = 6, Y = RayHigh, Life = 0.22f });
        }

        private void Ember(Vector3 at, float radius)
        {
            Glow(at, radius * 1.4f, "#ff5a1f", EmberTime);
            fx.Flames(at + Vector3.up * 0.2f, radius * 0.7f, 10, Fire);
            fx.Embers(at, 12, new Effects.Spray { Colours = Fire, Size = 0.28f, Speed = 3, Up = 10, Life = 0.6f });
        }

        /// <summary>Éclair en zigzag du nuage jusqu'à la cible, avec deux branches.</summary>
        private void Bolt(Vector3 at, float radius)
        {
            int who = Near(HeroId.Mizzle, at);
            Paint cloud = who < 0 ? null : hunt.Heroes[who].Overhead;
            Vector3 from = (cloud == null ? at : At(cloud.Position)) + Vector3.up * CloudHigh, last = from, end = at + Vector3.up * 0.2f;
            for (int i = 1; i <= BoltParts; i++)
            {
                Vector3 next = Vector3.Lerp(from, end, i / (float)BoltParts) + (i < BoltParts ? Random.insideUnitSphere * 0.55f : Vector3.zero);
                Line(last, next, "#ffe94a", 0.12f, 0.24f);
                if (i == 2 || i == 3) Line(next, next + Random.insideUnitSphere * 0.9f + Vector3.down * 0.4f, "#bfe9ff", 0.06f, 0.18f);
                last = next;
            }
            fx.Flash(at, "#fff6a0", 2.6f, 0.7f);
            fx.Ring(at, radius, "#ffe94a", 0.28f, 0.5f);
            fx.Sparkle(at, 12, 15, 0.5f);
            Glow(at, radius * 2.2f, "#ffe94a", 0.3f);
        }

        private void Hail(Vector3 at, float radius)
        {
            Glow(at, radius * 1.3f, "#6fd8ff", FrostTime);
            fx.Hail(at, 16, radius * 0.8f, Ice);
            fx.Ring(at, radius, "#bff2ff", 0.4f);
            fx.Pieces(at, 12, Ice, 0.32f, 5, 8, 0.4f);
        }

        private void Dome(Vector3 at, float radius, string colour, float life) =>
            Grow(domes, ref nextDome, at + Vector3.up * 0.3f, radius * 0.25f, radius, colour, life);

        private void Glow(Vector3 at, float radius, string colour, float life) => Grow(glows, ref nextGlow, at, radius * 0.7f, radius, colour, life);

        private static void Grow(Bubble[] all, ref int next, Vector3 at, float from, float to, string colour, float life)
        {
            ref Bubble b = ref all[next];
            next = (next + 1) % all.Length;
            b.At = at;
            b.From = from;
            b.To = to;
            b.Colour = Hex(colour).linear;
            b.Age = 0;
            b.Life = life;
        }

        private void Line(Vector3 from, Vector3 to, string colour, float wide, float life)
        {
            ref Ray r = ref rays[nextRay];
            nextRay = (nextRay + 1) % Rays;
            r.From = from;
            r.To = to;
            r.Colour = Hex(colour).linear;
            r.Wide = wide;
            r.Age = 0;
            r.Life = life;
        }

        private void Blow(Vector3 at, float size, Color colour)
        {
            ref Blister b = ref blisters[nextBlister];
            nextBlister = (nextBlister + 1) % Blisters;
            b.At = at;
            b.Size = size;
            b.Colour = colour;
            b.Age = 0.0001f;
        }

        public void Tick(float dt)
        {
            if (hunt.Versus != null) return;
            time += dt;
            for (int i = 0; i < Bubbles; i++)
            {
                Swell(ref domes[i], dt, false);
                Swell(ref glows[i], dt, true);
            }
            for (int i = 0; i < Rays; i++) Fade(ref rays[i], dt);
            for (int i = 0; i < Blisters; i++) Puff(ref blisters[i], dt);
            brew -= dt;
            bool boil = brew <= 0;
            if (boil) brew = BlisterEvery;
            for (int i = 0; i < worn.Length; i++) Wear(hunt.Heroes[i], heroes[i], worn[i], boil, dt);
        }

        private static void Swell(ref Bubble b, float dt, bool lying)
        {
            if (b.Life <= 0) return;
            b.Age += dt;
            float k = b.Age / b.Life;
            if (k >= 1)
            {
                b.Life = 0;
                b.Body.Visible = false;
                return;
            }
            Color c = b.Colour;
            c.a = lying ? (1 - k) * 0.8f : 1 - k * k;
            b.Body.Colour = c;
            b.Body.Place(lying ? new Vector3(b.At.x, 0.06f, b.At.z) : b.At, lying ? Quaternion.Euler(90, 0, 0) : Quaternion.identity, Vector3.one * Mathf.Lerp(b.From, b.To, 1 - (1 - k) * (1 - k)));
        }

        private static void Fade(ref Ray r, float dt)
        {
            if (r.Life <= 0) return;
            r.Age += dt;
            float k = r.Age / r.Life, length = Vector3.Distance(r.From, r.To);
            if (k >= 1 || length < 0.01f)
            {
                r.Life = 0;
                r.Body.Visible = false;
                return;
            }
            r.Body.Colour = r.Colour;
            float wide = r.Wide * (1 - k * k);
            r.Body.Place(r.From, Quaternion.LookRotation(r.To - r.From), new Vector3(wide, wide, length));
        }

        /// <summary>Cloque de peinture : elle enfle, s'étire puis crève.</summary>
        private void Puff(ref Blister b, float dt)
        {
            if (b.Age <= 0) return;
            b.Age += dt;
            float k = b.Age / BlisterTime;
            if (k >= 1)
            {
                b.Age = 0;
                b.Body.Visible = false;
                return;
            }
            float swell = Mathf.Sin(Mathf.Sqrt(k) * Mathf.PI) * b.Size;
            b.Body.Colour = b.Colour;
            b.Body.Place(b.At, Quaternion.identity, new Vector3(swell * 0.8f, swell * (0.5f + 0.6f * k), swell * 0.8f));
        }

        private void Wear(Hero hero, HeroPuppet puppet, Worn w, bool boil, float dt)
        {
            Vector3 at = puppet.Root.position;
            switch (hero.Id)
            {
                case HeroId.Magpie: Junk(hero, at, w); break;
                case HeroId.Roz: Car(hero, at, w, dt); break;
                case HeroId.Mizzle: Umbrella(hero, w); break;
                case HeroId.Glare: Flask(hero, puppet, w); break;
                case HeroId.Drip: if (boil && hero.Trick(1) > 0) Boil(hero); break;
                case HeroId.Bumper: if (boil && hero.Up && hero.Trick(1) > 0 && hero.Scrap > 0 && hero.Speed > 1) fx.Embers(at, 1, new Effects.Spray { Colours = Party, Size = 0.26f, Speed = 5, Up = 2, Y = 0.3f, Life = 0.35f, Angle = (float)hero.Angle + Mathf.PI, Spread = 1 }); break;
            }
        }

        private void Junk(Hero hero, Vector3 at, Worn w)
        {
            int level = hero.Up ? hero.Trick(1) : 0, turning = level == 0 ? 0 : 3 + level, plates = hero.Up && hero.Trick(2) > 0 ? Mathf.Min(hero.Scrap, MostPlates) : 0;
            for (int i = 0; i < w.Bits.Length; i++)
            {
                w.Bits[i].gameObject.SetActive(i < turning);
                if (i >= turning) continue;
                float a = time * OrbitTurn * (0.8f + 0.3f * level) + i * Mathf.PI * 2 / turning;
                w.Bits[i].SetPositionAndRotation(at + Direction(a) * OrbitWide + Vector3.up * (0.85f + 0.2f * Mathf.Sin(time * 3 + i * 2)), Quaternion.Euler(time * 260 + i * 50, a * Mathf.Rad2Deg, i * 40));
                w.Bits[i].localScale = Vector3.one * 0.72f;
            }
            for (int i = 0; i < w.Plates.Length; i++)
            {
                w.Plates[i].gameObject.SetActive(i < plates);
                if (i >= plates) continue;
                float a = -time * 1.1f + i * Mathf.PI * 2 / plates;
                w.Plates[i].SetPositionAndRotation(at + Direction(a) * PlateWide + Vector3.up * (1.05f + 0.06f * Mathf.Sin(time * 2 + i)), Facing(a));
                w.Plates[i].localScale = Vector3.one * 0.62f;
            }
        }

        private void Car(Hero hero, Vector3 at, Worn w, float dt)
        {
            Door door = hero.Up && hero.Trick(1) > 0 ? hunt.Doors[hero.Side] : null;
            bool lit = door != null;
            for (int i = 0; i < Lamps; i++) w.Lamps[i].Visible = lit;
            w.Pool.Visible = lit;
            if (lit)
            {
                float angle = (float)door.Angle, reach = 4.6f, power = hero.Trick(1);
                Vector3 way = Direction(angle), side = Direction(angle + Mathf.PI / 2), foot = At(door.Position);
                var warm = new Color(1, 0.86f, 0.45f, 0.75f + 0.05f * Mathf.Sin(time * 30));
                for (int i = 0; i < Lamps; i++)
                {
                    w.Lamps[i].Colour = warm;
                    w.Lamps[i].Place(foot + side * (i == 0 ? -0.55f : 0.55f) + Vector3.up * 0.95f, Quaternion.LookRotation(way * reach + Vector3.down * 0.5f), new Vector3(1.1f + 0.3f * power, 1.1f, reach));
                }
                w.Pool.Colour = warm;
                Vector3 pool = foot + way * 2.9f;
                w.Pool.Place(new Vector3(pool.x, 0.06f, pool.z), Facing(angle) * Quaternion.Euler(90, 0, 0), new Vector3(2.8f, 3.2f, 1));
            }
            w.BagLeft = Mathf.Max(0, w.BagLeft - dt);
            w.Bag.Visible = w.BagLeft > 0;
            if (w.BagLeft <= 0) return;
            float age = BagTime - w.BagLeft, size = Mathf.Min(1, age * 9) * (1 + 0.18f * Mathf.Exp(-age * 5) * Mathf.Cos(age * 26)) * Mathf.Min(1, w.BagLeft * 6);
            w.Bag.Colour = new Color(1, 0.94f, 0.97f);
            w.Bag.Place(at + Vector3.up * 1.05f, Quaternion.identity, new Vector3(1.55f, 1.4f, 1.55f) * size);
        }

        private void Umbrella(Hero hero, Worn w)
        {
            Paint cloud = hero.Up && hero.Trick(0) > 0 ? hero.Overhead : null;
            w.Pool.Visible = cloud != null;
            w.Canopy.gameObject.SetActive(cloud != null);
            if (cloud == null) return;
            Vector3 at = At(cloud.Position), goal = at + Vector3.up * (CloudHigh + CanopyLift);
            float r = (float)cloud.R;
            w.Canopy.position = (w.Canopy.position - goal).sqrMagnitude > 25 ? goal : Vector3.Lerp(w.Canopy.position, goal, 0.16f);
            w.Canopy.rotation = Quaternion.Euler(6 * Mathf.Sin(time * 1.3f), time * 24, 5 * Mathf.Cos(time * 1.1f));
            w.Canopy.localScale = Vector3.one * Mathf.Clamp(r * 0.32f, 0.7f, 1.05f);
            w.Pool.Colour = new Color(0.16f, 0.3f, 0.95f, 0.75f);
            w.Pool.Place(new Vector3(at.x, 0.06f, at.z), Quaternion.Euler(90, 0, 0), Vector3.one * r * 1.25f);
        }

        /// <summary>Petite braise gardée près de la main, d'autant plus vive que le rayon est chaud.</summary>
        private void Flask(Hero hero, HeroPuppet puppet, Worn w)
        {
            bool lit = hero.Up && hero.Trick(2) > 0 && hero.Scrap > 0;
            w.Pool.Visible = lit;
            if (!lit) return;
            float heat = Mathf.Clamp01((float)hero.Scrap / (float)hero.Spec.Attack.MaxScrap);
            Vector3 at = puppet.Root.position + Direction((float)hero.Angle + 2.3f) * 0.85f + Vector3.up * (1.5f + 0.08f * Mathf.Sin(time * 4));
            var warm = Color.Lerp(new Color(1, 0.55f, 0.1f), new Color(1, 0.16f, 0.05f), heat);
            w.Pool.Colour = warm;
            w.Pool.Place(at, Quaternion.identity, Vector3.one * (0.13f + 0.17f * heat));
            warm.a = 0.5f * heat;
            fx.Shine(at, warm, 0.5f + 0.7f * heat);
        }

        /// <summary>La glu fait des cloques dans les flaques de son champion.</summary>
        private void Boil(Hero hero)
        {
            int many = 0;
            Paint chosen = null;
            for (int i = 0; i < hunt.Paints.Count; i++)
                if (hunt.Paints[i].Owner == hero && Random.Range(0, ++many) == 0) chosen = hunt.Paints[i];
            if (chosen == null) return;
            Vector2 spot = Random.insideUnitCircle * ((float)chosen.R * 0.75f);
            Blow(At(chosen.Position) + new Vector3(spot.x, 0.14f, spot.y), Random.Range(0.4f, 0.75f), Goo[Random.Range(0, 2)]);
        }

        private int Near(HeroId id, Vector3 at)
        {
            int best = -1;
            for (int i = 0; i < heroes.Length; i++)
                if (heroes[i].Id == id && (best < 0 || (heroes[i].Root.position - at).sqrMagnitude < (heroes[best].Root.position - at).sqrMagnitude)) best = i;
            return best;
        }
    }
}
