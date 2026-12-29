using System.Collections.Generic;
using Coop.Sim;
using UnityEngine;
using EventType = Coop.Sim.EventType;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>Effets d'une partie : fumée, gouttes, ferraille, étincelles, ondes, lames et éclats.</summary>
    public sealed class Effects
    {
        private struct Burst
        {
            public Vector3 At;
            public Color Colour;
            public float Size, T, Turn;
        }

        /// <summary>Réglage d'une gerbe. Angle nul : dans toutes les directions.</summary>
        public struct Spray
        {
            public float Size, Speed, Up, Life, Y, Spread;
            public float? Angle;
            public Color[] Colours;
            /// <summary>Gouttes brillantes au lieu de fumée.</summary>
            public bool Wet;
        }

        private enum Kind { Dust, Chip, Spark, Drop }

        private const int MostDust = 200, MostChips = 220, MostSparks = 260, MostWind = 64, MostBursts = 36, MostCoins = 70, MostDrops = 180, MostSpikes = 160, MostHalos = 90;
        private const float BurstLife = 0.34f, HaloLife = 0.6f, Bulk = 0.55f, FlashBulk = 0.62f, BallSize = 0.36f, HaloSize = 1.7f, FloorSize = 2.2f, FloorFrom = 1.2f, FloorTop = 3.2f, FloorY = 0.14f, DropSize = 0.62f, StreakWide = 1.35f, Tumble = 900;
        private const float WindEvery = 0.22f, WindReach = 15, WindSpeed = 13, GaleRate = 14, GaleSpeed = 2.2f, SlashLife = 0.24f, EchoLife = 0.32f;
        private const int SlashSparks = 6;
        private static readonly Color Echo = Hex("#ff5fa8").linear, Against = Goals.Theirs.linear;
        private static readonly Vector3 Wind = new Vector3(0.9f, 0, 0.44f).normalized;
        public static readonly Color[] Dust = Tints("#ffc1b0", "#ffd79a", "#ff9fb4");
        public static readonly Color[] Paints = Tints("#4ce8a8", "#ffd21f", "#ff5fa8", "#29c7ff");
        private static readonly Color[] Sparks = Tints("#ffd23a", "#fff3c4"), Weak = Tints("#fff13a", "#ff9d3a"), Shards = Tints("#ffd23a", "#ff7a1f", "#fff3c4", "#ff4fa0");
        private static readonly Color[] Life = Tints("#7dff5a", "#fff3c4"), Venom = Tints("#b04dff", "#8a2be2"), Doors = Tints("#ff7a1f", "#19b8a6"), Green = Tints("#38d6a0", "#6fe8ff"), Shell = Tints("#ffb02e", "#ff7a3a", "#fff3c4"), Petal = Tints("#8a5cf0", "#c9a4ff"), Gold = Tints("#ffd23a"), Fire = Tints("#ff4f6a", "#ff9d3a", "#ffe27a", "#fff3c4"), Water = Tints("#5ff0dc", "#29c7e0", "#ffffff");
        private static readonly Color Heart = Hex("#fffbe6").linear, Breeze = Hex("#fff0cf").linear;
        private static readonly int ColourId = Shader.PropertyToID("_BaseColor");

        private static readonly Color[] Jackpot = Tints("#ffc21f", "#ffe15a", "#ffab1a");
        private static readonly Color[] Healing = Tints("#8dff5a", "#c9f53a", "#fff3c4");
        /// <summary>Couleur des impacts de chaque champion, dans l'ordre de <see cref="HeroId"/>.</summary>
        private static readonly string[] Tones = { "#ff8c1e", "#2f7dff", "#ff4fa0", "#28e0a0", "#35c3ff", "#ff5f5a", "#a35cff", "#2fe0b0" };
        private static readonly Color[][] Own = System.Array.ConvertAll(Tones, t => Tints(t, "#fff3c4", "#ffd23a"));

        private readonly Burst[] bursts = new Burst[MostBursts];
        private readonly Matrix4x4[] places = new Matrix4x4[MostBursts], haloPlaces = new Matrix4x4[MostHalos];
        private readonly Vector4[] tints = new Vector4[MostBursts], haloTints = new Vector4[MostHalos];
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock(), haloBlock = new MaterialPropertyBlock();
        private readonly Mesh ball, square;
        private readonly RenderParams ballLook, haloLook;
        private readonly Swarm dust, chips, sparks, wind, coins, drops, spikes;
        private readonly Waves waves;
        private int burstCount, haloCount;
        private float gust;
        private Quaternion eye = Quaternion.identity;
        private static readonly Quaternion Lying = Quaternion.Euler(90, 0, 0);

        public Effects(Library look)
        {
            ball = GlowShapes.Ball(20, 0.05f);
            square = GlowShapes.Square();
            var bounds = new Bounds(new Vector3(0, 0, 35), Vector3.one * 400);
            ballLook = new RenderParams(look.energy) { worldBounds = bounds, matProps = block };
            haloLook = new RenderParams(look.glow) { worldBounds = bounds, matProps = haloBlock };
            dust = new Swarm(square, look.smoke, MostDust, new Swarm.Motion { Drag = 3.2f, Grow = 0.9f, Soft = true }, bounds);
            chips = new Swarm(Chip(), look.puff, MostChips, new Swarm.Motion { Drag = 0.9f, Fall = 26, Bounce = 0.42f }, bounds);
            sparks = new Swarm(square, look.streak, MostSparks, new Swarm.Motion { Drag = 5.5f, Fall = 9, Stretch = 0.075f }, bounds);
            spikes = new Swarm(square, look.streak, MostSpikes, new Swarm.Motion { Drag = 11, Stretch = 0.055f }, bounds);
            wind = new Swarm(square, look.streak, MostWind, new Swarm.Motion { Stretch = 0.16f }, bounds);
            coins = new Swarm(Disc(), look.puff, MostCoins, new Swarm.Motion { Drag = 0.5f, Fall = 24, Bounce = 0.5f }, bounds);
            drops = new Swarm(GlowShapes.Ball(8), look.liquid, MostDrops, new Swarm.Motion { Drag = 0.5f, Fall = 24, Stretch = 0.012f }, bounds);
            waves = new Waves(look.wave, bounds);
        }

        public static Color[] Tints(params string[] hex) => System.Array.ConvertAll(hex, h => Hex(h).linear);

        public void Clear()
        {
            burstCount = haloCount = 0;
            drops.Clear();
            spikes.Clear();
            dust.Clear();
            chips.Clear();
            sparks.Clear();
            wind.Clear();
            coins.Clear();
            waves.Clear();
        }

        public void Throw(Vector3 at, int many, Spray s) => Throw(s.Wet ? Kind.Drop : Kind.Dust, at, many, s);

        private void Throw(Kind kind, Vector3 at, int many, Spray s)
        {
            Swarm swarm = kind switch { Kind.Dust => dust, Kind.Chip => chips, Kind.Drop => drops, _ => sparks };
            Color[] colours = s.Colours ?? Dust;
            float speed = s.Speed == 0 ? 4 : s.Speed, up = s.Up == 0 ? 3 : s.Up, life = s.Life == 0 ? 0.7f : s.Life, size = s.Size == 0 ? 0.5f : s.Size;
            if (kind == Kind.Drop) size *= DropSize;
            if (kind == Kind.Spark) size *= StreakWide;
            for (int i = 0; i < many; i++)
            {
                float a = s.Angle.HasValue ? s.Angle.Value + (Random.value - 0.5f) * s.Spread : Random.value * Mathf.PI * 2;
                Vector3 way = Direction(a) * (speed * (0.35f + Random.value * 0.65f));
                swarm.Add(new Swarm.Grain
                {
                    At = new Vector3(at.x, s.Y == 0 ? 0.4f : s.Y, at.z) + way * 0.05f, Speed = way + Vector3.up * (up * (0.3f + Random.value * 0.7f)),
                    Colour = colours[Random.Range(0, colours.Length)], Size = size * Scale * Bulk * (0.6f + Random.value * 0.7f), Life = life * (0.7f + Random.value * 0.6f),
                    Axis = kind == Kind.Dust ? Vector3.up : Random.onUnitSphere, Turn = Random.value * 360, Spin = kind == Kind.Chip ? (Random.value - 0.5f) * Tumble : 0,
                });
            }
        }

        public void Embers(Vector3 at, int many, Spray s) => Throw(Kind.Spark, at, many, s);

        /// <summary>Pièces d'or qui jaillissent et rebondissent.</summary>
        public void Coins(Vector3 at, int many, float force = 1)
        {
            float near = Mathf.Lerp(0.6f, 1, Scale);
            for (int i = 0; i < many; i++)
                coins.Add(new Swarm.Grain
                {
                    At = at + Vector3.up, Speed = Direction(Random.value * Mathf.PI * 2) * (Random.Range(1.5f, 6) * force * near) + Vector3.up * (Random.Range(8, 15) * force * near),
                    Colour = Jackpot[Random.Range(0, Jackpot.Length)], Size = (Scale < 1 ? 0.1f : 0.24f) * Random.Range(0.8f, 1.25f), Life = Random.Range(0.9f, 1.5f), Axis = Random.onUnitSphere, Spin = Random.Range(500, 1300),
                });
        }

        /// <summary>Étincelles qui convergent vers un point.</summary>
        public void Gather(Vector3 to, int many, float from, Color[] colours)
        {
            const float Flight = 0.22f;
            for (int i = 0; i < many; i++)
            {
                Vector3 way = Random.onUnitSphere * from;
                sparks.Add(new Swarm.Grain { At = to + way, Speed = way * (-1.6f / Flight), Colour = colours[Random.Range(0, colours.Length)], Size = 0.16f * Scale, Life = Flight, Axis = Vector3.up });
            }
        }

        /// <summary>Croissant du coup d'un champion, à sa portée réelle.</summary>
        public void Slash(Vector3 at, float angle, float reach, float half, HeroId hero, bool rival = false)
        {
            Color own = rival ? Against : Own[(int)hero % Own.Length][0];
            waves.Slash(at, angle, reach * 1.07f, half * 0.92f, rival ? Heart : Echo, EchoLife);
            waves.Slash(at, angle, reach, half, own, SlashLife);
            for (int i = 0; i < SlashSparks; i++)
            {
                float a = angle + half * (2f * i / (SlashSparks - 1) - 1);
                sparks.Add(new Swarm.Grain { At = at + Direction(a) * (reach * 0.8f) + Vector3.up, Speed = Direction(a + 0.9f) * 11 + Vector3.up * 2, Colour = own, Size = 0.26f, Life = 0.2f + 0.02f * i, Axis = Vector3.up });
            }
        }

        /// <summary>Départ d'un tir : éclat au bout du canon et étincelles vers l'avant.</summary>
        public void Muzzle(Vector3 at, float angle, string colour)
        {
            Vector3 tip = at + Direction(angle) * 1.1f;
            Flash(tip, colour, 1.1f, 1.1f);
            Throw(Kind.Spark, tip, 5, new Spray { Colours = Sparks, Size = 0.22f, Speed = 15, Y = 1.1f, Up = 2, Life = 0.22f, Angle = angle, Spread = 0.9f });
        }

        /// <summary>Petite bouffée derrière un pas.</summary>
        public void Step(Vector3 at, float angle) =>
            Throw(Kind.Dust, at, 2, new Spray { Size = 0.42f, Speed = 1.6f, Up = 1.6f, Life = 0.45f, Y = 0.15f, Angle = angle + Mathf.PI, Spread = 1.2f });

        /// <summary>Anneau qui se referme.</summary>
        public void Pull(Vector3 at, float radius, string colour, float life) => waves.Pull(at, radius, Hex(colour).linear, life);

        /// <summary>Grêlons qui tombent dans un cercle.</summary>
        public void Hail(Vector3 at, int many, float radius, Color[] colours)
        {
            for (int i = 0; i < many; i++)
            {
                Vector2 spot = Random.insideUnitCircle * radius;
                chips.Add(new Swarm.Grain
                {
                    At = at + new Vector3(spot.x, Random.Range(2.4f, 5), spot.y), Speed = Vector3.down * Random.Range(9f, 14f), Colour = colours[Random.Range(0, colours.Length)],
                    Size = Random.Range(0.22f, 0.4f) * Scale, Life = Random.Range(0.55f, 0.9f), Axis = Random.onUnitSphere, Turn = Random.value * 360, Spin = Random.Range(200, 700),
                });
            }
        }

        /// <summary>Langues de feu qui partent de la surface d'une boule.</summary>
        public void Flames(Vector3 at, float radius, int many, Color[] colours)
        {
            for (int i = 0; i < many; i++)
            {
                Vector3 way = Random.onUnitSphere;
                spikes.Add(new Swarm.Grain { At = at + way * (radius * 0.85f), Speed = way * (radius * Random.Range(4f, 9f)), Colour = colours[Random.Range(0, colours.Length)], Size = radius * Random.Range(0.12f, 0.24f), Life = Random.Range(0.18f, 0.36f), Axis = Vector3.up });
            }
        }

        public void Ring(Vector3 at, float radius, string colour, float life = 0.42f, float thick = 0.5f) => waves.Ring(at, radius * Scale, Hex(colour).linear, life, thick);

        /// <summary>Taille des éclats et des bouffées, réduite quand la caméra est proche.</summary>
        public float Scale { get; set; } = 1;

        public void Flash(Vector3 at, string colour, float size, float y = 1.6f)
        {
            if (burstCount == MostBursts) return;
            float bulk = size * Scale * FlashBulk;
            Color own = Hex(colour).linear;
            var centre = new Vector3(at.x, y, at.z);
            bursts[burstCount++] = new Burst { At = centre, Colour = own, Size = bulk, Turn = Random.value * 360 };
            int many = Mathf.Clamp(4 + (int)(size * 1.8f), 5, 15);
            for (int i = 0; i < many; i++)
            {
                Vector3 way = Random.onUnitSphere;
                float far = bulk * Random.Range(0.5f, 1.15f);
                spikes.Add(new Swarm.Grain { At = centre + way * (bulk * 0.3f), Speed = way * (far * 13), Colour = own, Size = bulk * Random.Range(0.07f, 0.14f), Life = Random.Range(0.16f, 0.3f), Axis = Vector3.up });
            }
        }

        /// <summary>Lueur face caméra pour l'image en cours ; `floor` la couche au sol. Alpha : force.</summary>
        public void Shine(Vector3 at, Color colour, float size, bool floor = false)
        {
            if (haloCount == MostHalos) return;
            haloPlaces[haloCount] = Matrix4x4.TRS(floor ? new Vector3(at.x, FloorY, at.z) : at, floor ? Lying : eye, Vector3.one * size);
            haloTints[haloCount++] = colour;
        }

        public void React(in SimEvent e, Vec lizard, float sweepHalf)
        {
            Vector3 at = At(new Vec(e.X, e.Z));
            float angle = (float)e.Angle;
            switch (e.Type)
            {
                case EventType.Roar: Throw(at, 26, new Spray { Size = 0.8f, Speed = 9 }); Ring(at, 9, "#fff3c4", 0.6f, 0.3f); Ring(at, 6, "#ff9fb4", 0.5f, 0.3f); break;
                case EventType.Dig when e.Hero == HeroId.Lido: Throw(at, 24, new Spray { Size = 0.8f, Speed = 6, Up = 7 }); Ring(at, 2.2f, "#fff3c4", 0.3f, 0.4f); break;
                case EventType.Dig: Throw(at, 40, new Spray { Size = 1.1f, Speed = 9, Up = 7 }); break;
                case EventType.Under: Throw(at, 30, new Spray { Size = 1.2f, Speed = 7, Up = 8 }); break;
                case EventType.Emerge: Throw(at, 46, new Spray { Size = 1.3f, Speed = 12, Up = 9, Life = 1.1f }); Pieces(at, 22, Dust, 0.6f, 11, 15); Ring(at, 8, "#ffd79a", 0.55f); break;
                case EventType.Burrow: Throw(at, 10, new Spray { Up = 5 }); break;
                case EventType.Dash: Throw(at, 20, new Spray { Size = 0.9f, Speed = 6 }); Ring(at, 4, "#fff3c4", 0.35f); break;
                case EventType.Sweep: Throw(at, 26, new Spray { Size = 0.7f, Speed = 12, Angle = angle + Mathf.PI, Spread = sweepHalf * 2 }); break;
                case EventType.Stun: Throw(at, 20, new Spray { Size = 0.9f, Speed = 8 }); Flash(at, "#fff13a", 3.4f, 3); Ring(at, 6, "#fff13a"); Sparkle(at, 16, 15, 2.6f); break;
                case EventType.Hit: Struck(e, at, Geo.Distance(new Vec(e.X, e.Z), lizard) < 9 && e.Part != Part.Critter); break;
                case EventType.Clang: Flash(at, "#ffb14a", 0.9f, 2.1f); Sparkle(at, 5, 11, 2); break;
                case EventType.Break: Flash(at, "#ffffff", 5, 2.4f); Pieces(at, 34, Shards, 0.62f, 12, 16, 2); Sparkle(at, 18, 20, 2); Ring(at, 7, "#ffd23a", 0.5f); break;
                case EventType.Hurt: Flash(at, "#ff2b5e", 1.5f, 1.2f); Ring(at, 1.9f, "#ff2b5e", 0.28f, 0.4f); break;
                case EventType.Down: Throw(at, 14, default); break;
                case EventType.Revive: Ring(at, 3.4f, "#7dff5a", 0.5f); Throw(at, 16, new Spray { Colours = Life, Size = 0.3f, Up = 7 }); break;
                case EventType.Splash: Ring(at, 2.8f, "#d08bff"); Throw(at, 14, new Spray { Colours = Venom, Size = 0.45f, Speed = 6, Up = 6, Wet = true }); break;
                case EventType.Blocked: Flash(at, "#6fe8ff", 2, 1.4f); Ring(at, 2.4f, "#6fe8ff", 0.3f, 0.35f); Sparkle(at, 6, 12, 1.4f); break;
                case EventType.Door: Throw(at, 18, new Spray { Size = 0.6f, Speed = 6 }); break;
                case EventType.DoorHit: Flash(at, "#ffffff", 4.2f, 1.8f); Pieces(at, 14, Doors, 0.4f, 10, 9, 1.5f); Sparkle(at, 12, 17, 1.5f); Ring(at, 4.6f, "#fff3c4", 0.36f); break;
                case EventType.PaintSplash: if (e.Radius <= Signature.BigSplash) Splash(at, e.Hero == HeroId.Mizzle ? Water : Paints); break;
                case EventType.Bounce: Flash(at, "#6fe8ff", 0.7f + 0.2f * e.Index, 1); Sparkle(at, 2 + e.Index, 9, 1); break;
                case EventType.Scrap: Pieces(at, 5, Paints, 0.24f, 3, 8); Ring(at, 1.3f, "#fff3c4", 0.25f, 0.4f); break;
                case EventType.Cactus: Throw(at, 14, new Spray { Colours = Green, Size = 0.3f, Up = 7 }); break;
                case EventType.Pop: Popped(at); break;
                case EventType.FlowerHit: Flash(at, "#7dff5a", 1.7f, 1); Throw(at, 6, new Spray { Colours = Gold, Size = 0.2f, Speed = 6 }); break;
                case EventType.BarrelHit: Flash(at, "#ffd23a", 1.8f, 1.1f); Sparkle(at, 6, 11, 1.2f); break;
                case EventType.Boom: Flash(at, "#ffd23a", 9, 1.8f); Ring(at, 8, "#fff3c4", 0.5f); Ring(at, 5.4f, "#ff7a1f", 0.42f); Pieces(at, 20, Shards, 0.55f, 14, 15, 1); Sparkle(at, 16, 24, 1.4f); Throw(at, 40, new Spray { Colours = Fire, Size = 1.05f, Speed = 15, Y = 1, Up = 10, Life = 0.9f }); Throw(at, 24, new Spray { Size = 1.1f, Speed = 11, Up = 4, Life = 1.1f }); break;
                case EventType.Bog: Flash(at, "#ffffff", 3, 1.6f); Ring(at, 6, "#6fe8ff", 0.6f); Ring(at, 4, "#ffffff", 0.45f, 0.3f); Throw(at, 50, new Spray { Colours = Water, Size = 0.6f, Speed = 11, Up = 13, Life = 0.9f, Wet = true }); break;
                case EventType.Slam: Slam(at, angle, (float)e.Radius, (float)e.Amount); break;
                case EventType.Gnaw: Pieces(at, 4, Paints, 0.28f, 5, 7, 1.1f); break;
                case EventType.Deliver: Flash(at, "#fff13a", 3.4f, 2.6f); Ring(at, 4.6f, "#fff13a", 0.55f); Throw(at, 22, new Spray { Colours = Gold, Size = 0.32f, Speed = 6, Y = 2, Up = 9 }); break;
                case EventType.FlowerDown: Pieces(at, 16, Petal, 0.6f, 7, 9); Throw(at, 12, new Spray { Size = 0.7f }); Ring(at, 4.4f, "#ff9fb4"); break;
            }
        }

        private void Struck(in SimEvent e, Vector3 at, bool lizard)
        {
            float y = lizard ? 1.7f : 1;
            Color[] own = Own[(int)e.Hero % Own.Length];
            Flash(at, e.Flag ? "#fff13a" : Tones[(int)e.Hero % Tones.Length], e.Flag ? 2.6f : 1.5f, y);
            Throw(Kind.Spark, at, e.Flag ? 12 : 6, new Spray { Colours = own, Size = 0.28f, Speed = e.Flag ? 17 : 12, Y = y, Up = 6, Life = 0.3f });
            Cross(at, y, own[0], e.Flag ? 1.5f : 0.9f);
            if (!e.Flag) return;
            Ring(at, 2.6f, "#fff13a", 0.26f, 0.35f);
            Cross(at, y, Color.white, 1.9f);
            Pieces(at, 7, Paints, 0.3f, 8, 10, y);
        }

        /// <summary>Trait vif qui traverse le point touché, dans une direction au hasard.</summary>
        private void Cross(Vector3 at, float y, Color colour, float size)
        {
            float a = Random.value * Mathf.PI * 2;
            Vector3 way = (Direction(a) + Vector3.up * (Random.value - 0.3f)).normalized;
            for (int i = 0; i < 2; i++)
                sparks.Add(new Swarm.Grain { At = new Vector3(at.x, y, at.z), Speed = way * ((i == 0 ? 24 : -24) * size), Colour = colour, Size = 0.3f * size * Scale, Life = 0.15f, Axis = Vector3.up });
        }

        /// <summary>Une petite bête vaincue éclate en couleurs.</summary>
        private void Popped(Vector3 at)
        {
            Flash(at, "#ffffff", 3.4f, 0.9f);
            Flash(at, "#ff5fa8", 2.4f, 0.9f);
            Pieces(at, 9, Shell, 0.36f, 7, 9);
            Pieces(at, 12, Paints, 0.32f, 8, 13);
            Sparkle(at, 9, 16, 0.9f);
            Throw(at, 6, new Spray { Size = 0.55f });
            Ring(at, 2.9f, "#fff13a", 0.32f, 0.6f);
            Ring(at, 2, "#ff5fa8", 0.4f, 0.4f);
        }

        /// <summary>Le super vient d'être prêt.</summary>
        public void Charged(Vector3 at)
        {
            Ring(at, 2.6f, "#ffd21f", 0.45f, 0.6f);
            Ring(at, 1.6f, "#ffffff", 0.35f, 0.4f);
            Throw(Kind.Spark, at, 14, new Spray { Colours = Weak, Size = 0.26f, Speed = 3, Up = 15, Y = 0.3f, Life = 0.6f });
        }

        /// <summary>Départ d'un super, à la couleur du champion ; la suite est dans <see cref="Supers"/>.</summary>
        public void Unleash(Vector3 at, HeroId hero)
        {
            string tone = Tones[(int)hero % Tones.Length];
            Flash(at, tone, 4.6f, 1.3f);
            Ring(at, 3, tone, 0.4f, 0.5f);
        }

        /// <summary>Gerbe d'un coup au sol, en rond ou le long d'une bande.</summary>
        private void Slam(Vector3 at, float angle, float radius, float length)
        {
            int steps = length > 0 ? 4 : 1;
            for (int i = 0; i < steps; i++)
                Throw(at + Direction(angle) * (length * i / steps), length > 0 ? 9 : 26, new Spray { Size = 0.7f, Speed = length > 0 ? 4 : radius * 3, Up = 6 });
            if (length > 0) return;
            Flash(at, "#ffffff", radius * 0.8f, 0.6f);
            waves.Ring(at, radius * 1.15f, Hex("#ffd79a").linear, 0.5f);
            Pieces(at, 8, Dust, 0.4f, radius * 2, 9);
        }

        public void Party(Vector3 at)
        {
            Flash(at, "#ffd23a", 9, 2);
            Ring(at, 10, "#fff3c4", 0.7f);
            Ring(at, 7, "#ff5fa8", 0.6f);
            Pieces(at, 80, Paints, 0.55f, 11, 21, 1.8f);
            Sparkle(at, 20, 24, 2);
            Throw(at, 24, new Spray { Size = 1.1f, Speed = 9, Up = 6, Life = 1 });
        }

        private void Splash(Vector3 at, Color[] tones) => Throw(at, 6, new Spray { Colours = tones, Size = 0.3f, Speed = 4, Up = 5, Wet = true });

        /// <summary>Point chaud au bout du rayon de Glare.</summary>
        public void Burn(Vector3 at, float warmth)
        {
            Flash(at, warmth > 0.6f ? "#ff8a2a" : "#ffe14a", 0.8f + warmth, 1.5f);
            Throw(Kind.Spark, at, 2 + (int)(warmth * 4), new Spray { Colours = Weak, Size = 0.2f, Speed = 7, Up = 7, Y = 1.5f, Life = 0.3f });
        }

        /// <summary>Goutte qui tombe de <paramref name="height"/> jusqu'au sol.</summary>
        public void Drop(Vector3 ground, float height, Color[] colours)
        {
            float fall = 3 + 6 * Scale;
            drops.Add(new Swarm.Grain
            {
                At = new Vector3(ground.x, height, ground.z), Speed = Vector3.down * fall, Colour = colours[Random.Range(0, colours.Length)],
                Size = 0.05f + 0.07f * Scale, Life = Mathf.Max(0.05f, (height - ground.y) / fall * 1.3f), Axis = Vector3.up,
            });
        }

        /// <summary>Morceaux qui retombent et rebondissent.</summary>
        public void Pieces(Vector3 at, int many, Color[] colours, float size, float speed, float up, float y = 0.6f, float? angle = null, float spread = 0) =>
            Throw(Kind.Chip, at, many, new Spray { Colours = colours, Size = size, Speed = speed, Up = up, Y = y, Life = 1.15f, Angle = angle, Spread = spread });

        /// <summary>Lueurs vertes qui montent d'une bête soignée.</summary>
        public void Mend(Vector3 at) => Throw(Kind.Spark, at, 3, new Spray { Colours = Healing, Size = 0.26f, Speed = 1.2f, Up = 8, Y = 0.4f, Life = 0.55f });

        /// <summary>Étincelles néon au bout d'un bras du manège.</summary>
        public void Neon(Vector3 at, float angle)
        {
            Throw(Kind.Spark, at, 2, new Spray { Colours = Paints, Size = 0.3f, Speed = 8, Up = 6, Y = 0.7f, Life = 0.4f, Angle = angle, Spread = 1 });
            Throw(at, 1, new Spray { Size = 0.6f, Speed = 3, Up = 2 });
        }

        public void Sparkle(Vector3 at, int many, float speed, float y) =>
            Throw(Kind.Spark, at, many, new Spray { Colours = Sparks, Size = 0.24f, Speed = speed, Up = speed * 0.4f, Y = y, Life = 0.34f });

        public void Tick(float dt, Camera camera)
        {
            dust.Tick(dt);
            chips.Tick(dt);
            sparks.Tick(dt);
            wind.Tick(dt);
            coins.Tick(dt);
            waves.Tick(dt);
            drops.Tick(dt);
            spikes.Tick(dt);
            eye = camera.transform.rotation;
            int kept = 0;
            for (int i = 0; i < burstCount; i++)
            {
                Burst b = bursts[i];
                b.T += dt;
                if (b.T >= BurstLife) continue;
                bursts[kept] = b;
                float k = b.T / BurstLife, open = 1 - (1 - k) * (1 - k) * (1 - k), glow = Mathf.Max(0, 1 - k / HaloLife);
                Color tint = b.Colour;
                tint.a = glow;
                Shine(b.At, tint, b.Size * HaloSize * (0.75f + 0.25f * open));
                tint.a = glow * 0.6f;
                if (b.Size > FloorFrom && b.At.y < FloorTop) Shine(b.At, tint, b.Size * FloorSize, true);
                places[kept] = Matrix4x4.TRS(b.At, Quaternion.Euler(b.Turn, b.Turn * 2, 0), Vector3.one * (b.Size * BallSize * (0.45f + 0.75f * open)));
                tint.a = 1 - k * k;
                tints[kept++] = tint;
            }
            burstCount = kept;
            if (haloCount > 0)
            {
                haloBlock.SetVectorArray(ColourId, haloTints);
                Graphics.RenderMeshInstanced(haloLook, square, 0, haloPlaces, haloCount);
                haloCount = 0;
            }
            if (burstCount == 0) return;
            block.SetVectorArray(ColourId, tints);
            Graphics.RenderMeshInstanced(ballLook, ball, 0, places, burstCount);
        }

        /// <summary>Filets de poussière que le vent pousse à travers la vue.</summary>
        public void Blow(float dt, Vector3 focus)
        {
            gust -= dt;
            if (gust > 0) return;
            gust = WindEvery * (0.5f + Random.value);
            Vector3 side = new Vector3(-Wind.z, 0, Wind.x);
            wind.Add(new Swarm.Grain
            {
                At = focus - Wind * (WindReach * (0.3f + Random.value * 0.7f)) + side * ((Random.value - 0.5f) * 2 * WindReach) + Vector3.up * (0.5f + Random.value * 1.6f),
                Speed = Wind * (WindSpeed * (0.7f + Random.value * 0.6f)), Colour = Breeze, Size = 0.07f, Life = 1 + Random.value * 0.6f, Axis = Vector3.up,
            });
        }

        /// <summary>Rafale : beaucoup de filets longs et rapides, et du sable au ras du sol.</summary>
        public void Gale(float dt, Vector3 focus, Vector3 way, float force)
        {
            gust -= dt * GaleRate * force;
            while (gust <= 0)
            {
                gust += WindEvery;
                Vector3 side = new Vector3(-way.z, 0, way.x), at = focus - way * (WindReach * (0.2f + Random.value * 0.8f)) + side * ((Random.value - 0.5f) * 2 * WindReach);
                wind.Add(new Swarm.Grain
                {
                    At = at + Vector3.up * (0.3f + Random.value * 2.4f), Speed = way * (WindSpeed * GaleSpeed * (0.7f + Random.value * 0.6f)),
                    Colour = Dust[Random.Range(0, Dust.Length)], Size = 0.09f + Random.value * 0.06f, Life = 0.55f + Random.value * 0.35f, Axis = Vector3.up,
                });
            }
        }

        private static Mesh Disc()
        {
            var kit = new MeshKit();
            kit.Lathe(new[] { new Vector2(0, -0.13f), new Vector2(1, -0.13f), new Vector2(1, 0.13f), new Vector2(0, 0.13f) }, MeshKit.Flat(Color.white), 12);
            return kit.Build("Jeton");
        }

        /// <summary>Bout de tôle plié, à facettes franches.</summary>
        private static Mesh Chip()
        {
            Vector3 a = new Vector3(-0.9f, 0, -0.5f), b = new Vector3(0.2f, 0.32f, -0.75f), c = new Vector3(1, -0.1f, 0.15f), d = new Vector3(0.1f, 0.3f, 0.7f), e = new Vector3(0, -0.28f, 0);
            Vector3[] faces = { a, d, b, b, d, c, a, b, e, b, c, e, c, d, e, d, a, e };
            var triangles = new int[faces.Length];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = i;
            var mesh = new Mesh { name = "Ferraille", vertices = faces, triangles = triangles };
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
