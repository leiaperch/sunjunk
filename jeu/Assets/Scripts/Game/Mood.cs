using UnityEngine;
using UnityEngine.Rendering;
using static Coop.Game.Space3;

namespace Coop.Game
{
    /// <summary>Lumière du désert : soleil chaud, ombres colorées, brume au loin.</summary>
    public sealed class Mood
    {
        private readonly Light sun;

        public Mood(Transform parent)
        {
            var go = new GameObject("Soleil");
            go.transform.SetParent(parent, false);
            sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 1;
            sun.shadowBias = 0.6f;
            sun.shadowNormalBias = 0.5f;
            sun.color = Color.white;
            sun.intensity = 1;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
            Wear(Scenery.Of(Coop.Sim.ArenaId.Dunes));
        }

        /// <summary>Prend les couleurs d'une arène.</summary>
        public void Wear(Scenery scenery)
        {
            Shader.SetGlobalColor("_CoopSky", scenery.Above);
            Shader.SetGlobalColor("_CoopGround", scenery.Below);
            Shader.SetGlobalColor("_CoopSun", scenery.Sun);
            Shader.SetGlobalColor("_CoopRim", scenery.Rim);
            Color haze = scenery.Haze.linear;
            haze.a = 0.9f;
            Shader.SetGlobalColor("_CoopHaze", haze);
        }

        /// <summary>Oriente le soleil selon la vue, pour garder les ombres vers le bas de l'écran.</summary>
        /// <param name="height">Hauteur du soleil ; plus basse, elle éclaire les visages.</param>
        public void Aim(float turn, float near, float far, float height = 34)
        {
            sun.transform.rotation = Quaternion.LookRotation(-At(-Mathf.Sin(turn) * 13 - Mathf.Cos(turn) * 16, height, Mathf.Cos(turn) * 13 - Mathf.Sin(turn) * 16));
            Shader.SetGlobalVector("_CoopHazeRange", new Vector4(near, 1f / (far - near), 0, 0));
        }
    }
}
