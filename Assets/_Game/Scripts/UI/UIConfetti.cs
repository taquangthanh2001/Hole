using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HoleGame
{
    /// <summary>Lightweight confetti made of UI Images (works on overlay canvases, unlike particle systems).</summary>
    public class UIConfetti : MonoBehaviour
    {
        [SerializeField] int m_count = 90;
        [SerializeField] Sprite m_sprite;

        class Piece { public RectTransform Rt; public Image Img; public Vector2 Vel; public float Spin; }
        readonly List<Piece> m_pieces = new List<Piece>();
        static readonly Color[] Colors =
        {
            new Color(1f, 0.3f, 0.35f), new Color(1f, 0.85f, 0.2f), new Color(0.3f, 0.85f, 1f),
            new Color(0.45f, 1f, 0.4f), new Color(0.85f, 0.4f, 1f), new Color(1f, 0.6f, 0.2f),
        };
        bool m_playing;

        public void Play()
        {
            var rect = ((RectTransform)transform).rect;
            while (m_pieces.Count < m_count)
            {
                var go = new GameObject("c", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(transform, false);
                var p = new Piece { Rt = (RectTransform)go.transform, Img = go.GetComponent<Image>() };
                p.Img.sprite = m_sprite;
                p.Img.raycastTarget = false;
                m_pieces.Add(p);
            }
            foreach (var p in m_pieces)
            {
                p.Rt.gameObject.SetActive(true);
                p.Rt.sizeDelta = new Vector2(Random.Range(14f, 26f), Random.Range(22f, 40f));
                p.Rt.anchoredPosition = new Vector2(Random.Range(-rect.width * 0.5f, rect.width * 0.5f), rect.height * 0.5f + Random.Range(20f, 900f));
                p.Vel = new Vector2(Random.Range(-60f, 60f), Random.Range(-450f, -250f));
                p.Spin = Random.Range(-400f, 400f);
                p.Img.color = Colors[Random.Range(0, Colors.Length)];
            }
            m_playing = true;
        }

        public void Stop()
        {
            m_playing = false;
            foreach (var p in m_pieces) p.Rt.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!m_playing) return;
            float dt = Time.unscaledDeltaTime;
            float bottom = -((RectTransform)transform).rect.height * 0.5f - 60f;
            foreach (var p in m_pieces)
            {
                p.Rt.anchoredPosition += (p.Vel + new Vector2(Mathf.Sin(Time.unscaledTime * 3f + p.Spin) * 80f, 0)) * dt;
                p.Rt.localRotation *= Quaternion.Euler(p.Spin * dt * 0.3f, 0, p.Spin * dt);
                if (p.Rt.anchoredPosition.y < bottom) p.Rt.gameObject.SetActive(false);
            }
        }
    }
}
