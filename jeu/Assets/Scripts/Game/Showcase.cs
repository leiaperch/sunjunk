using System;
using Coop.Sim;
using Coop.UI;
using UnityEngine;
using EventType = Coop.Sim.EventType;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>Plateau de l'accueil et des fiches : un champion devant, et ses alliés derrière lui.</summary>
    public sealed class Showcase
    {
        private const float Tilt = 0.13f, Back = 6.4f, TallBack = 9.1f, SoloBack = 5.8f, TallSoloBack = 7.4f, SunHeight = 17, CheerFor = 1.5f, Sway = 0.05f, Glide = 9, Hair = 0.42f, CheerEach = 6, CheerSpread = 5;
        private static readonly Vec Front = new Vec(-1, 3.2);
        /// <summary>Places des alliés, plus serrées sur un écran en hauteur.</summary>
        private static readonly Vec[] Behind = { new Vec(-3, 1.4), new Vec(1, 1.4) }, TallBehind = { new Vec(-2.15, 0.4), new Vec(0.15, 0.4) };
        /// <summary>Durée et instant fort de chaque super, dans l'ordre des champions.</summary>
        private static readonly float[] SuperAt = { 0.28f, 0.36f, 0.46f, 0.34f, 0.42f, 2.2f, 0.36f, 0.36f }, SuperFor = { 2, 1.4f, 1.8f, 2.7f, 2.5f, 3.2f, 2.3f, 3 };

        private readonly GameObject root;
        private readonly World world;
        private readonly HeroPuppet[] puppets = new HeroPuppet[Config.Playable];
        private readonly CloudView cloud;
        private readonly CameraRig rig;
        private readonly Mood mood;
        private readonly Effects effects;
        private const float EffectScale = 0.34f, CloudSide = 0.72f, CloudHeight = 1.95f;
        private readonly GameObject door;
        private readonly Supers supers;
        private HeroId picked;
        private HeroId[] allies;
        /// <summary>Temps de joie restant de chaque champion, négatif jusqu'à la prochaine.</summary>
        private readonly float[] cheers = new float[Config.Playable];
        private float time, super = -1;
        private bool struck, placed;
        private Vector2 shown;
        private float distance;

        /// <summary>Appelé au moment où le super s'entend.</summary>
        public Action<HeroId> Heard;

        public Showcase(Library look, Progress progress, CameraRig rig, Mood mood, Effects effects)
        {
            this.rig = rig;
            this.mood = mood;
            this.effects = effects;
            effects.Scale = EffectScale;
            effects.Clear();
            Scenery scenery = Scenery.Of(progress.Arena);
            mood.Wear(scenery);
            rig.Camera.backgroundColor = scenery.Sky;
            root = new GameObject("Sélection");
            world = new World(new Hunt(new[] { HeroId.Roz, HeroId.Magpie, HeroId.Drip }, rules: progress.Rules), look, root.transform);
            for (int i = 0; i < puppets.Length; i++) puppets[i] = new HeroPuppet((HeroId)i, look, root.transform, progress.Skin((HeroId)i));
            cloud = new CloudView(look, root.transform, puppets[(int)HeroId.Mizzle], CloudHeight);
            supers = new Supers(puppets, look, root.transform, effects, EffectScale);
            door = World.Solid("Portière plantée", DoorMesh.Bake(look), look.heroes[(int)HeroId.Roz].gear, root.transform);
            door.SetActive(false);
        }

        /// <summary>Essaie une tenue sur le plateau, sans l'acheter.</summary>
        public void Try(HeroId id, int skin) => puppets[(int)id].Dress(skin);

        public void Close() => UnityEngine.Object.Destroy(root);

        public void Pick(HeroId id, HeroId[] team)
        {
            supers.Stop((int)picked);
            picked = id;
            allies = team;
            super = -1;
            door.SetActive(false);
            for (int i = 0; i < cheers.Length; i++) cheers[i] = -Wait();
            cheers[(int)id] = CheerFor;
            for (int i = 0; i < puppets.Length; i++)
            {
                bool there = i == (int)id || Array.IndexOf(team, (HeroId)i) >= 0;
                puppets[i].Root.gameObject.SetActive(there);
                if (there) puppets[i].Settle();
            }
            Place((int)id, Front, 1);
        }

        /// <summary>Haut de la tête à l'image, en fraction d'écran : 0 pour le champion, puis ses alliés.</summary>
        public Vector2 Crown(int slot)
        {
            HeroPuppet puppet = puppets[(int)(slot == 0 ? picked : allies[slot - 1])];
            return rig.Camera.WorldToViewportPoint(puppet.Head.position + Vector3.up * Hair);
        }

        /// <summary>Joue le super du champion choisi.</summary>
        public void ShowSuper()
        {
            if (super >= 0) return;
            cheers[(int)picked] = -Wait();
            super = 0;
            struck = false;
            puppets[(int)picked].Act("super", 1, 0);
            supers.Begin((int)picked);
            if (picked == HeroId.Lido) Heard?.Invoke(picked);
        }

        public void Tick(float dt, Vector2 shift)
        {
            time += dt;
            world.Tick(dt, time);
            Demo(dt);
            supers.Tick(dt, rig.Camera);
            for (int i = 0; i < puppets.Length; i++)
            {
                if (!puppets[i].Root.gameObject.activeSelf) continue;
                bool front = i == (int)picked;
                if (i == (int)HeroId.Bumper) puppets[i].Inflate(0, dt);
                puppets[i].Watch(rig.Camera.transform.position);
                puppets[i].Pose(true, Cheering(i, front, dt), !(front && door.activeSelf), dt);
            }
            bool tall = rig.Camera.aspect < 1;
            for (int i = 0; i < allies.Length; i++) Place((int)allies[i], (tall ? TallBehind : Behind)[i], 1);
            Walk(dt);
            bool solo = allies.Length == 0;
            float back = solo ? tall ? TallSoloBack : SoloBack : tall ? TallBack : Back, turn = Mathf.Sin(time * 0.35f) * Sway;
            bool glide = placed && !Ui.ReduceMotion;
            distance = glide ? Mathf.Lerp(distance, back, Damp(Glide, dt)) : back;
            rig.Place(At(Front, 0.35f), distance, Tilt, turn);
            Matrix4x4 lens = Matrix4x4.Perspective(CameraRig.Fov, rig.Camera.aspect, rig.Camera.nearClipPlane, rig.Camera.farClipPlane);
            shown = glide ? Vector2.Lerp(shown, shift, Damp(Glide, dt)) : shift;
            placed = true;
            lens.m02 = -shown.x;
            lens.m12 = -shown.y;
            rig.Camera.projectionMatrix = lens;
            mood.Aim(0, 30, 90, SunHeight);
            effects.Tick(dt, rig.Camera);
        }

        private static float Wait() => CheerEach + UnityEngine.Random.value * CheerSpread;

        /// <summary>Chacun refait son geste de joie à son rythme ; le super passe avant.</summary>
        private bool Cheering(int i, bool front, float dt)
        {
            if (front && super >= 0) return false;
            if (cheers[i] > 0)
            {
                cheers[i] -= dt;
                if (cheers[i] <= 0) cheers[i] = -Wait();
                return cheers[i] > 0;
            }
            if (!Ui.ReduceMotion && (cheers[i] += dt) >= 0) cheers[i] = CheerFor;
            return cheers[i] > 0;
        }

        private void Demo(float dt)
        {
            if (super < 0) return;
            super += dt;
            int i = (int)picked;
            if (!struck && super >= SuperAt[i])
            {
                struck = true;
                Strike();
                if (picked != HeroId.Lido) Heard?.Invoke(picked);
            }
            if (super < SuperFor[i]) return;
            super = -1;
            door.SetActive(false);
        }

        /// <summary>Le nuage flotte à côté de Mizzle et file devant elle pendant son super.</summary>
        private void Walk(float dt)
        {
            const int mizzle = (int)HeroId.Mizzle;
            cloud.Visible = puppets[mizzle].Root.gameObject.activeSelf;
            if (!puppets[mizzle].Root.gameObject.activeSelf) return;
            bool pouring = picked == HeroId.Mizzle && super >= 0;
            Vec by = SpotOf(mizzle), at = pouring ? new Vec(by.X + 0.55, by.Z + 0.3) : new Vec(by.X + CloudSide - (allies.Length > 0 ? 0.24 : 0), by.Z - 0.2);
            cloud.Tick(At(at, world.Footing(at)), Mathf.PI / 2, pouring ? 0.85f : allies.Length > 0 ? 0.42f : 0.55f, pouring ? 1 : 0, dt, time, effects);
        }

        private Vec SpotOf(int hero)
        {
            if (hero == (int)picked) return Front;
            return (rig.Camera.aspect < 1 ? TallBehind : Behind)[Mathf.Max(0, Array.IndexOf(allies, (HeroId)hero))];
        }

        private void Strike()
        {
            Vec ahead = Front.Along(Math.PI / 2, 1.4);
            var e = new SimEvent { X = ahead.X, Z = ahead.Z, Angle = Math.PI / 2, Radius = 4.6 };
            switch (picked)
            {
                case HeroId.Roz:
                    door.SetActive(true);
                    door.transform.SetPositionAndRotation(At(ahead), Facing(Math.PI / 2));
                    e.Type = EventType.Door;
                    break;
                case HeroId.Magpie: e.Type = EventType.Blast; e.Hero = picked; break;
                case HeroId.Carom: e.Type = EventType.Bet; e.Flag = true; break;
                case HeroId.Bumper:
                case HeroId.Lido:
                case HeroId.Glare: e.Type = EventType.Blast; e.Hero = picked; break;
                case HeroId.Mizzle: e.Type = EventType.PaintSplash; e.Hero = picked; break;
                default: e.Type = EventType.PaintSplash; e.Hero = picked; break;
            }
            supers.React(e);
        }

        private void Place(int i, Vec at, float scale)
        {
            Transform t = puppets[i].Root;
            t.SetLocalPositionAndRotation(At(at, world.Footing(at)), Facing(Math.PI / 2 - at.X * 0.03));
            t.localScale = Vector3.one * scale;
        }
    }
}
