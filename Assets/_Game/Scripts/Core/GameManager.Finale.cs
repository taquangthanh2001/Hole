using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// The finale train (asked 2026-12-03, Map 10 level 1 first): on a map whose scene holds a FinaleTrain, the train
    /// becomes the target once the hole reaches size TrainArmSize. Catching it stops the hole and
    /// the clock; an endless train runs into the hole, each car worth more, then the round is won.
    /// </summary>
    public partial class GameManager
    {
        /// <summary>The train can be caught from this hole size on (asked 2026-12-04: "level 20 mới ăn được tàu"; it was
        /// the goal reached and the round 2 minutes old before).</summary>
        public static int TrainArmSize = 20;
        /// <summary>TEST (asked 2026-12-03): the train can be caught from the start, no goal and no 2 minutes needed.
        /// Set back to false for the real rule.</summary>
        public static bool TrainTestAlwaysArmed = false;

        FinaleTrain m_train;
        bool FinaleRunning => m_train && m_train.Streaming;

        void SetupFinale()
        {
            m_train = null;
            HoleManager.Shielded = null;
            if (!m_mapScene.IsValid()) return;
            foreach (var go in m_mapScene.GetRootGameObjects())
            {
                m_train = go.GetComponentInChildren<FinaleTrain>(true);
                if (m_train) break;
            }
            if (m_train) m_train.ResetRound(m_map != null ? m_map.GroundY : 0f);
        }

        void TickFinale(Hole player)
        {
            // From hole size 20 an arrow points to the train (asked 2026-12-04).
            TrainArrow.Track(player, m_endless || m_mode == LevelMode.Battle ? null : m_train);
            if (!m_train || m_endless || m_mode == LevelMode.Battle || m_train.Streaming) return;
            if (!m_train.Armed && (TrainTestAlwaysArmed || player.SizeLevel >= TrainArmSize))
            {
                m_train.Arm(player);
                m_hud.ShowBanner("CATCH THE TRAIN!", 2f);
                Haptics.Play("train ready");
            }
            if (m_train.Armed && player.Alive && m_train.Touches(player)) StartFinale(player);
        }

        /// <summary>Dev: arm the train now (as if the hole were size TrainArmSize); with run, the hole is put on the road
        /// in front of the engine, so the train drives into it.</summary>
        public void DebugFinale(bool run)
        {
            var player = m_holes ? m_holes.Player : null;
            if (!m_train || !player) { Debug.LogWarning("[Finale] no train on this map or no player"); return; }
            if (!m_train.Armed && !m_train.Streaming) { m_train.Arm(player); m_hud.ShowBanner("CATCH THE TRAIN!", 2f); }
            if (run && !m_train.Streaming)
            {
                var p = m_train.AheadOfEngine(14f);
                player.transform.position = p;
                if (player.TryGetComponent<Rigidbody>(out var rb)) rb.position = p;
            }
        }

        void StartFinale(Hole player)
        {
            HoleManager.Shielded = player;
            player.MoveInput = Vector2.zero;
            m_hud.ShowBanner("ALL ABOARD!", 1.4f);
            Haptics.Play("train caught");
            m_train.StartStream(player, (pos, points) =>
            {
                if (!player) return;
                player.AddScore(points, points);      // grows like eating an item (asked 2026-12-03): size and camera follow
                m_overlay.Popup(pos + Vector3.up * 1.5f, "+" + points, new Color(1f, .85f, .29f), 1.2f + Mathf.Min(points, 100) * .006f);
                Sfx?.Swallow(points);
                m_camera.Shake(.18f, .12f);
            }, () =>
            {
                HoleManager.Shielded = null;
                if (m_state == State.Playing) StartCoroutine(EndRoutine(true));
            });
        }
    }
}
