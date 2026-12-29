using System;
using UnityEngine;

namespace Coop.Game
{
    /// <summary>Références aux modèles, matières et polices, remplies par l'éditeur.</summary>
    public sealed class Library : ScriptableObject
    {
        [Serializable]
        public sealed class Model
        {
            public GameObject prefab;
            public Material body, gear, costume, linen;
            [Tooltip("Instant du tir dans chaque clip, en secondes.")] public string[] fireClips;
            public float[] fireTimes;

            public float Fire(string clip, float otherwise)
            {
                int i = Array.IndexOf(fireClips, clip);
                return i < 0 ? otherwise : fireTimes[i];
            }
        }

        public Model[] heroes;
        public Model lizard;
        [Tooltip("Nuage que Mizzle promène en laisse.")] public GameObject cloud;
        public Material paint, sand, water, mark, puff, wave, glow, streak, energy, smoke, liquid, scorch, puddle, trail;
        public Texture2D[] portraits;
        public Texture2D prey, loading;
        public AudioClip homeMusic, huntMusic, poolsMusic, yardMusic, bossMusic, duelMusic;

        /// <summary>Morceau d'une partie : les affrontements et les grands monstres ont le leur, sinon celui de l'arène.</summary>
        public AudioClip MusicOf(Coop.Sim.Rules rules) => rules.Versus ? duelMusic : rules.Boss && !rules.Foe ? bossMusic : rules.Arena switch
        {
            Coop.Sim.ArenaId.Pools => poolsMusic,
            Coop.Sim.ArenaId.Yard => yardMusic,
            Coop.Sim.ArenaId.Fair => yardMusic,
            _ => huntMusic,
        };
        public Font title, body, strong;
    }
}
