using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HoleGame
{
    /// <summary>
    /// Saves draw calls once the camera has zoomed out: idle edibles that cover only a few pixels stop rendering,
    /// and small ones stop casting shadows (the shadow pass also draws casters outside the screen).
    /// Only Renderer.enabled / shadowCastingMode change: colliders, rigidbodies, movers and scoring keep running.
    /// Objects that start falling are shown again right away.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class RenderCuller : MonoBehaviour
    {
        [Tooltip("Hide an idle object whose on-screen size is below this many pixels (shown again above x1.4).")]
        public float HidePixels = 3f;
        [Tooltip("Stop casting shadows below this many pixels (cast again above x1.25).")]
        public float ShadowPixels = 16f;
        [Tooltip("Objects re-checked per frame (spreads the cost over several frames).")]
        public int PerFrame = 600;

        /// <summary>Lets the perf overlay switch culling off on the device to compare.</summary>
        public static bool Enabled = true;

        public int Total => m_entries.Count;
        public int HiddenCount { get; private set; }
        public int ShadowOffCount { get; private set; }

        class Entry
        {
            public Edible Edible;
            public Renderer[] Renderers;
            public ShadowCastingMode[] Casting;
            public Vector3 Offset;   // bounds centre relative to the transform (movers carry it along)
            public float Radius;
            public bool Hidden, ShadowOff;
        }

        readonly List<Entry> m_entries = new List<Entry>();
        Camera m_camera;
        int m_cursor;

        void Awake() => m_camera = GetComponent<Camera>();

        public void Bind(MapRuntime map)
        {
            ResetAll();
            if (map == null) return;
            foreach (var e in map.Edibles)
            {
                if (!e || e.Current == Edible.State.Eaten) continue;
                var rends = e.GetComponentsInChildren<Renderer>(true);
                var list = new List<Renderer>(rends.Length);
                foreach (var r in rends) if (r is MeshRenderer || r is SkinnedMeshRenderer) list.Add(r);
                if (list.Count == 0) continue;
                var entry = new Entry { Edible = e, Renderers = list.ToArray(), Casting = new ShadowCastingMode[list.Count] };
                for (int i = 0; i < list.Count; i++) entry.Casting[i] = list[i].shadowCastingMode;
                var b = e.WorldBounds();
                entry.Offset = b.center - e.transform.position;
                entry.Radius = Mathf.Max(0.05f, b.extents.magnitude);
                m_entries.Add(entry);
            }
        }

        /// <summary>Puts every renderer back the way the map had it.</summary>
        public void ResetAll()
        {
            foreach (var en in m_entries) Restore(en);
            m_entries.Clear();
            m_cursor = 0;
            HiddenCount = ShadowOffCount = 0;
        }

        void LateUpdate()
        {
            int n = m_entries.Count;
            if (n == 0) return;
            if (!Enabled)
            {
                if (HiddenCount > 0 || ShadowOffCount > 0)
                    foreach (var en in m_entries) Restore(en);
                return;
            }

            var camPos = transform.position;
            // Pixels covered per metre at 1 m distance (perspective).
            float pixelsPerMetre = m_camera.pixelHeight / (2f * Mathf.Tan(m_camera.fieldOfView * 0.5f * Mathf.Deg2Rad));
            int count = Mathf.Min(PerFrame, n);
            for (int k = 0; k < count; k++)
            {
                if (m_cursor >= m_entries.Count) m_cursor = 0;
                var en = m_entries[m_cursor];
                if (!en.Edible || en.Edible.Current == Edible.State.Eaten)
                {
                    Restore(en);
                    m_entries.RemoveAt(m_cursor);
                    if (m_entries.Count == 0) return;
                    continue;
                }
                m_cursor++;

                // Anything in motion (falling, loose) stays fully drawn: it is usually right next to a hole.
                if (en.Edible.Current != Edible.State.Idle)
                {
                    Restore(en);
                    continue;
                }

                var center = en.Edible.transform.position + en.Offset;
                float dist = Mathf.Max(0.1f, Vector3.Distance(camPos, center));
                float pixels = 2f * en.Radius / dist * pixelsPerMetre;

                bool hide = en.Hidden ? pixels < HidePixels * 1.4f : pixels < HidePixels;
                if (en.Edible.IsGolden) hide = false;
                if (hide != en.Hidden) SetHidden(en, hide);

                bool shadowOff = en.ShadowOff ? pixels < ShadowPixels * 1.25f : pixels < ShadowPixels;
                if (shadowOff != en.ShadowOff) SetShadowOff(en, shadowOff);
            }
        }

        void Restore(Entry en)
        {
            if (en.Hidden) SetHidden(en, false);
            if (en.ShadowOff) SetShadowOff(en, false);
        }

        void SetHidden(Entry en, bool hidden)
        {
            en.Hidden = hidden;
            HiddenCount += hidden ? 1 : -1;
            foreach (var r in en.Renderers) if (r) r.enabled = !hidden;
        }

        void SetShadowOff(Entry en, bool off)
        {
            en.ShadowOff = off;
            ShadowOffCount += off ? 1 : -1;
            for (int i = 0; i < en.Renderers.Length; i++)
                if (en.Renderers[i]) en.Renderers[i].shadowCastingMode = off ? ShadowCastingMode.Off : en.Casting[i];
        }
    }
}
