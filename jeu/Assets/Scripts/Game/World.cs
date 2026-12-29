using System.Collections.Generic;
using Coop.Sim;
using UnityEngine;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>Le désert : sable, roches, cabanes, fleurs solaires et cactus.</summary>
    public sealed class World
    {
        private const float X0 = -58, X1 = 128, Z0 = -62, Z1 = 44, Cell = 1.45f;
        private const int Tufts = 130;
        private const float WaterY = 0.03f, Wade = 0.34f;
        private static readonly int LowId = Shader.PropertyToID("_Low"), HighId = Shader.PropertyToID("_High"), DeepId = Shader.PropertyToID("_Deep"), FarId = Shader.PropertyToID("_Far");

        public readonly Transform Root;
        public readonly List<FlowerView> Flowers = new List<FlowerView>();
        public readonly List<BarrelView> Barrels = new List<BarrelView>();
        private readonly Map map;
        private readonly Scenery scenery;
        private readonly List<Transform> cacti = new List<Transform>();
        private readonly List<GameObject> scraps = new List<GameObject>();
        private readonly List<BigWheel> wheels = new List<BigWheel>();
        private readonly Mesh scrap;
        private readonly Hunt hunt;
        private readonly Library look;

        public World(Hunt hunt, Library look, Transform parent)
        {
            this.hunt = hunt;
            this.look = look;
            map = hunt.Map;
            scenery = Scenery.Of(map.Id).Under(hunt.Rules.Hazard);
            Root = new GameObject("Désert").transform;
            Root.SetParent(parent, false);
            Solid("Sable", Ground(), Sand(look.sand), Root, false);
            for (int i = 0; i < map.Pools.Length; i++) Pool(map.Pools[i], i);
            BuildStill();
            if (hunt.Barrels.Count > 0) BuildBarrels();
            var parts = new FlowerParts();
            foreach (Flower f in hunt.Flowers) Flowers.Add(new FlowerView(f, parts, look, Root));
            var kit = new MeshKit();
            Props.Cactus(kit);
            Mesh cactus = kit.Build("Cactus");
            for (int i = 0; i < hunt.Cacti.Count; i++)
            {
                Transform t = Solid("Cactus", cactus, look.paint, Root).transform;
                t.localPosition = At(hunt.Cacti[i]);
                t.localRotation = Quaternion.Euler(0, 40 + i * 80, 0);
                cacti.Add(t);
            }
            kit = new MeshKit();
            Props.Scrap(kit);
            scrap = kit.Build("Ferraille");
        }

        public static GameObject Solid(string name, Mesh mesh, Material material, Transform parent, bool shadow = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return go;
        }

        private Material Sand(Material source)
        {
            var sand = new Material(source);
            sand.SetColor(LowId, scenery.SandLow);
            sand.SetColor(HighId, scenery.SandHigh);
            sand.SetColor(DeepId, scenery.SandDeep);
            sand.SetColor(FarId, scenery.SandFar);
            return sand;
        }

        private void Pool(double[] pool, int seed)
        {
            Transform t = Solid("Mare", FlatShapes.Pool(seed), look.water, Root, false).transform;
            t.localPosition = At(new Vec(pool[0], pool[1]), WaterY);
            t.localScale = new Vector3((float)pool[2], 1, (float)pool[2]);
        }

        private void BuildBarrels()
        {
            var kit = new MeshKit();
            Props.Barrel(kit);
            Mesh barrel = kit.Build("Bidon"), ring = FlatShapes.Ring(0.965f, 1);
            foreach (Barrel b in hunt.Barrels) Barrels.Add(new BarrelView(b, barrel, ring, look, Root));
        }

        private void BuildStill()
        {
            var kits = new[] { new MeshKit(), new MeshKit(), new MeshKit() };
            double early = map.Track.A.X + 2, late = map.Track.B.X - 4;
            MeshKit Slice(double x) => kits[x > late ? 2 : x > early ? 1 : 0];
            MeshKit Put(double x, double z, float turn, float scale = 1, float sink = 0) => Slice(x).Push(At(x, Height(x, z) - sink, z), Quaternion.Euler(0, turn * Mathf.Rad2Deg, 0), scale);

            for (int i = 0; i < hunt.Rocks.Count; i++)
            {
                Solid r = hunt.Rocks[i];
                MeshKit kit = Put(r.X, r.Z, i);
                if (scenery.Wrecks) Props.Wreck(kit, (float)r.R, i);
                else if (scenery.Booths != null) Props.Podium(kit, (float)r.R, i);
                else Props.Rock(kit, (float)r.R, i);
                Slice(r.X).Pop();
            }
            float[][] huts = scenery.Huts;
            for (int i = 0; i < huts.Length; i++)
            {
                MeshKit kit = Put(huts[i][0], huts[i][1], huts[i][2]);
                if (scenery.Booths != null) Props.BigTop(kit, i);
                else Props.Hut(kit, i * 13 + 3);
                Slice(huts[i][0]).Pop();
            }
            if (scenery.Booths != null) BuildFair(Put, Slice);
            Props.Truck(Put(scenery.Truck[0], scenery.Truck[1], scenery.Truck[2]));
            kits[0].Pop();
            foreach (float[] r in scenery.Relics)
            {
                Props.Relic(Put(r[0], r[1], r[3] + 2.2f, r[2], 1.1f * r[2]));
                Slice(r[0]).Pop();
            }
            for (int i = 0, tries = 0; i < Tufts && tries < 3000; tries++)
            {
                float x = -34 + Props.Rand(tries, 1) * 134, z = Middle(x) - 34 + Props.Rand(tries, 2) * 62, d = Outside(x, z);
                if (d < 0.5f || d > 15) continue;
                MeshKit kit = Put(x, z, Props.Rand(tries, 3) * 6, 0.8f + 0.7f * Props.Rand(tries, 4));
                float pick = Props.Rand(tries, 5);
                if (pick < scenery.Green) Props.Tuft(kit, i);
                else if (scenery.Wrecks && pick > 0.75f) Props.Junk(kit, i);
                else Props.Pebbles(kit, i);
                kit.Pop();
                i++;
            }
            for (int i = 0; i < kits.Length; i++) Solid("Décor " + i, kits[i].Build("Décor " + i), look.paint, Root);
        }

        /// <summary>Stands, guirlandes et grandes roues.</summary>
        private void BuildFair(System.Func<double, double, float, float, float, MeshKit> put, System.Func<double, MeshKit> slice)
        {
            for (int i = 0; i < scenery.Booths.Length; i++)
            {
                float[] b = scenery.Booths[i];
                Props.Booth(put(b[0], b[1], b[2], 1, 0), i);
                slice(b[0]).Pop();
            }
            for (int i = 0; i < scenery.Garlands.Length; i++)
            {
                float[] g = scenery.Garlands[i];
                Props.Garland(slice(g[0]), At(g[0], Height(g[0], g[1]), g[1]), At(g[2], Height(g[2], g[3]), g[3]), i * 2);
            }
            foreach (float[] w in scenery.Wheels) wheels.Add(new BigWheel(At(w[0], Height(w[0], w[1]) - 0.6f, w[1]), w[2], w[3], look, Root));
        }

        /// <param name="eye">Caméra à dégager, nulle si les fleurs restent pleines.</param>
        public void Tick(float dt, float time, Transform eye = null, IReadOnlyList<Hero> heroes = null)
        {
            foreach (FlowerView f in Flowers) f.Tick(dt, time, eye != null && f.Hides(eye, heroes));
            foreach (BarrelView b in Barrels) b.Tick(dt, time);
            foreach (BigWheel w in wheels) w.Tick(time);
            for (int i = 0; i < cacti.Count; i++)
            {
                float goal = hunt.Cacti[i].Used ? 0.5f : 1;
                cacti[i].localScale = Vector3.one * Mathf.Lerp(cacti[i].localScale.x, goal, Damp(5, dt));
            }
            while (scraps.Count < hunt.Scraps.Count) scraps.Add(Solid("Ferraille", scrap, look.paint, Root));
            for (int i = 0; i < scraps.Count; i++)
            {
                bool there = i < hunt.Scraps.Count && !hunt.Scraps[i].Taken;
                if (scraps[i].activeSelf != there) scraps[i].SetActive(there);
                if (there) scraps[i].transform.SetLocalPositionAndRotation(At(hunt.Scraps[i], 0.8f + 0.15f * Mathf.Sin(time * 3 + i)), Quaternion.Euler(60, time * 90 + i * 50, 0));
            }
        }

        private float Outside(double x, double z) => (float)map.Outside(new Vec(x, z));

        /// <summary>Milieu de la zone de jeu, en z, à cet endroit de la piste.</summary>
        private float Middle(double x)
        {
            Region track = map.Track;
            float t = Mathf.Clamp01((float)((x - track.A.X) / (track.B.X - track.A.X)));
            return Mathf.Lerp((float)track.A.Z, (float)track.B.Z, t);
        }

        /// <summary>Hauteur du sable ; les dunes proches de la caméra restent basses.</summary>
        private float Height(double x, double z)
        {
            float d = Outside(x, z), fx = (float)x, fz = (float)z;
            float dune = MeshKit.Noise3(fx * 0.055f + 3, 0, fz * 0.075f) * 7 + MeshKit.Noise3(fx * 0.16f, 4, fz * 0.13f + 7) * 1.6f;
            float rise = Mathf.Clamp01((d - 0.3f) / 13), near = Mathf.Lerp(1, 0.35f, Mathf.InverseLerp(8, 16, fz - Middle(x)));
            return rise * rise * dune * near + Mathf.Clamp01((d + 0.4f) / 1.6f) * 0.45f;
        }

        /// <summary>Hauteur des pieds : le sable, ou le fond d'une mare.</summary>
        public float Footing(Vec at)
        {
            float sink = 0;
            foreach (double[] pool in map.Pools)
            {
                float d = (float)(Geo.Distance(at, new Vec(pool[0], pool[1])) / pool[2]);
                sink = Mathf.Max(sink, Mathf.Clamp01((1 - d) * 4));
            }
            return Height(at.X, at.Z) - sink * Wade;
        }

        private Mesh Ground()
        {
            int nx = Mathf.RoundToInt((X1 - X0) / Cell), nz = Mathf.RoundToInt((Z1 - Z0) / Cell);
            var points = new Vector3[(nx + 1) * (nz + 1)];
            var normals = new Vector3[points.Length];
            var colours = new Color[points.Length];
            var triangles = new int[nx * nz * 6];
            for (int j = 0; j <= nz; j++)
            {
                for (int i = 0; i <= nx; i++)
                {
                    float x = X0 + (X1 - X0) * i / nx, z = Z0 + (Z1 - Z0) * j / nz, y = Height(x, z), d = Outside(x, z);
                    int k = j * (nx + 1) + i;
                    points[k] = At(x, y, z);
                    normals[k] = new Vector3(-(Height(x, z + 0.4f) - Height(x, z - 0.4f)) / 0.8f, 1, -(Height(x + 0.4f, z) - Height(x - 0.4f, z)) / 0.8f).normalized;
                    colours[k] = new Color(Mathf.Clamp01(0.5f - d * 0.3f), Mathf.Clamp01((y - 2.4f) * 0.22f), 0, 1);
                }
            }
            for (int j = 0, t = 0; j < nz; j++)
            {
                for (int i = 0; i < nx; i++)
                {
                    int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                    triangles[t++] = a;
                    triangles[t++] = b;
                    triangles[t++] = c;
                    triangles[t++] = b;
                    triangles[t++] = d;
                    triangles[t++] = c;
                }
            }
            var mesh = new Mesh { name = "Sable", vertices = points, normals = normals, colors = colours, triangles = triangles };
            return mesh;
        }
    }

    /// <summary>Morceaux partagés par toutes les fleurs solaires.</summary>
    public sealed class FlowerParts
    {
        public readonly Mesh Stem, Heart, Petal, Shade = FlatShapes.Disc(0.12f, 4), Ring = FlatShapes.Ring(1.35f, 1.58f);

        public FlowerParts()
        {
            Stem = Make(Props.Stem, "Tige");
            Heart = Make(Props.Heart, "Cœur");
            Petal = Make(Props.Petal, "Pétale");
        }

        private static Mesh Make(System.Action<MeshKit> shape, string name)
        {
            var kit = new MeshKit();
            shape(kit);
            return kit.Build(name);
        }
    }

    /// <summary>Fleur solaire : trois coups au pied la rabattent et font de l'ombre.</summary>
    public sealed class FlowerView
    {
        private const float Lean = 48, HeadScale = 1.3f, Seen = 0.42f, Clear = 0.14f, HeadReach = 3.6f;
        private static readonly int FadeId = Shader.PropertyToID("_Fade"), FlashId = Shader.PropertyToID("_Flash");
        public readonly Flower Flower;
        private readonly Transform stalk, head;
        private readonly Transform[] petals = new Transform[Props.Petals];
        private readonly Material headMaterial, stemMaterial;
        private readonly Mark ring, shade;
        private float lean, shock, folded, solid = 1;

        public FlowerView(Flower flower, FlowerParts parts, Library look, Transform parent)
        {
            Flower = flower;
            var root = new GameObject("Fleur").transform;
            root.SetParent(parent, false);
            root.SetLocalPositionAndRotation(At(flower), Facing(flower.Fall));
            stemMaterial = new Material(look.paint);
            headMaterial = new Material(look.paint);
            headMaterial.EnableKeyword("COOP_FADE");
            stalk = World.Solid("Tige", parts.Stem, stemMaterial, root).transform;
            head = World.Solid("Cœur", parts.Heart, headMaterial, stalk).transform;
            head.localPosition = new Vector3(0, Props.StemHeight, 0);
            head.localScale = Vector3.one * HeadScale;
            for (int i = 0; i < petals.Length; i++) petals[i] = World.Solid("Pétale", parts.Petal, headMaterial, head).transform;
            ring = new Mark(parent, look.mark, parts.Ring, Hex("#fff3c4"));
            Color violet = Hex("#4b22a8");
            violet.a = 0.5f;
            shade = new Mark(parent, look.mark, parts.Shade, violet, null, -5);
        }

        public void Hit() => shock = 1;

        /// <summary>Vrai si la tête de la fleur passe entre la caméra et un champion.</summary>
        public bool Hides(Transform eye, IReadOnlyList<Hero> heroes)
        {
            Vector3 from = eye.position, centre = head.position;
            foreach (Hero hero in heroes)
            {
                Vector3 way = At(hero.X, 1, hero.Z) - from;
                float along = Mathf.Clamp01(Vector3.Dot(centre - from, way) / way.sqrMagnitude);
                if (along < 1 && (from + way * along - centre).sqrMagnitude < HeadReach * HeadReach) return true;
            }
            return false;
        }

        public void Tick(float dt, float time, bool hides)
        {
            bool down = Flower.State == FlowerState.Down;
            lean = Mathf.Lerp(lean, down ? 1 : 0, Damp(down ? 7 : 2.4f, dt));
            shock = Mathf.Max(0, shock - dt * 3);
            folded = Mathf.Lerp(folded, Flower.State == FlowerState.Rest ? 1 : 0, Damp(4, dt));
            float sway = Mathf.Sin(time * 0.9f + (float)Flower.X) * 1.4f + Mathf.Sin(time * 42) * shock * 4;
            stalk.localRotation = Quaternion.Euler(lean * Lean + sway, 0, sway * 0.5f);
            head.localRotation = Quaternion.Euler(Mathf.Lerp(-20, -Lean + 6, lean), 0, 0);
            for (int i = 0; i < petals.Length; i++)
                petals[i].localRotation = Quaternion.Euler(0, i * 360f / petals.Length, 0) * Quaternion.Euler(Mathf.Lerp(-8, -74, folded), 0, 0);
            solid = Mathf.Lerp(solid, hides ? Clear : Mathf.Lerp(1, Seen, lean), Damp(8, dt));
            headMaterial.SetFloat(FadeId, solid);
            var flash = new Color(1, 0.95f, 0.5f, shock * 0.5f);
            stemMaterial.SetColor(FlashId, flash);
            bool up = Flower.State == FlowerState.Up;
            if (up) ring.Place(At(Flower, 0.07f), Quaternion.identity, Vector3.one * (1 + Mathf.Sin(time * 3) * 0.06f));
            else ring.Visible = false;
            if (lean < 0.04f) { shade.Visible = false; return; }
            float left = (float)(Config.FlowerFolded - Flower.T);
            Color c = Hex("#4b22a8");
            c.a = 0.52f * (down && left < 3 ? 0.45f + 0.5f * Mathf.Abs(Mathf.Sin(time * 6)) : 1);
            shade.Colour = c;
            shade.Place(At(Flower.Shade, 0.04f), Quaternion.identity, Vector3.one * (float)Config.ShadeRadius * lean);
        }
    }

    /// <summary>Bidon solaire : clignote quand on le frappe, puis disparaît le temps d'en revoir un.</summary>
    public sealed class BarrelView
    {
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        public readonly Barrel Barrel;
        private readonly Transform body;
        private readonly Material material;
        private readonly Mark ring;
        private int hits;
        private float shock, size = 1;

        public BarrelView(Barrel barrel, Mesh mesh, Mesh rim, Library look, Transform parent)
        {
            Barrel = barrel;
            material = new Material(look.paint);
            body = World.Solid("Bidon", mesh, material, parent).transform;
            body.localPosition = At(barrel);
            ring = new Mark(parent, look.mark, rim, Hex("#ff2b5e"));
            ring.Visible = false;
        }

        public void Tick(float dt, float time)
        {
            if (Barrel.Hits > hits) shock = 1;
            hits = Barrel.Hits;
            shock = Mathf.Max(0, shock - dt * 3);
            size = Barrel.Gone ? 0 : Mathf.Lerp(size, 1, Damp(6, dt));
            body.localScale = Vector3.one * Mathf.Max(0.001f, size * (1 + shock * 0.12f));
            body.localRotation = Quaternion.Euler(Mathf.Sin(time * 47) * shock * 7, (float)Barrel.X * 60, Mathf.Sin(time * 39) * shock * 7);
            bool armed = !Barrel.Gone && hits > 0;
            float blink = armed ? 0.25f + 0.25f * Mathf.Sin(time * 7 * hits) : 0;
            material.SetColor(FlashId, new Color(1, 0.35f, 0.3f, Mathf.Max(blink, shock * 0.6f)));
            if (armed) ring.Place(At(Barrel, 0.08f), Quaternion.identity, Vector3.one * (float)Config.BlastRadius);
            else ring.Visible = false;
        }
    }
}
