using UnityEngine;

namespace Coop.UI
{
    /// <summary>Musique de fond : un morceau en boucle, enchaîné en fondu avec le suivant.</summary>
    public sealed class Music : MonoBehaviour
    {
        private const string Key = "coop.music";
        private const float Loudness = 0.34f, FadeTime = 0.8f;

        private AudioSource source;
        private AudioClip wanted;
        private bool on;

        public bool Enabled
        {
            get => on;
            set
            {
                on = value;
                PlayerPrefs.SetInt(Key, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static Music Create(GameObject host) => host.AddComponent<Music>();

        /// <param name="clip">Morceau à jouer, ou nul pour le silence.</param>
        public void Play(AudioClip clip) => wanted = clip;

        private void Awake()
        {
            on = PlayerPrefs.GetInt(Key, 1) != 0;
            source = gameObject.AddComponent<AudioSource>();
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.volume = 0;
        }

        private void Update()
        {
            AudioClip next = on ? wanted : null;
            bool same = source.clip == next;
            source.volume = Mathf.MoveTowards(source.volume, same && next != null ? Loudness : 0, Loudness / FadeTime * Time.unscaledDeltaTime);
            if (same || source.volume > 0) return;
            source.Stop();
            source.clip = next;
            if (next != null) source.Play();
        }
    }
}
