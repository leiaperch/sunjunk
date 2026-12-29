using System.Collections.Generic;
using Coop.Sim;
using Coop.UI;
using UnityEngine;
using EventType = Coop.Sim.EventType;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>Met une chasse en images : décor, personnages, effets et caméra.</summary>
    public sealed class Stage3D
    {
        private const float StepGap = 1.35f, SlashOver = 0.35f, TrailEvery = 0.07f, HazeNear = 34, HazeFar = 62;
        private readonly Hunt hunt;
        private readonly GameObject root;
        private readonly World world;
        private readonly Mood mood;
        private readonly CameraRig rig;
        private readonly Effects effects;
        private readonly Debris debris;
        private readonly Things things;
        private readonly Pointers pointers;
        private readonly Goals goals;
        private readonly HeroPuppet[] heroes;
        private readonly LizardPuppet lizard;
        private readonly List<BeastPuppet> critters = new List<BeastPuppet>();
        private readonly Library look;
        private readonly Vector3[] steps, before;
        private readonly bool[] ready;
        private readonly CloudView[] clouds;
        private readonly BeamView[] beams;
        private readonly Supers supers;
        private readonly TinkerView tinkers;
        private const float Downpour = 2.4f, Follow = 1.55f, HeatFull = 10, BeamHold = 0.28f, MostSlide = 1.2f, LandReach = 12, AirEvery = 0.07f, MendReach = 4.5f, LightHold = 0.045f, HeavyHold = 0.09f, RivalEdge = 0.9f;
        private float time, trail, wake, air;

        public HeroPuppet[] Heroes => heroes;
        public LizardPuppet Lizard => lizard;

        public Stage3D(Hunt hunt, Library look, CameraRig rig, Mood mood, Effects effects, System.Func<int, int> skin)
        {
            this.hunt = hunt;
            this.look = look;
            this.rig = rig;
            this.mood = mood;
            this.effects = effects;
            effects.Scale = 1;
            effects.Clear();
            Scenery scenery = Scenery.Of(hunt.Map.Id).Under(hunt.Rules.Hazard);
            mood.Wear(scenery);
            rig.Camera.backgroundColor = scenery.Sky;
            root = new GameObject("Chasse");
            Transform t = root.transform;
            world = new World(hunt, look, t);
            debris = new Debris(t);
            heroes = new HeroPuppet[hunt.Heroes.Count];
            steps = new Vector3[heroes.Length];
            before = new Vector3[heroes.Length];
            ready = new bool[heroes.Length];
            Remember();
            for (int i = 0; i < heroes.Length; i++)
            {
                heroes[i] = new HeroPuppet(hunt.Heroes[i].Id, look, t, skin(i));
                if (Goals.Rival(hunt, hunt.Heroes[i])) heroes[i].Side(Things.Clear(Goals.Theirs, RivalEdge));
            }
            lizard = new LizardPuppet(look, t, debris);
            lizard.Root.gameObject.SetActive(hunt.Foe);
            things = new Things(hunt, look, t, DoorMesh.Bake(look));
            clouds = new CloudView[heroes.Length];
            beams = new BeamView[heroes.Length];
            for (int i = 0; i < heroes.Length; i++)
            {
                if (heroes[i].Id == HeroId.Mizzle) clouds[i] = new CloudView(look, t, heroes[i]);
                if (heroes[i].Id == HeroId.Glare) beams[i] = new BeamView(look, t);
            }
            supers = new Supers(heroes, look, t, effects);
            tinkers = new TinkerView(hunt, heroes, look, t, effects);
            pointers = new Pointers(hunt, look, t);
            goals = new Goals(hunt, look, t);
            Tick(0, null, true);
        }

        public void Close() => Object.Destroy(root);

        /// <summary>Garde les positions d'avant le prochain pas de simulation.</summary>
        public void Remember()
        {
            for (int i = 0; i < before.Length; i++) before[i] = At(hunt.Heroes[i]);
        }

        /// <summary>Position entre les deux derniers pas ; un saut (dash, retour) s'affiche tout de suite.</summary>
        private Vector3 Between(int i, float share)
        {
            Vector3 now = At(hunt.Heroes[i]);
            Vector3 at = (now - before[i]).sqrMagnitude > MostSlide * MostSlide ? now : Vector3.Lerp(before[i], now, share);
            at.y = world.Footing(hunt.Heroes[i]);
            return at;
        }

        /// <param name="share">Part du pas de simulation en cours déjà écoulée, de 0 à 1.</param>
        public void Tick(float dt, Aim? aim, bool snap = false, float share = 1)
        {
            time += dt;
            rig.Tick(hunt, dt, time, snap);
            mood.Aim(rig.Turn, rig.Distance + HazeNear, rig.Distance + HazeFar);
            world.Tick(dt, time, rig.Camera.transform, hunt.Heroes);
            supers.Tick(dt, rig.Camera);
            for (int i = 0; i < heroes.Length; i++) heroes[i].Place(hunt.Heroes[i], Between(i, share), hunt.Over && hunt.WonBy(hunt.Heroes[i]), rig.Turn, dt);
            if (hunt.Foe) lizard.Place(hunt.Lizard, dt, time);
            Critters(dt);
            things.Tick(dt, time);
            goals.Tick(dt, time);
            pointers.Tick(time);
            if (aim.HasValue && hunt.Player != null) pointers.Show(hunt.Player, aim.Value);
            else pointers.Hide();
            debris.Tick(dt);
            Trail(dt);
            Powers(dt);
            Steps();
            Weather(dt);
            tinkers.Tick(dt);
            effects.Tick(dt, rig.Camera);
        }

        /// <summary>Vent de l'arène, ou rafale de la tempête dans le sens où elle pousse.</summary>
        private void Weather(float dt)
        {
            float force = 0;
            double angle = 0;
            if (hunt.Rules.Hazard == Hazard.Storm) force = (float)Climate.Gust(hunt.Time, out angle);
            if (force > 0) effects.Gale(dt, rig.Focus, Facing(angle) * Vector3.forward, force);
            else effects.Blow(dt, rig.Focus);
        }

        private void Critters(float dt)
        {
            for (int i = critters.Count - 1; i >= 0; i--)
            {
                if (hunt.Critters.Contains(critters[i].Critter)) continue;
                if (critters[i].Critter is Boss || critters[i].Critter is Nest) Burst(critters[i].Critter);
                critters[i].Remove();
                critters.RemoveAt(i);
            }
            foreach (Critter c in hunt.Critters)
                if (!Shown(c)) critters.Add(BeastPuppet.Of(c, look, root.transform));
            Airs(dt);
            Vector3 eye = rig.Camera.transform.position;
            Hero followed = hunt.Player ?? hunt.Heroes[0];
            foreach (BeastPuppet p in critters)
            {
                p.Tick(dt);
                p.Reveal(eye, followed, dt);
            }
        }

        /// <summary>Ce que les bêtes laissent voir en continu : soin des lampions, ronde du manège, galerie de la Taupe.</summary>
        private void Airs(float dt)
        {
            air -= dt;
            if (air > 0) return;
            air = AirEvery;
            foreach (Critter c in hunt.Critters)
            {
                if (c.Kind == CritterKind.Lantern && c.Bite > 0)
                {
                    foreach (Critter other in hunt.Critters)
                        if (other != c && Geo.Distance(c, other) < MendReach) effects.Mend(At(other));
                }
                else if (c is Octopus ride && ride.Mood == BossMood.Roll)
                {
                    for (int i = 0; i < Octopus.Arms; i += 2)
                    {
                        double way = ride.Angle + i * System.Math.PI / 3;
                        effects.Neon(At(ride.Position.Along(way, Octopus.ArmReach - 0.6)), (float)way);
                    }
                }
                else if (c is Mole mole && mole.Mood == BossMood.Run) effects.Throw(At(mole), 3, new Effects.Spray { Size = 0.7f, Speed = 3, Up = 4, Life = 0.5f });
            }
        }

        /// <summary>Un grand monstre vaincu éclate en confettis.</summary>
        private void Burst(Critter boss)
        {
            effects.Party(At(boss));
            rig.Shake(0.9f);
        }

        private bool Shown(Critter c)
        {
            foreach (BeastPuppet p in critters)
                if (p.Critter == c) return true;
            return false;
        }

        /// <summary>Une bouffée tous les quelques pas, au sec.</summary>
        private void Steps()
        {
            for (int i = 0; i < steps.Length; i++)
            {
                Hero hero = hunt.Heroes[i];
                Vector3 at = At(hero), way = at - steps[i];
                if (way.sqrMagnitude < StepGap * StepGap) continue;
                steps[i] = at;
                if (hero.Up && way.sqrMagnitude < StepGap * StepGap * 9 && !hunt.InWater(hero)) effects.Step(at, Mathf.Atan2(way.x, way.z));
            }
        }

        private void Swing(in SimEvent e)
        {
            HeroPuppet puppet = heroes[e.Index];
            puppet.Act("coup");
            Hero hero = hunt.Heroes[e.Index];
            if (beams[e.Index] != null) Shine(e.Index, hero, (float)e.Angle);
            else if (hero.Id == HeroId.Mizzle) return;
            else if (hero.Spec.Role == Role.Tireur) effects.Muzzle(At(hero), (float)e.Angle, "#ffd23a");
            else effects.Slash(At(hero), (float)e.Angle, (float)hero.Weapon.Range + SlashOver, (float)hero.Weapon.Half, hero.Id, Goals.Rival(hunt, hero));
        }

        /// <summary>Nuage, rayon et sillage : ce que les pouvoirs laissent voir en continu.</summary>
        private void Powers(float dt)
        {
            wake -= dt;
            for (int i = 0; i < heroes.Length; i++)
            {
                Hero hero = hunt.Heroes[i];
                bool full = hero.Up && hero.Ready;
                if (full && !ready[i]) effects.Charged(At(hero));
                ready[i] = full;
                heroes[i].Shine(full && !Ui.ReduceMotion, time);
                if (clouds[i] != null) Cloud(clouds[i], hero, dt);
                if (beams[i] != null)
                {
                    beams[i].Follow(At(hero));
                    beams[i].Tick(dt, time);
                }
                if (hero.Id == HeroId.Lido && hero.Under > 0 && wake <= 0) effects.Throw(At(hero), 3, new Effects.Spray { Size = 0.8f, Speed = 2, Up = 3, Life = 0.7f });
            }
            if (wake <= 0) wake = TrailEvery;
        }

        private void Cloud(CloudView view, Hero owner, float dt)
        {
            Paint over = null;
            for (int i = 0; i < hunt.Paints.Count; i++)
                if (hunt.Paints[i].Owner == owner && (over == null || hunt.Paints[i].Revives)) over = hunt.Paints[i];
            view.Visible = over != null;
            if (over != null) view.Tick(At(over), (float)owner.Angle, over.Revives ? Downpour : Follow, owner.Up ? (float)over.R : 0, dt, time, effects);
        }

        /// <summary>Rayon de Glare jusqu'au premier corps touché.</summary>
        private void Shine(int index, Hero hero, float angle)
        {
            double range = hero.Weapon.Range;
            Body hit = hero.FirstOn(angle, range, hero.Weapon.Radius, out LizardPart part);
            Body end = part ?? hit;
            float reach = end == null ? (float)range : (float)System.Math.Min(range, Geo.Distance(hero, end));
            float warmth = (float)hero.Scrap / HeatFull;
            beams[index].Fire(At(hero), angle, reach, 0.26f + warmth * 0.2f, warmth, BeamHold);
            if (end != null) effects.Burn(At(hero.Position.Along(angle, reach)), warmth);
        }

        private void Trail(float dt)
        {
            trail -= dt;
            if (!hunt.Foe || hunt.Lesson != null && !hunt.Lesson.Met) return;
            Lizard l = hunt.Lizard;
            bool charging = l.State == LizardState.Attack && l.Attack != null && l.Attack.Released && l.Attack.Kind == AttackKind.Charge;
            if (trail > 0 || (!l.Underground && !charging)) return;
            trail = TrailEvery;
            if (l.Underground) effects.Throw(At(l), 5, new Effects.Spray { Size = 1.3f, Speed = 2.5f, Up = 4, Life = 0.9f });
            else effects.Throw(At(l.Position.Along(l.Angle, -2)), 4, new Effects.Spray { Size = 0.9f, Speed = 3 });
        }

        public void React(in SimEvent e)
        {
            effects.React(e, hunt.Lizard, (float)Config.Lizard.SweepHalf);
            supers.React(e);
            tinkers.React(e);
            switch (e.Type)
            {
                case EventType.Break: rig.Punch(1); rig.Shake(0.7f); lizard.Break(e.Part, At(new Vec(e.X, e.Z)) - Direction(hunt.Lizard.Angle)); break;
                case EventType.DoorHit: rig.Shake(0.6f); break;
                case EventType.Stun: rig.Punch(0.8f); rig.Shake(0.45f); break;
                case EventType.Emerge: rig.Shake(0.7f); break;
                case EventType.Blast: rig.Punch(0.6f); rig.Shake(0.4f); break;
                case EventType.Dash: rig.Shake(0.15f); break;
                case EventType.Roar: rig.Shake(0.4f); lizard.Roar(); break;
                case EventType.Bet: if (e.Flag) { rig.Punch(0.8f); rig.Shake(0.6f); } break;
                case EventType.Swing: Swing(e); break;
                case EventType.Super: Unleash(e); break;
                case EventType.Revive: heroes[e.Index].Flash(Hex("#7dff5a"), 0.8f); break;
                case EventType.Hit: Struck(e); break;
                case EventType.Hurt: Hurt(e); break;
                case EventType.Boom: rig.Punch(1); rig.Shake(0.8f); break;
                case EventType.Bog: rig.Shake(0.5f); break;
                case EventType.Slam: rig.Shake(e.Amount > 0 ? 0.35f : 0.5f); break;
                case EventType.Gnaw: goals.Gnaw(); break;
                case EventType.FlowerHit: Rattle(e.X, e.Z); break;
            }
        }

        private void Rattle(double x, double z) => world.Flowers.Find(f => f.Flower.X == x && f.Flower.Z == z)?.Hit();

        private void Unleash(in SimEvent e)
        {
            heroes[e.Index].Act("super", 1.3f);
            effects.Unleash(At(hunt.Heroes[e.Index]), e.Hero);
            supers.Begin(e.Index);
            if (!Followed(e.Index)) return;
            rig.Punch(1.3f);
            rig.Shake(0.45f);
        }

        /// <summary>Vrai pour le champion que suit la caméra.</summary>
        private bool Followed(int index) => index == (hunt.Player?.Index ?? 0);

        /// <summary>Le geste s'arrête un instant sur ce qu'il touche, et la vue suit le coup.</summary>
        private void Land(in SimEvent e)
        {
            var at = new Vec(e.X, e.Z);
            for (int i = 0; i < heroes.Length; i++)
            {
                if (heroes[i].Id != e.Hero || Geo.Distance(hunt.Heroes[i], at) > LandReach) continue;
                heroes[i].Hold(e.Flag ? HeavyHold : LightHold);
                if (!Followed(i) || Ui.ReduceMotion) return;
                rig.Kick(Direction(Geo.AngleTo(hunt.Heroes[i], at)), e.Flag ? 0.3f : 0.12f);
                if (e.Flag) rig.Punch(0.35f);
                return;
            }
        }

        private void Struck(in SimEvent e)
        {
            Land(e);
            if (e.Part == Part.Critter || !hunt.Foe) return;
            lizard.Flash(e.Flag ? Hex("#fff13a") : Color.white, e.Flag ? 0.42f : 0.14f);
            if (e.Flag) lizard.Flinch();
        }

        private void Hurt(in SimEvent e)
        {
            HeroPuppet hero = heroes[e.Index];
            hero.Flash(Hex("#ff2b5e"), 0.7f);
            hero.Recoils(-hero.Root.forward);
            if (hunt.Heroes[e.Index].Swing <= 0) hero.Act("aie", 1.2f, 0);
            if (hunt.Player != null && e.Index == hunt.Player.Index) rig.Shake(0.35f);
        }
    }

    /// <summary>Portière de Roz figée debout, telle qu'elle la plante pendant son super.</summary>
    public static class DoorMesh
    {
        private const float PlantedAt = 0.3f;
        private static Mesh mesh;

        public static Mesh Bake(Library look)
        {
            if (mesh != null) return mesh;
            var go = Object.Instantiate(look.heroes[(int)HeroId.Roz].prefab);
            go.transform.SetPositionAndRotation(Vector3.zero, Puppet.Upright * go.transform.rotation);
            var anim = go.GetComponentInChildren<Animation>();
            anim.Play("super");
            anim["super"].time = PlantedAt;
            anim.Sample();
            foreach (SkinnedMeshRenderer r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (r.name != "Arme") continue;
                mesh = new Mesh { name = "Portière" };
                r.BakeMesh(mesh, true);
                Matrix4x4 place = r.transform.localToWorldMatrix;
                Vector3[] points = mesh.vertices, normals = mesh.normals;
                for (int i = 0; i < points.Length; i++)
                {
                    points[i] = place.MultiplyPoint3x4(points[i]);
                    normals[i] = place.MultiplyVector(normals[i]).normalized;
                }
                mesh.vertices = points;
                mesh.RecalculateBounds();
                Vector3 middle = mesh.bounds.center;
                for (int i = 0; i < points.Length; i++) points[i] -= new Vector3(middle.x, 0, middle.z);
                mesh.vertices = points;
                mesh.normals = normals;
                mesh.RecalculateBounds();
            }
            Object.DestroyImmediate(go);
            return mesh;
        }
    }
}
