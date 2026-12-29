using UnityEngine;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>Rayon de Glare : un cœur blanc dans une gaine qui coule, plus large et plus rouge quand il chauffe.</summary>
    public sealed class BeamView
    {
        private const float Height = 1.45f, Ahead = 0.75f, Fade = 0.1f, Sheath = 0.8f, Inner = 0.36f, Halo = 2.6f, Floor = 2.4f, Ground = 0.14f;
        private static readonly Color Cool = Hex("#ffc21f"), Hot = Hex("#ff3a1a"), Core = Hex("#fff0a0");

        private readonly Volume sheath, core, halo, floor;
        private Vector3 from;
        private float angle, length, width, heat, left;

        public BeamView(Library look, Transform parent)
        {
            Mesh tube = GlowShapes.Tube(), square = GlowShapes.Square();
            sheath = new Volume(parent, look.energy, tube, 1).Set("_Soft", 0.75f).Set("_White", 0.75f).Set("_Boil", 0.22f).Set("_Flow", 26);
            core = new Volume(parent, look.energy, tube, 2).Set("_Soft", 0.5f).Set("_White", 2).Set("_Boil", 0.1f).Set("_Flow", 34);
            sheath.Material.SetVector("_Freq", new Vector4(1.6f, 1.6f, 9, 0));
            core.Material.SetVector("_Freq", new Vector4(1.2f, 1.2f, 7, 0));
            halo = new Volume(parent, look.glow, square, -30).Set("_Streak", 1).Set("_Core", 0).Set("_Pull", 0).Set("_Cover", 0.45f);
            floor = new Volume(parent, look.glow, square, -100).Set("_Core", 0).Set("_Pull", 0).Set("_Cover", 0.5f);
        }

        public void Fire(Vector3 at, float towards, float reach, float half, float warmth, float hold)
        {
            from = at;
            angle = towards;
            length = Mathf.Max(0.5f, reach - Ahead);
            width = half;
            heat = Mathf.Clamp01(warmth);
            left = hold;
        }

        /// <summary>Garde le rayon accroché au miroir pendant que Glare se déplace.</summary>
        public void Follow(Vector3 at) => from = at;

        public void Tick(float dt, float time)
        {
            left -= dt;
            bool lit = left > 0;
            sheath.Visible = core.Visible = halo.Visible = floor.Visible = lit;
            if (!lit) return;
            float beat = (1 + Mathf.Sin(time * 46) * 0.12f) * Mathf.Clamp01(left / Fade), wide = width * beat;
            Quaternion facing = Facing(angle);
            Vector3 start = from + Direction(angle) * Ahead, middle = start + Direction(angle) * (length * 0.5f);
            Color warm = Color.Lerp(Cool, Hot, heat);
            sheath.Colour = warm;
            sheath.Place(start + Vector3.up * Height, facing, new Vector3(wide * Sheath, wide * Sheath, length));
            core.Colour = Core;
            core.Place(start + Vector3.up * Height, facing, new Vector3(wide * Inner, wide * Inner, length));
            warm.a = 0.8f;
            halo.Colour = warm;
            halo.Place(middle + Vector3.up * Height, facing, new Vector3(wide * Halo, wide * Halo, length * 0.62f));
            warm.a = 0.55f;
            floor.Colour = warm;
            floor.Place(new Vector3(middle.x, Ground, middle.z), facing * Quaternion.Euler(90, 0, 0), new Vector3(wide * Floor, length * 0.6f, 1));
        }
    }
}
