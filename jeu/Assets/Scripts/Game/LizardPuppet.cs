using Coop.Sim;
using UnityEngine;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>Le lézard à l'écran : ses clips suivent l'état de la simulation, ses cornes montrent sa charge.</summary>
    public sealed class LizardPuppet : Puppet
    {
        private const float WalkStride = 3.3f, TurnRate = 10, FlinchPause = 1.6f;
        private static readonly int ChargeId = Shader.PropertyToID("_Charge"), HornId = Shader.PropertyToID("_Horn");
        private static readonly Color Gold = new Color(1, 0.62f, 0.1f), Danger = new Color(1, 0.2f, 0.12f);

        private readonly Renderer[] horns, all;
        private readonly Renderer tail;
        private readonly Debris debris;
        private LizardState last = LizardState.Bask;
        private LizardAttack attack;
        private bool released;
        private float angle, sun = 1, flinch;

        public LizardPuppet(Library look, Transform parent, Debris debris) : base("Lézard", look.lizard, parent)
        {
            this.debris = debris;
            horns = new[] { Part("Corne.L"), Part("Corne.R") };
            tail = Part("Queue");
            all = Model.GetComponentsInChildren<Renderer>();
            Loop("bronze");
        }

        public void Roar() => Once("rugit");

        public void Flinch()
        {
            if (flinch > 0 || (last != LizardState.Hunt && last != LizardState.SeekSun) || Playing("rugit")) return;
            flinch = FlinchPause;
            Once("aie", 1.3f, 0, 0.06f);
        }

        /// <summary>Fait sauter la corne ou la queue touchée.</summary>
        public void Break(Part part, Vector3 from)
        {
            Renderer r = part == Coop.Sim.Part.Tail ? tail : horns[0].enabled ? horns[0] : horns[1];
            if (!r.enabled) return;
            debris.Throw((SkinnedMeshRenderer)r, Body, (r.bounds.center - from).normalized);
            r.enabled = false;
        }

        public void Place(Lizard lizard, float dt, float time)
        {
            flinch -= dt;
            if (angle == 0) angle = (float)lizard.Angle;
            angle = Mathf.LerpAngle(angle * Mathf.Rad2Deg, (float)lizard.Angle * Mathf.Rad2Deg, Damp(TurnRate, dt)) * Mathf.Deg2Rad;
            Root.SetLocalPositionAndRotation(At(lizard), Facing(angle));
            Animate(lizard);
            last = lizard.State;
            sun = Mathf.Lerp(sun, (float)lizard.Sun, Damp(6, dt));
            Body.SetFloat(ChargeId, sun < 0.03f ? -1 : sun);
            Body.SetColor(HornId, Color.Lerp(Gold, Danger, lizard.Full ? 0.55f + 0.45f * Mathf.Sin(time * 9) : 0));
            FadeFlash(dt);
        }

        private void Animate(Lizard lizard)
        {
            bool entered = lizard.State != last;
            Show(!lizard.Underground, lizard);
            switch (lizard.State)
            {
                case LizardState.Bask: Loop("bronze"); break;
                case LizardState.Hunt:
                case LizardState.SeekSun: Walk(lizard); break;
                case LizardState.Attack: Strike(lizard.Attack); break;
                case LizardState.Stun:
                    if (entered) Once("assomme", 1.4f, 0, 0.05f);
                    else if (!Playing("assomme")) Loop("sonne");
                    break;
                case LizardState.Dig: if (entered) Once("creuse", 1); break;
                case LizardState.Emerge: if (entered) Once("sort", 1.55f, 0, 0); break;
                case LizardState.Dead: if (entered) Once("meurt"); break;
            }
            if (lizard.State != LizardState.Attack) attack = null;
        }

        private void Walk(Lizard lizard)
        {
            if (Playing("rugit") || Playing("aie") || Playing("sort")) return;
            if (lizard.Moving > 0.4) Loop("marche", Mathf.Clamp((float)lizard.Moving / WalkStride, 0.7f, 1.8f), 0.25f);
            else Loop("repos", 1, 0.3f);
        }

        private void Strike(LizardAttack a)
        {
            if (a == null) return;
            bool fresh = a != attack;
            if (fresh) released = false;
            attack = a;
            string name = a.Kind == AttackKind.Charge ? "charge" : a.Kind == AttackKind.Sweep ? "balaye" : "crache";
            if (!a.Released)
            {
                if (fresh) Once(name + "_prep", Anim[name + "_prep"].length / (float)a.Windup, 0, 0.15f);
                released = false;
                return;
            }
            if (released) return;
            released = true;
            if (a.Kind == AttackKind.Charge) Loop("charge", 1.2f, 0.06f);
            else Once(name, 1, 0, 0.05f);
        }

        private void Show(bool visible, Lizard lizard)
        {
            foreach (Renderer r in all)
            {
                bool there = visible && !(r == tail && lizard.TailBroken) && !(r == horns[0] && lizard.HornsLeft < 2) && !(r == horns[1] && lizard.HornsLeft < 1);
                if (r.enabled != there) r.enabled = there;
            }
        }
    }
}
