using Coop.Sim;
using Coop.UI;
using UnityEngine;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>Champion à l'écran : course, coups sur le haut du corps, chute et fête.</summary>
    public sealed class HeroPuppet : Puppet
    {
        private const float RunFrom = 0.6f, RunStride = 5.2f, Lead = 0.12f, SwingSpeed = 1.6f, TurnRate = 16, ActFade = 0.14f, ActJoin = 0.13f, ActLeave = 0.24f, HoldSpeed = 0.04f, Lunge = 170, Recoil = 150;
        private const string Top = "Haut";
        private const float BeamFrom = 0.14f, BeamUntil = 0.5f, BeamSpeed = 1.2f, SwimFrom = 0.9f, Surface = 2.2f, PuffRate = 9, PuffFull = 5, AirRate = 34, SunkFrom = 0.75f, Rising = 0.3f;
        private static readonly int PuffId = Shader.PropertyToID("_Puff"), RimId = Shader.PropertyToID("_Rim"), TeamId = Shader.PropertyToID("_Team");
        private const float ReadyRim = 1.9f, ReadyPulse = 0.7f, ReadyBeat = 5.5f;
        private static readonly string[] Acts = { "coup", "super", "aie", "coup_poings" };

        public readonly HeroId Id;
        public readonly Transform Head, Hand;
        private readonly Renderer weapon, costume, linen, trim;
        private readonly Supple supple;
        private readonly Face face;
        private string act;
        private float angle, shown, puff, hold, pace = 1;
        private bool wasUp = true;

        public HeroPuppet(HeroId id, Library look, Transform parent, int skin = 0) : base(id.ToString(), look.heroes[(int)id], parent)
        {
            Id = id;
            Transform allure = new GameObject("Allure").transform;
            allure.SetParent(Root, false);
            Model.SetParent(allure, false);
            supple = Supple.On(Model, allure);
            face = Face.On(Model, id, Body);
            supple.Ahead = face.Ahead;
            weapon = Part("Arme");
            costume = Part("Tenue");
            linen = Part("Linge");
            trim = Part("Parure");
            Dress(skin);
            Head = Bone("head");
            Hand = Bone("hand.R") ?? Head;
            Transform spine = Bone("spine");
            foreach (string clip in Acts)
            {
                if (Anim[clip] == null) continue;
                Anim[clip].layer = 1;
                Anim[clip].wrapMode = WrapMode.ClampForever;
                Anim.AddClip(Anim[clip].clip, clip + Top);
                AnimationState top = Anim[clip + Top];
                top.layer = 1;
                top.wrapMode = WrapMode.ClampForever;
                top.AddMixingTransform(spine, true);
                foreach (Transform t in spine.parent.parent)
                    if (t != spine.parent) top.AddMixingTransform(t, true);
            }
            Loop("repos");
        }

        public void Dress(int skin)
        {
            Skins.Dress(Body, Id, skin);
            Outfit outfit = Skins.Of(Id, skin).Outfit;
            if (costume != null) costume.enabled = outfit == Outfit.School;
            if (linen != null) linen.enabled = outfit == Outfit.Laundry;
            if (trim != null) trim.enabled = outfit == Outfit.None;
        }

        /// <summary>Borde le corps, l'arme et le costume de la couleur d'un camp ; alpha donne la force.</summary>
        public void Side(Color colour)
        {
            foreach (Material part in new[] { Body, Gear, Costume, Linen })
                if (part != null) part.SetColor(TeamId, colour);
        }

        /// <summary>Regarde un point du monde, des yeux et de la tête.</summary>
        public void Watch(Vector3 point)
        {
            face.Watch(point);
            supple.Watch(point);
        }

        /// <summary>Lance un geste. Pendant la course, seul le haut du corps le joue.</summary>
        public void Act(string clip, float speed = SwingSpeed, float from = Lead)
        {
            if (Id == HeroId.Roz && weapon != null && !weapon.enabled && clip == "coup") { clip = "coup_poings"; from = 0; speed = 1.1f; }
            if (Id == HeroId.Glare && clip == "coup")
            {
                speed = BeamSpeed;
                if (act != null && act.StartsWith(clip) && Anim[act].time < BeamUntil)
                {
                    supple.Join(ActJoin);
                    Anim[act].time = BeamFrom;
                    return;
                }
            }
            face.Flash(clip == "aie" ? Face.Mood.Pain : Face.Mood.Fierce, clip == "super" ? 0.9f : 0.42f);
            bool whole = Whole(clip);
            if (whole) speed = 1;
            Begin(shown > RunFrom && !whole ? clip + Top : clip, speed, from);
            hold = 0;
            if (clip.StartsWith("coup")) supple.Push(Root.forward, Lunge);
            else if (clip == "super") supple.Squash(0.5f);
        }

        private bool Whole(string clip) => Id == HeroId.Lido && clip == "super";

        private void Begin(string clip, float speed, float from)
        {
            if (act != null) Anim.Stop(act);
            act = clip;
            pace = speed;
            AnimationState s = Anim[act];
            s.enabled = true;
            s.weight = 1;
            s.time = from;
            s.speed = speed;
            supple.Join(ActJoin);
        }

        /// <summary>Suspend le geste un instant, quand il touche.</summary>
        public void Hold(float seconds) => hold = Mathf.Max(hold, seconds);

        /// <summary>Encaisse un choc venu de la direction donnée.</summary>
        public void Recoils(Vector3 way, float force = 1)
        {
            supple.Push(way, Recoil * force);
            supple.Squash(0.35f * force);
        }

        /// <summary>Écrase puis détend le corps.</summary>
        public void Squash(float force) => supple.Squash(force);

        /// <param name="at">Position affichée, entre deux pas de simulation.</param>
        public void Place(Hero hero, Vector3 at, bool won, float turn, float dt)
        {
            float speed = (float)hero.Speed;
            shown = Mathf.Lerp(shown, speed, Damp(14, dt));
            float goal = won ? Mathf.PI / 2 + turn : (float)hero.Angle;
            angle = Mathf.LerpAngle(angle * Mathf.Rad2Deg, goal * Mathf.Rad2Deg, Damp(TurnRate, dt)) * Mathf.Deg2Rad;
            Root.SetLocalPositionAndRotation(at, Facing(angle));
            if (Id == HeroId.Lido) Swim((float)hero.Under);
            if (Id == HeroId.Bumper) Inflate((float)hero.Scrap / PuffFull, dt);
            Pose(hero.Up, won, hero.HasDoor, dt);
        }

        /// <summary>Cale le plongeon sur le temps restant sous le sable, que le Tuba allonge.</summary>
        private void Swim(float under)
        {
            if (under > 0 && act != "super") Act("super", 1, SwimFrom);
            if (act != "super") return;
            AnimationState s = Anim[act];
            if (under > 0) s.time = Mathf.Min(s.time, Mathf.Max(SwimFrom, Surface - under));
            else if (s.time < Surface && s.time > SwimFrom * 0.5f) s.time = Surface;
        }

        /// <summary>Liseré qui bat quand le super est prêt.</summary>
        public void Shine(bool ready, float time) => Body.SetFloat(RimId, ready ? ReadyRim + ReadyPulse * Mathf.Sin(time * ReadyBeat) : 1);

        /// <summary>Air imposé par le super de Bumper : au-delà de 1 il déborde, sous 0 il est vide. Nul : l'air encaissé.</summary>
        public float? Air { private get; set; }

        /// <summary>Vrai tant que Lido est sous le sable.</summary>
        public bool Buried => Id == HeroId.Lido && act == "super" && Anim[act].time > SunkFrom && Anim[act].time < Surface - Rising;

        /// <summary>Figure du super : hauteur, rotation et écrasement par-dessus le geste.</summary>
        public void Stunt(Vector3 lift, Vector3 turn, float flat)
        {
            if (Ui.ReduceMotion || !wasUp) supple.Stunt(Vector3.zero, Vector3.zero, 0);
            else supple.Stunt(lift, turn, flat);
        }

        /// <summary>Gonfle les airbags de Bumper, de 0 à 1.</summary>
        public void Inflate(float goal, float dt)
        {
            puff = Mathf.Lerp(puff, Air ?? Mathf.Clamp01(goal), Damp(Air.HasValue ? AirRate : PuffRate, dt));
            Body.SetFloat(PuffId, puff);
        }

        /// <summary>Même jeu de poses pour la chasse et pour l'écran de sélection.</summary>
        public void Pose(bool up, bool won, bool armed, float dt)
        {
            if (weapon != null) weapon.enabled = armed;
            if (up) Move(won, armed);
            else if (wasUp) { supple.Stunt(Vector3.zero, Vector3.zero, 0); StopAct(); Once("tombe", 1.3f); }
            else if (!Playing("tombe")) Loop("ko");
            face.Feel(!up ? Face.Mood.Out : won ? Face.Mood.Happy : Face.Mood.Calm);
            wasUp = up;
            supple.Still = !up || won || act == "super";
            supple.Drive(Root.position, Root.eulerAngles.y * Mathf.Deg2Rad, dt);
            if (act != null) Gesture(dt);
            FadeFlash(dt);
        }

        private void Gesture(float dt)
        {
            hold -= dt;
            AnimationState s = Anim[act];
            s.speed = hold > 0 ? pace * HoldSpeed : pace;
            if (s.time > s.length - ActFade * pace) { StopAct(); return; }
            // Parti d'un coup donné à l'arrêt, le champion doit pouvoir courir sans glisser.
            if (shown > RunFrom && !act.EndsWith(Top) && !Whole(act) && Anim[act + Top] != null) Begin(act + Top, pace, s.time);
        }

        private void Move(bool won, bool armed)
        {
            string hands = armed || Anim["repos_poings"] == null ? "" : "_poings";
            if (won) { StopAct(); Loop("victoire"); }
            else if (shown > RunFrom) Loop("course" + hands, Mathf.Clamp(shown / RunStride, 0.6f, 1.6f) * (supple.Backward ? -1 : 1), 0.12f);
            else Loop("repos" + hands);
        }

        /// <summary>Remet le champion au repos, sans geste en cours.</summary>
        public void Settle()
        {
            Anim.Stop();
            act = null;
            shown = 0;
            supple.Rest();
            wasUp = true;
            Once("repos", 1, 0, 0);
        }

        private void StopAct()
        {
            if (act == null) return;
            Anim.Stop(act);
            supple.Join(ActLeave);
            act = null;
        }
    }
}
