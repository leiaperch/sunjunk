using UnityEngine;

namespace Coop.Game
{
    /// <summary>Modèle animé : lecture des clips et éclats de couleur.</summary>
    public class Puppet
    {
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        /// <summary>Le modèle regarde vers -X à l'import ; ce quart de tour le met face à +Z.</summary>
        public static readonly Quaternion Upright = Quaternion.Euler(0, 90, 0);
        private const float FlashFade = 5;

        public readonly Transform Root;
        protected readonly Animation Anim;
        protected readonly Material Body, Gear, Costume, Linen;
        protected readonly Transform Model;
        private Color flash = Color.clear;
        private string current;

        protected Puppet(string name, Library.Model model, Transform parent)
        {
            Root = new GameObject(name).transform;
            Root.SetParent(parent, false);
            Model = Object.Instantiate(model.prefab, Root).transform;
            Model.name = "Modèle";
            Model.localRotation = Upright * Model.localRotation;
            Anim = Model.GetComponentInChildren<Animation>();
            Anim.playAutomatically = false;
            Anim.cullingType = AnimationCullingType.AlwaysAnimate;
            Body = new Material(model.body);
            Gear = model.gear != null ? new Material(model.gear) : null;
            Costume = model.costume != null ? new Material(model.costume) : null;
            Linen = model.linen != null ? new Material(model.linen) : null;
            foreach (SkinnedMeshRenderer r in Model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.sharedMaterial = r.name == "Arme" && Gear != null ? Gear : r.name == "Tenue" && Costume != null ? Costume : r.name == "Linge" && Linen != null ? Linen : Body;
                r.updateWhenOffscreen = false;
                r.localBounds = new Bounds(Vector3.up, Vector3.one * 12);
                r.quality = SkinQuality.Bone4;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            }
        }

        protected Renderer Part(string name)
        {
            foreach (SkinnedMeshRenderer r in Model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.name == name) return r;
            return null;
        }

        protected Transform Bone(string name)
        {
            foreach (Transform t in Model.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        /// <summary>Passe au clip donné en fondu ; ne fait rien s'il tourne déjà.</summary>
        protected void Loop(string clip, float speed = 1, float fade = 0.18f)
        {
            Anim[clip].speed = speed;
            if (current == clip) return;
            current = clip;
            Anim.CrossFade(clip, fade);
        }

        /// <summary>Joue un clip depuis `from` secondes et le reprend s'il tournait déjà.</summary>
        protected void Once(string clip, float speed = 1, float from = 0, float fade = 0.1f)
        {
            Anim[clip].speed = speed;
            Anim[clip].time = from;
            current = clip;
            Anim.CrossFade(clip, fade);
        }

        protected bool Playing(string clip) => current == clip && Anim[clip].time < Anim[clip].length - 0.02f;

        public void Flash(Color colour, float force)
        {
            flash = colour;
            flash.a = force;
        }

        protected void FadeFlash(float dt)
        {
            flash.a = Mathf.Max(0, flash.a - dt * FlashFade * Mathf.Max(0.2f, flash.a));
            Body.SetColor(FlashId, flash);
            if (Gear != null) Gear.SetColor(FlashId, flash);
            if (Costume != null) Costume.SetColor(FlashId, flash);
            if (Linen != null) Linen.SetColor(FlashId, flash);
        }
    }
}
