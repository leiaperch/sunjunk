using Coop.Sim;
using UnityEngine;
using EventType = Coop.Sim.EventType;

namespace Coop.UI
{
    /// <summary>Sons de la partie, synthétisés au démarrage et joués par un petit groupe de sources.</summary>
    public sealed class Sounds : MonoBehaviour
    {
        private const string Key = "coop.sound";
        private const int Voices = 10;
        /// <summary>Écart de hauteur tiré pour les sons qui se répètent.</summary>
        private const float Jitter = 0.09f;
        private const int HitsPerNote = 4;

        /// <summary>Montée des coups avec la série, en demi-tons d'une gamme pentatonique.</summary>
        private static readonly int[] Climb = { 0, 2, 4, 7, 9 };

        private const float TrickGap = 0.14f;

        /// <summary>Son de chaque bricolage, trois par champion. Vide pour ceux qui agissent en continu.</summary>
        private static readonly Cue?[] Tricks =
        {
            Cue.Bell, null, Cue.Honk, Cue.Break, null, Cue.Clang, Cue.Bounce4, Cue.Pop, Cue.Bounce5, Cue.Bounce2, null, Cue.Splash,
            Cue.Bounce1, Cue.Honk, Cue.Whistle, Cue.Dash, Cue.HitWeak, Cue.Pop, null, Cue.Cactus, null, null, Cue.Break, Cue.Cactus,
        };

        private AudioClip[] clips;
        private AudioSource[] sources;
        private int next;
        private Cue roar = Cue.Roar;
        private bool on;
        private float tricked;

        public bool Enabled
        {
            get => on;
            set
            {
                on = value;
                PlayerPrefs.SetInt(Key, value ? 1 : 0);
                PlayerPrefs.Save();
                if (value) return;
                foreach (AudioSource source in sources) source.Stop();
            }
        }

        public static Sounds Create(GameObject host) => host.AddComponent<Sounds>();

        private void Awake()
        {
            on = PlayerPrefs.GetInt(Key, 1) != 0;
            clips = new AudioClip[(int)Cue.Click + 1];
            for (int i = 0; i < clips.Length; i++)
            {
                float[] data = SoundSynth.Render((Cue)i);
                clips[i] = AudioClip.Create(((Cue)i).ToString(), data.Length, 1, SoundSynth.Rate, false);
                clips[i].SetData(data, 0);
            }
            sources = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                sources[i] = gameObject.AddComponent<AudioSource>();
                sources[i].playOnAwake = false;
                sources[i].spatialBlend = 0;
            }
        }

        private void OnDestroy()
        {
            foreach (AudioClip clip in clips) Destroy(clip);
        }

        /// <summary>Donne au monstre du mode sa propre voix.</summary>
        public void Tune(ModeId mode) => roar = mode switch
        {
            ModeId.Crab => Cue.Bell,
            ModeId.Ostrich => Cue.Honk,
            ModeId.Cat => Cue.Meow,
            ModeId.Caterpillar => Cue.Whistle,
            ModeId.Octopus => Cue.Bell,
            ModeId.Mole => Cue.Honk,
            _ => Cue.Roar,
        };

        /// <param name="player">Rang du héros joué, ou -1 : les sons propres au joueur suivent alors le rang 0.</param>
        /// <param name="streak">Coups d'affilée du joueur : le son des coups monte avec eux dans la gamme.</param>
        public void React(in SimEvent e, int player, int streak)
        {
            bool mine = e.Index == Mathf.Max(0, player);
            switch (e.Type)
            {
                case EventType.Swing: if (mine) Play(Cue.Swing); break;
                case EventType.Hit: Play(e.Flag ? Cue.HitWeak : Cue.Hit, Mathf.Pow(2, Climb[Mathf.Min(streak / HitsPerNote, Climb.Length - 1)] / 12f)); break;
                case EventType.Clang: Play(Cue.Clang); break;
                case EventType.Bounce: Play(Cue.Bounce1 + Mathf.Clamp(e.Index, 1, 5) - 1); break;
                case EventType.FlowerHit: Play(Cue.FlowerHit); break;
                case EventType.FlowerDown: Play(Cue.FlowerDown); break;
                case EventType.SunFull: Play(Cue.SunFull); break;
                case EventType.Windup: Play(Cue.Windup); break;
                case EventType.Dash: Play(Cue.Dash); break;
                case EventType.Sweep: Play(Cue.Sweep); break;
                case EventType.Roar: Play(roar); break;
                case EventType.Emerge: Play(Cue.Emerge); break;
                case EventType.Stun: Play(Cue.Stun); break;
                case EventType.Break: Play(Cue.Break); break;
                case EventType.Splash: Play(Cue.Splash); break;
                case EventType.Hurt: if (mine) Play(Cue.Hurt); break;
                case EventType.Down: Play(Cue.Down); break;
                case EventType.Revive: Play(Cue.Revive); break;
                case EventType.Super: if (mine) Super(e.Hero); break;
                case EventType.Tinker: if (mine) Play(Cue.BetWon); break;
                case EventType.Trick: Trick(e.Hero, e.Index); break;
                case EventType.Bet: Play(e.Flag ? Cue.BetWon : Cue.BetLost); break;
                case EventType.Scrap: Play(Cue.Scrap); break;
                case EventType.Cactus: Play(Cue.Cactus); break;
                case EventType.Pop: Play(Cue.Pop); break;
                case EventType.Stage:
                    if (e.Stage == Stage.Won) Play(Cue.Won);
                    else if (e.Stage == Stage.Lost) Play(Cue.Lost);
                    break;
            }
        }

        public void Click() => Play(Cue.Click);

        public void Super(HeroId hero) => Play(Cue.SuperRoz + (int)hero);

        /// <summary>Son d'un bricolage, espacé pour ne pas couvrir les coups.</summary>
        private void Trick(HeroId hero, int slot)
        {
            Cue? cue = Tricks[(int)hero * Tinkers.PerHero + slot];
            if (cue == null || Time.unscaledTime - tricked < TrickGap) return;
            tricked = Time.unscaledTime;
            Play(cue.Value);
        }

        private static bool Repeated(Cue cue) => cue is Cue.Swing or Cue.Hit or Cue.HitWeak or Cue.Clang or Cue.Splash or Cue.Scrap or Cue.Pop or Cue.Windup;

        private void Play(Cue cue, float pitch = 1)
        {
            if (!on) return;
            AudioSource source = sources[next];
            next = (next + 1) % Voices;
            source.clip = clips[(int)cue];
            source.pitch = pitch > 1 ? pitch : Repeated(cue) ? Random.Range(1 - Jitter, 1 + Jitter) : 1;
            source.Play();
        }
    }
}
