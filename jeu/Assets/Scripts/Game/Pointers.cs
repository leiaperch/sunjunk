using System.Collections.Generic;
using Coop.Sim;
using Coop.UI;
using UnityEngine;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>Anneaux sous les champions, flèche du point faible et aperçu de visée.</summary>
    public sealed class Pointers
    {
        public static readonly Color[] Team = { Hex("#ff8a2a"), Hex("#3f62ff"), Hex("#ff2e88"), Hex("#2fdc9a"), Hex("#ffd21f"), Hex("#ff7d62"), Hex("#9a5cff"), Hex("#5fe3b8") };
        private static readonly Color Good = Hex("#fff13a"), Waiting = Hex("#c9b8e8");
        private const float RoleAhead = 0.9f, DoorAhead = 1.6f, DoorRadius = 1.7f, RayHalf = 0.3f, FloorTone = 0.42f, OwnTone = 0.72f, FangTurn = 40;
        private const float GoalHeight = 2.4f, FlowerHeight = 3, LizardHeight = 4.3f, GoalSwell = 0.08f;
        private const int FangCount = 8;

        private readonly Hunt hunt;
        private readonly Mark[] rings, floors;
        private readonly Mark line, disc, goal;
        private readonly Dictionary<double, Mark> fans = new Dictionary<double, Mark>();
        private readonly Transform weak, parent;
        private readonly Library look;
        private readonly Mesh ribbon = new Mesh { name = "Trajectoire" };
        private readonly MarbleTrace trace = new MarbleTrace();
        private readonly List<Vector3> path = new List<Vector3>();

        public Pointers(Hunt hunt, Library look, Transform parent)
        {
            this.hunt = hunt;
            this.look = look;
            this.parent = parent;
            Mesh ring = FlatShapes.Ring(0.86f, 1);
            Mesh fangs = hunt.Versus != null ? FlatShapes.Fangs(FangCount) : null, floor = hunt.Versus != null ? FlatShapes.Disc() : null;
            rings = new Mark[hunt.Heroes.Count];
            floors = new Mark[rings.Length];
            for (int i = 0; i < rings.Length; i++)
            {
                Hero h = hunt.Heroes[i];
                rings[i] = new Mark(parent, look.mark, Goals.Rival(hunt, h) ? fangs : ring, Ring(h), null, 6);
                if (hunt.Versus != null) floors[i] = new Mark(parent, look.mark, floor, Goals.Rival(hunt, h) ? Things.Clear(Goals.Theirs, FloorTone) : Things.Clear(Goals.Ours, OwnTone), null, 5);
            }
            line = new Mark(parent, look.mark, ribbon, Color.white, null, 7);
            disc = new Mark(parent, look.mark, FlatShapes.Disc(), Things.Clear(Color.white, 0.35f), Color.white, 7);
            if (hunt.Lesson != null) goal = new Mark(parent, look.mark, FlatShapes.Ring(0.84f, 1), Ui.Night2, null, 6);
            var kit = new MeshKit();
            kit.Lathe(new[] { new Vector2(0.001f, -0.7f), new Vector2(0.55f, 0.35f), new Vector2(0.42f, 0.5f), new Vector2(0.001f, 0.5f) }, MeshKit.Flat(Good), 14);
            weak = World.Solid("Point faible", kit.Build("Flèche"), look.paint, parent, false).transform;
        }

        /// <summary>Le joueur en blanc ; en affrontement les alliés en bleu et les adversaires en rouge.</summary>
        private Color Ring(Hero h)
        {
            if (h == hunt.Player) return Color.white;
            if (hunt.Versus == null) return Things.Clear(Team[(int)h.Id], 0.75f);
            return Things.Clear(h.Side == (hunt.Player?.Side ?? 0) ? Goals.Ours : Goals.Theirs, 1);
        }

        public void Tick(float time)
        {
            for (int i = 0; i < rings.Length; i++)
            {
                Hero h = hunt.Heroes[i];
                float pulse = h.Ready && h.Up ? 1.15f + Mathf.Sin(time * 8) * 0.12f : 1;
                bool rival = Goals.Rival(hunt, h);
                Vector3 size = Vector3.one * (((float)h.R + (rival ? 0.85f : 0.45f)) * pulse);
                rings[i].Place(At(h, 0.1f), rival && !Ui.ReduceMotion ? Quaternion.Euler(0, time * FangTurn, 0) : Quaternion.identity, size);
                floors[i]?.Place(At(h, 0.098f), Quaternion.identity, size);
            }
            if (hunt.Lesson != null)
            {
                Guide(hunt.Lesson, time);
                return;
            }
            if (hunt.Quest != null && hunt.Quest.Nests.Count > 0)
            {
                Over(hunt.Quest.Nests.Find(Shaded), 3.4f, time);
                return;
            }
            if (hunt.Quest?.Boss != null)
            {
                Boss open = hunt.Quest.Bosses.Find(b => b.Hp > 0 && Spot(b) != null) ?? hunt.Quest.Boss;
                Critter soft = open.Hp > 0 ? Spot(open) : null;
                Over(soft, open is Caterpillar || soft != open ? 3.9f : 5.4f, time);
                return;
            }
            Lizard lizard = hunt.Lizard;
            bool shown = hunt.Foe && !lizard.Underground && lizard.State != LizardState.Bask && lizard.State != LizardState.Dead && lizard.State != LizardState.Dig && lizard.State != LizardState.Emerge;
            if (weak.gameObject.activeSelf != shown) weak.gameObject.SetActive(shown);
            if (!shown) return;
            LizardPart spot = lizard.WeakSpot();
            float y = spot.Part == Part.Tail ? 2.9f : 4.3f;
            weak.localPosition = At(spot, y + Mathf.Sin(time * 7) * 0.2f);
            weak.localRotation = Quaternion.Euler(0, time * 170, 0);
        }

        private static readonly System.Predicate<Critter> Loose = c => c.Kind == CritterKind.Wagon && c.Hp > 0 && c.Weak;

        private static readonly System.Predicate<Nest> Shaded = n => n.Hp > 0 && n.Weak;

        /// <summary>Endroit où frapper un grand monstre : lui quand il est fragile, la tête de l'Autruche ou un wagon décroché ; sinon nul.</summary>
        private Critter Spot(Boss boss)
        {
            Critter spot = boss.Weak ? boss : boss is Ostrich ostrich && ostrich.Head.Out ? ostrich.Head : boss is Caterpillar ? hunt.Critters.Find(Loose) : null;
            return spot != null && spot.Hp > 0 ? spot : null;
        }

        /// <summary>Montre ce que désigne la consigne, avec un cercle au sol pour le point à rejoindre.</summary>
        private void Guide(Lesson lesson, float time)
        {
            Body at = hunt.Over ? null : lesson.Target;
            bool walk = lesson.Step == LessonStep.Walk;
            Over(at, lesson.Step == LessonStep.Flower ? FlowerHeight : walk || !lesson.Met ? GoalHeight : LizardHeight, time);
            goal.Visible = at != null && walk;
            if (!goal.Visible) return;
            float swell = Ui.ReduceMotion ? 1 : 1 + GoalSwell * Mathf.Sin(time * 5);
            goal.Place(At(at, 0.12f), Quaternion.identity, Vector3.one * ((float)at.R * swell));
        }

        private void Over(Body spot, float height, float time)
        {
            bool shown = spot != null;
            if (weak.gameObject.activeSelf != shown) weak.gameObject.SetActive(shown);
            if (!shown) return;
            weak.localPosition = At(spot, height + Mathf.Sin(time * 7) * 0.2f);
            weak.localRotation = Quaternion.Euler(0, time * 170, 0);
        }

        public void Hide()
        {
            line.Visible = false;
            disc.Visible = false;
            foreach (Mark fan in fans.Values) fan.Visible = false;
        }

        public void Show(Hero hero, in Aim aim)
        {
            Hide();
            if (!hero.Up) return;
            bool ready = aim.Special ? hero.Ready : hero.Cooldown <= 0.25;
            Color colour = ready ? Color.white : Waiting;
            SuperSpec super = hero.Spec.Super;
            if (hero.Id == HeroId.Carom) Trajectory(hero, aim, colour);
            else if (aim.Special && hero.Id == HeroId.Roz) Spot(hero.Position.Along(aim.Angle, DoorAhead), DoorRadius);
            else if (aim.Special && (hero.Id == HeroId.Drip || hero.Id == HeroId.Mizzle)) Spot(hero.Position.Along(aim.Angle, System.Math.Min(aim.Reach, super.Reach)), (float)super.Radius);
            else if (aim.Special && (hero.Id == HeroId.Bumper || hero.Id == HeroId.Lido)) Spot(hero.Position, (float)super.Radius);
            else if (hero.Id == HeroId.Glare) Ray(hero, aim.Angle, (float)(aim.Special ? super.Range : hero.Weapon.Range), aim.Special ? (float)super.Radius : RayHalf, colour);
            else Fan(hero, aim.Angle, aim.Special ? super.Half : hero.Weapon.Half, (aim.Special ? super.Range : hero.Weapon.Range) + 0.6, colour);
        }

        /// <summary>Couloir du rayon de Glare.</summary>
        private void Ray(Hero hero, double angle, float range, float half, Color colour)
        {
            path.Clear();
            path.Add(At(hero, 0.12f));
            path.Add(At(hero.Position.Along(angle, range), 0.12f));
            FlatShapes.Ribbon(ribbon, path, half);
            line.Colour = Things.Clear(colour, 0.5f);
            line.Place(Vector3.zero, Quaternion.identity, Vector3.one);
        }

        private void Trajectory(Hero hero, in Aim aim, Color colour)
        {
            AttackSpec spec = aim.Special ? hero.Spec.Super.Marble : hero.Weapon;
            trace.Run(hero.Position.Along(aim.Angle, RoleAhead), aim.Angle, spec, hunt.Solids, hunt.Doors, hunt.Lizard);
            bool good = aim.Special ? trace.Bounces > 0 && trace.Part == hunt.Lizard.WeakSpot().Part : trace.Part != null;
            path.Clear();
            foreach (Vec p in trace.Points) path.Add(At(p, 0));
            FlatShapes.Ribbon(ribbon, path, 0.11f);
            line.Colour = good ? Good : colour;
            line.Place(Vector3.up * 0.14f, Quaternion.identity, Vector3.one);
        }

        private void Spot(Vec at, float radius) => disc.Place(At(at, 0.12f), Quaternion.identity, Vector3.one * radius);

        private void Fan(Hero hero, double angle, double half, double range, Color colour)
        {
            if (!fans.TryGetValue(half, out Mark fan)) fans[half] = fan = new Mark(parent, look.mark, FlatShapes.Fan((float)half), Color.white, null, 7);
            fan.Colour = Things.Clear(colour, 0.34f);
            fan.Place(At(hero, 0.12f), Facing(angle), Vector3.one * (float)range);
        }
    }
}
