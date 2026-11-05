using System;
using DG.Tweening;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Show / hide animation shared by every popup (DOTween, unscaled time so it also runs while the game is paused):
    /// the dim fades, the content pops in with a small overshoot and drops back on the way out.
    /// Added at runtime to the popup's full-screen root, whose children move into a "PopupContent" object so the
    /// content can scale while the dim stays full screen. The scene itself is not changed.
    /// </summary>
    public class PopupFx : MonoBehaviour
    {
        const float ShowSeconds = 0.32f;
        const float HideSeconds = 0.17f;
        const float FadeInSeconds = 0.16f;
        const float StartScale = 0.72f;
        const float EndScale = 0.86f; // scale the content leaves at

        CanvasGroup m_group;
        RectTransform m_content;
        Sequence m_tween;

        /// <summary>On screen and not on its way out.</summary>
        public bool Visible => gameObject.activeSelf && !Hiding;
        public bool Hiding { get; private set; }

        public static PopupFx Of(Component popup)
        {
            if (!popup.TryGetComponent<PopupFx>(out var fx)) fx = popup.gameObject.AddComponent<PopupFx>();
            fx.Prepare();
            return fx;
        }

        /// <summary>By hand, not in Awake: popups start inactive and Awake would wait for the first Show.</summary>
        void Prepare()
        {
            if (m_content) return;
            if (!TryGetComponent(out m_group)) m_group = gameObject.AddComponent<CanvasGroup>();
            int count = transform.childCount;
            m_content = UIKit.Stretch("PopupContent", transform);
            // Oldest child first, so the drawing order stays the same.
            for (int i = 0; i < count; i++) transform.GetChild(0).SetParent(m_content, false);
        }

        public void Show()
        {
            Kill();
            Hiding = false;
            gameObject.SetActive(true);
            m_group.blocksRaycasts = true;
            m_group.alpha = 0f;
            m_content.localScale = Vector3.one * StartScale;
            m_tween = DOTween.Sequence().SetUpdate(true).SetLink(gameObject)
                .Join(DOTween.To(() => m_group.alpha, v => m_group.alpha = v, 1f, FadeInSeconds).SetEase(Ease.OutQuad))
                .Join(m_content.DOScale(1f, ShowSeconds).SetEase(Ease.OutBack, 1.9f));
        }

        public void Hide(Action done = null)
        {
            if (!gameObject.activeSelf) { done?.Invoke(); return; }
            Kill();
            Hiding = true;
            m_group.blocksRaycasts = false; // a second tap on the way out does nothing
            m_tween = DOTween.Sequence().SetUpdate(true).SetLink(gameObject)
                .Join(DOTween.To(() => m_group.alpha, v => m_group.alpha = v, 0f, HideSeconds).SetEase(Ease.InQuad))
                .Join(m_content.DOScale(EndScale, HideSeconds).SetEase(Ease.InBack, 2f))
                .OnComplete(() =>
                {
                    Finish();
                    done?.Invoke();
                });
        }

        /// <summary>No animation: for popups that are already covered by something else.</summary>
        public void HideNow()
        {
            Kill();
            Finish();
        }

        void Finish()
        {
            Hiding = false;
            m_group.alpha = 1f;
            m_group.blocksRaycasts = true;
            m_content.localScale = Vector3.one;
            gameObject.SetActive(false);
        }

        void Kill()
        {
            if (m_tween != null && m_tween.IsActive()) m_tween.Kill();
            m_tween = null;
        }
    }
}
