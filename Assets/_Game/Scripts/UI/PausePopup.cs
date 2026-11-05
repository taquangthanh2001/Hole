using System;
using UnityEngine;
using UnityEngine.UI;

namespace HoleGame
{
    /// <summary>Pause popup over the match (in the scene under the HUD): RESUME, or HOME (the match is saved).</summary>
    public class PausePopup : MonoBehaviour
    {
        [SerializeField] Button m_resume;
        [SerializeField] Button m_home;

        Action m_onResume, m_onHome;

        void Awake()
        {
            m_resume.onClick.AddListener(() => m_onResume?.Invoke());
            m_home.onClick.AddListener(() => m_onHome?.Invoke());
        }

        public void Show(Action resume, Action home)
        {
            m_onResume = resume;
            m_onHome = home;
            PopupFx.Of(this).Show();
        }

        public void Hide(Action done = null) => PopupFx.Of(this).Hide(done);
    }
}
