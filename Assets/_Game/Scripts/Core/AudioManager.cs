using UnityEngine;

namespace HoleGame
{
    /// <summary>Music + one-shot SFX with simple rate limiting for the frequent "swallow" sounds.</summary>
    public class AudioManager : MonoBehaviour
    {
        [SerializeField] AudioClip m_music;
        [SerializeField] AudioClip[] m_swallowSmall;
        [SerializeField] AudioClip m_swallowBig;
        [SerializeField] AudioClip m_sizeUp;
        [SerializeField] AudioClip m_kill;
        [SerializeField] AudioClip m_eaten;
        [SerializeField] AudioClip m_win;
        [SerializeField] AudioClip m_lose;
        [SerializeField] AudioClip m_click;
        [SerializeField] AudioClip m_tick;
        [SerializeField] AudioClip m_coin;
        [SerializeField, Range(0, 1)] float m_musicVolume = 0.35f;
        [SerializeField, Range(0, 1)] float m_sfxVolume = 0.8f;

        public static AudioManager Instance { get; private set; }

        AudioSource m_musicSource;
        AudioSource[] m_sfx;
        int m_next;
        float m_lastSwallow;
        int m_swallowBurst;

        const string KeyMuted = "hole.muted";
        public bool Muted
        {
            get => PlayerPrefs.GetInt(KeyMuted, 0) == 1;
            set { PlayerPrefs.SetInt(KeyMuted, value ? 1 : 0); AudioListener.volume = value ? 0 : 1; }
        }

        void Awake()
        {
            Instance = this;
            m_musicSource = gameObject.AddComponent<AudioSource>();
            m_musicSource.loop = true;
            m_musicSource.playOnAwake = false;
            m_musicSource.volume = m_musicVolume;
            m_sfx = new AudioSource[8];
            for (int i = 0; i < m_sfx.Length; i++)
            {
                m_sfx[i] = gameObject.AddComponent<AudioSource>();
                m_sfx[i].playOnAwake = false;
            }
            AudioListener.volume = Muted ? 0 : 1;
        }

        public void PlayMusic(bool on)
        {
            if (!m_music) return;
            if (on && !m_musicSource.isPlaying) { m_musicSource.clip = m_music; m_musicSource.Play(); }
            if (!on) m_musicSource.Stop();
        }

        void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (!clip) return;
            var s = m_sfx[m_next];
            m_next = (m_next + 1) % m_sfx.Length;
            s.pitch = pitch;
            s.PlayOneShot(clip, volume * m_sfxVolume);
        }

        AudioClip[] m_chew;

        public void Swallow(int points)
        {
            // Many small items can drop in the same frame: cap the rate and vary the pitch.
            if (Time.unscaledTime - m_lastSwallow < 0.05f) return;
            Chew();
            m_swallowBurst = Time.unscaledTime - m_lastSwallow < 0.4f ? m_swallowBurst + 1 : 0;
            m_lastSwallow = Time.unscaledTime;
            if (points >= 12 && m_swallowBig) Play(m_swallowBig, 0.9f, Random.Range(0.95f, 1.05f));
            else if (m_swallowSmall != null && m_swallowSmall.Length > 0)
                Play(m_swallowSmall[Random.Range(0, m_swallowSmall.Length)], 0.6f, Mathf.Min(1f + m_swallowBurst * 0.04f, 1.4f));
        }

        /// <summary>Cartoon chomp (Resources/Sfx/Chew). At most about six a second, so a burst stays a chew and not a buzz.</summary>
        void Chew()
        {
            if (Time.unscaledTime - m_lastChew < ChewGap) return;
            m_chew ??= Resources.LoadAll<AudioClip>("Sfx/Chew");
            if (m_chew.Length == 0) return;
            m_lastChew = Time.unscaledTime;
            int next = Random.Range(0, m_chew.Length);
            if (next == m_lastChewClip) next = (next + 1) % m_chew.Length;
            m_lastChewClip = next;
            Play(m_chew[next], ChewVolume, Random.Range(0.92f, 1.1f));
        }

        const float ChewGap = 0.16f, ChewVolume = 0.85f;
        float m_lastChew = -1f;
        int m_lastChewClip = -1;

        public void SizeUp() => Play(m_sizeUp, 0.8f);
        public void Kill() => Play(m_kill, 1f);
        public void Eaten() => Play(m_eaten, 1f);
        public void Win() { m_musicSource.Stop(); Play(m_win, 1f); }
        public void Lose() { m_musicSource.Stop(); Play(m_lose, 1f); }
        public void Click() => Play(m_click, 0.7f);
        public void Tick() => Play(m_tick, 0.6f);
        public void Coin() => Play(m_coin, 0.8f);
    }
}
