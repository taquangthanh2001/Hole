using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoleGame
{
    /// <summary>Settings popup (in the scene under Home): sound and vibration tiles, version, close button.</summary>
    public class SettingsPopup : MonoBehaviour
    {
        [SerializeField] Button m_sound;
        [SerializeField] Button m_vibration;
        [SerializeField] Button m_close;
        [SerializeField] TMP_Text m_version;

        void Awake()
        {
            m_sound.onClick.AddListener(ToggleSound);
            m_vibration.onClick.AddListener(ToggleHaptics);
            m_close.onClick.AddListener(Close);
        }

        public void Open()
        {
            GameAnalytics.Screen("settings");
            if (m_version) m_version.text = "Version " + Application.version;
            gameObject.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            AudioManager.Instance?.Click();
            gameObject.SetActive(false);
        }

        public void Refresh()
        {
            var art = GameArt.I;
            bool sound = !(AudioManager.Instance && AudioManager.Instance.Muted);
            m_sound.image.sprite = sound ? art.SoundOn : art.SoundOff;
            m_vibration.image.sprite = Meta.HapticsOn ? art.VibrateOn : art.VibrateOff;
        }

        void ToggleSound()
        {
            var audio = AudioManager.Instance;
            if (audio) audio.Muted = !audio.Muted;
            audio?.Click();
            Refresh();
        }

        void ToggleHaptics()
        {
            Meta.HapticsOn = !Meta.HapticsOn;
            AudioManager.Instance?.Click();
            Haptics.Play(Haptics.Strength.Medium);
            Refresh();
        }
    }
}
