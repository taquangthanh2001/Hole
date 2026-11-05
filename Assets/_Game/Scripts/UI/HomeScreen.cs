using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoleGame
{
    public class HomeScreen : MonoBehaviour
    {
        [SerializeField] TMP_Text m_levelText;
        [SerializeField] TMP_Text m_mapText;
        [SerializeField] TMP_Text m_coinsText;
        [SerializeField] Button m_playButton;
        [SerializeField] Button m_prevButton;
        [SerializeField] Button m_nextButton;
        [SerializeField] Transform m_dotsRoot; // children: Image dots with child TMP label
        [SerializeField] Button m_soundButton;
        [SerializeField] TMP_Text m_soundLabel;

        public event Action OnPlay;
        public event Action<int> OnBrowse; // -1 / +1
        public event Action OnSound;

        /// <summary>The old corner sound toggle (Settings holds it now).</summary>
        public Button SoundButton => m_soundButton;

        void Awake()
        {
            m_playButton.onClick.AddListener(() => OnPlay?.Invoke());
            m_prevButton.onClick.AddListener(() => OnBrowse?.Invoke(-1));
            m_nextButton.onClick.AddListener(() => OnBrowse?.Invoke(+1));
            if (m_soundButton)
            {
                m_soundButton.onClick.AddListener(() => OnSound?.Invoke());
                // Round icon button (generated art) instead of the old "SOUND ON" text block.
                if (GameArt.I.SoundOn)
                {
                    var rt = (RectTransform)m_soundButton.transform;
                    rt.anchoredPosition = new Vector2(-90, -90);
                    rt.sizeDelta = new Vector2(130, 130);
                    if (m_soundLabel) m_soundLabel.gameObject.SetActive(false);
                    var shadow = rt.Find("Shadow");
                    if (shadow) shadow.gameObject.SetActive(false);
                }
            }
        }

        void Update()
        {
            // Breathing PLAY button.
            float s = 1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.035f;
            m_playButton.transform.localScale = new Vector3(s, s, 1);
        }

        public void Show(int selected, int unlocked, int total, string mapName, int coins, bool soundOn)
        {
            if (m_soundLabel) m_soundLabel.text = soundOn ? "SOUND\nON" : "SOUND\nOFF";
            if (m_soundButton && GameArt.I.SoundOn)
            {
                var img = m_soundButton.GetComponent<Image>();
                img.sprite = soundOn ? GameArt.I.SoundOn : GameArt.I.SoundOff;
                img.type = Image.Type.Simple;
                img.color = Color.white;
            }
            // Show runs on every refresh (coins, skin): the entrance only when Home was not on screen.
            var fx = PopupFx.Of(this);
            if (!fx.Visible) fx.Show();
            m_levelText.text = $"LEVEL {selected + 1}";
            m_mapText.text = mapName;
            m_coinsText.text = coins.ToString();
            m_prevButton.interactable = selected > 0;
            m_nextButton.interactable = selected < Mathf.Min(unlocked, total - 1);

            // Dots show a window of 5 levels around the selection.
            int count = m_dotsRoot.childCount;
            int first = Mathf.Clamp(selected - count / 2, 0, Mathf.Max(0, total - count));
            for (int i = 0; i < count; i++)
            {
                int lvl = first + i;
                var dot = m_dotsRoot.GetChild(i);
                dot.gameObject.SetActive(lvl < total);
                var img = dot.GetComponent<Image>();
                var label = dot.GetComponentInChildren<TMP_Text>();
                label.text = (lvl + 1).ToString();
                bool cur = lvl == selected;
                img.color = cur ? new Color(0.35f, 0.85f, 0.3f) : lvl < unlocked ? new Color(0.55f, 0.6f, 0.75f) : lvl == unlocked ? new Color(0.75f, 0.8f, 0.95f) : new Color(0.35f, 0.38f, 0.5f);
                dot.localScale = Vector3.one * (cur ? 1.25f : 1f);
            }
        }

        /// <summary>PLAY, or CONTINUE when a saved match of this level is waiting.</summary>
        public void SetPlayLabel(string text)
        {
            var label = m_playButton.GetComponentInChildren<TMP_Text>(true);
            if (label) label.text = text;
        }

        /// <summary>animated: leaving for the match in front of the player; otherwise behind the wipe.</summary>
        public void Hide(bool animated = false)
        {
            var fx = PopupFx.Of(this);
            if (animated) fx.Hide();
            else fx.HideNow();
        }
    }
}
