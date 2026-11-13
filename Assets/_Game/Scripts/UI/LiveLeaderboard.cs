using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoleGame
{
    /// <summary>
    /// In-match ranking (top-right, under the score bar): top 4 holes by score; if the player is lower,
    /// the last row shows the player's own rank. The player's row pops when they climb a place.
    /// </summary>
    public class LiveLeaderboard : MonoBehaviour
    {
        const int Rows = 4;
        const float RowHeight = 46f, Width = 300f;

        class Row { public RectTransform Rt; public Image Bg, Dot; public TMP_Text Rank, Name, Score; }

        readonly List<Row> m_rows = new List<Row>();
        readonly List<Hole> m_sorted = new List<Hole>();
        HoleManager m_holes;
        RectTransform m_rect;
        float m_nextSort, m_pop;
        int m_lastRank;

        public int PlayerRank { get; private set; } = 1;
        public Hole Leader { get; private set; }
        public Hole RunnerUp { get; private set; }

        public static LiveLeaderboard Create(Transform hudRoot)
        {
            var rt = UIKit.Rect("Leaderboard", hudRoot, new Vector2(1f, 1f), new Vector2(-Width * 0.5f - 18f, -271f), new Vector2(Width, RowHeight * Rows)); // top level with the goal icons (GameHUD.SetEatGoals)
            rt.pivot = new Vector2(0.5f, 1f);
            var lb = rt.gameObject.AddComponent<LiveLeaderboard>();
            lb.m_rect = rt;
            lb.Build();
            return lb;
        }

        void Build()
        {
            var art = GameArt.I;
            for (int i = 0; i < Rows; i++)
            {
                var rt = UIKit.Rect("Row" + i, m_rect, new Vector2(0.5f, 1f), new Vector2(0, -RowHeight * (i + 0.5f)), new Vector2(Width, RowHeight - 6f));
                var bg = rt.gameObject.AddComponent<Image>();
                bg.sprite = art.Pill;
                bg.type = art.Pill && art.Pill.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                bg.raycastTarget = false;
                var rank = UIKit.Text("Rank", rt, "1", 26, Color.white, new Vector2(-Width * 0.5f + 26f, 0), new Vector2(44, 40), 0.25f);
                var dot = UIKit.Image("Dot", rt, art.Circle, Color.white, new Vector2(-Width * 0.5f + 62f, 0), new Vector2(22, 22));
                var name = UIKit.Text("Name", rt, "Name", 25, Color.white, new Vector2(-12f, 0), new Vector2(140, 40), 0.22f);
                name.alignment = TextAlignmentOptions.MidlineLeft;
                name.overflowMode = TextOverflowModes.Ellipsis;
                name.rectTransform.anchoredPosition = new Vector2(-Width * 0.5f + 80f + 70f, 0);
                var score = UIKit.Text("Score", rt, "0", 26, Color.white, new Vector2(Width * 0.5f - 44f, 0), new Vector2(76, 40), 0.25f);
                score.alignment = TextAlignmentOptions.MidlineRight;
                m_rows.Add(new Row { Rt = rt, Bg = bg, Dot = dot, Rank = rank, Name = name, Score = score });
            }
        }

        public void Bind(HoleManager holes)
        {
            m_holes = holes;
            m_nextSort = 0f;
            m_lastRank = int.MaxValue;
            gameObject.SetActive(holes != null && holes.Holes.Count > 1);
            Refresh(true);
        }

        void Update()
        {
            if (m_holes == null) return;
            if (Time.time >= m_nextSort) { m_nextSort = Time.time + 0.25f; Refresh(false); }
            m_pop = Mathf.Max(0f, m_pop - Time.deltaTime * 3f);
            foreach (var r in m_rows)
            {
                float s = r.Name.text == "YOU" ? 1f + Mathf.Sin(m_pop * Mathf.PI) * 0.15f : 1f;
                r.Rt.localScale = new Vector3(s, s, 1f);
            }
        }

        void Refresh(bool snap)
        {
            if (m_holes == null) return;
            m_sorted.Clear();
            m_sorted.AddRange(m_holes.Holes);
            m_sorted.Sort((a, b) => b.Score != a.Score ? b.Score.CompareTo(a.Score) : (a.IsPlayer ? -1 : b.IsPlayer ? 1 : 0));
            Leader = m_sorted.Count > 0 ? m_sorted[0] : null;
            RunnerUp = null;
            PlayerRank = 1;
            for (int i = 0; i < m_sorted.Count; i++)
            {
                if (m_sorted[i].IsPlayer) PlayerRank = i + 1;
                else if (RunnerUp == null) RunnerUp = m_sorted[i];
            }

            if (!snap && PlayerRank < m_lastRank && m_lastRank != int.MaxValue) m_pop = 1f;
            m_lastRank = PlayerRank;

            int shown = Mathf.Min(Rows, m_sorted.Count);
            for (int i = 0; i < m_rows.Count; i++)
            {
                var row = m_rows[i];
                row.Rt.gameObject.SetActive(i < shown);
                if (i >= shown) continue;
                int idx = i;
                // Player outside the top rows: last row shows the player instead.
                if (i == shown - 1 && PlayerRank > shown) idx = PlayerRank - 1;
                var h = m_sorted[idx];
                row.Rank.text = (idx + 1).ToString();
                row.Rank.color = idx == 0 ? new Color(1f, 0.85f, 0.25f) : Color.white;
                row.Dot.color = h.Color;
                row.Name.text = h.IsPlayer ? "YOU" : h.DisplayName;
                row.Score.text = h.Score.ToString();
                row.Bg.color = h.IsPlayer ? new Color(0.45f, 0.75f, 1f, 1f) : new Color(1f, 1f, 1f, 0.82f);
            }
        }
    }
}
