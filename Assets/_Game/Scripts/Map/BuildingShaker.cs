using System.Collections.Generic;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Buildings beside the player's hole that it cannot swallow yet tremble: lightly when 2 sizes short, hard when 1
    /// size short. Only the model child moves, never the collider, and it returns to its place when the hole leaves.
    /// </summary>
    public class BuildingShaker : MonoBehaviour
    {
        /// <summary>Seconds without a report before a building calms down.</summary>
        const float CalmSeconds = 0.2f;
        const int MaxSizesShort = 2;
        /// <summary>Off for now (the user asked to hide the trembling); set true to bring it back.</summary>
        public static bool Enabled = false;

        class Entry
        {
            public Edible Edible;
            public Transform Model;
            public Vector3 Position;
            public Quaternion Rotation;
            public float Sway;
            public float Phase;
            public int SizesShort;
            public float LastSeen;
        }

        static BuildingShaker s_instance;
        readonly Dictionary<Edible, Entry> m_entries = new Dictionary<Edible, Entry>();
        readonly List<Edible> m_finished = new List<Edible>();

        /// <summary>Buildings trembling now, by how many sizes short they are.</summary>
        public static int Count(int sizesShort)
        {
            if (!s_instance) return 0;
            int n = 0;
            foreach (var kv in s_instance.m_entries) if (kv.Value.SizesShort == sizesShort) n++;
            return n;
        }

        /// <summary>Sizes the hole still needs for this building, or 0 when it is further off than the shake covers.</summary>
        static int SizesShort(Edible e, Hole hole)
        {
            // Generated levels: how many sizes the hole is from this item level.
            if (e.ItemLevel > 0 && LevelGrowth.Active)
            {
                int gap = e.ItemLevel - hole.SizeLevel;
                return gap >= 1 && gap <= MaxSizesShort ? gap : 0;
            }
            for (int n = 1; n <= MaxSizesShort; n++)
                if (Hole.CapacityForLevel(hole.SizeLevel + n) >= e.SwallowSize) return n;
            return 0;
        }

        /// <summary>Hole.GrabEdibles found this too-big building in reach. A tower trembles as a whole.</summary>
        public static void Report(Edible e, Hole hole)
        {
            if (!Enabled) return;
            int sizesShort = SizesShort(e, hole);
            if (sizesShort == 0) return;
            if (!s_instance) s_instance = new GameObject("BuildingShaker").AddComponent<BuildingShaker>();
            if (e.Group == null) { s_instance.Track(e, sizesShort, e.GetInstanceID()); return; }
            int phase = e.Group.GetHashCode();
            foreach (var member in e.Group.Members) s_instance.Track(member, sizesShort, phase);
        }

        void Track(Edible e, int sizesShort, int phase)
        {
            if (!e || e.Current != Edible.State.Idle) return;
            if (!m_entries.TryGetValue(e, out var entry))
            {
                var model = FindModel(e);
                if (!model) return;
                entry = new Entry
                {
                    Edible = e,
                    Model = model,
                    Position = model.position,
                    Rotation = model.rotation,
                    Sway = 1f + Mathf.Max(0f, e.WorldBounds().center.y) * 0.08f,
                    Phase = (phase & 1023) * 0.1f,
                };
                m_entries[e] = entry;
            }
            entry.SizesShort = sizesShort;
            entry.LastSeen = Time.time;
        }

        static Transform FindModel(Edible e)
        {
            foreach (Transform c in e.transform)
                if (c.name.StartsWith("Neon_")) return c;
            return e.transform.childCount > 0 ? e.transform.GetChild(0) : null;
        }

        void LateUpdate()
        {
            var shake = GameplayVFXProfile.I.BuildingShake;
            m_finished.Clear();
            foreach (var kv in m_entries)
            {
                var entry = kv.Value;
                if (!entry.Edible || !entry.Model)
                {
                    m_finished.Add(kv.Key);
                    continue;
                }
                bool idle = entry.Edible.Current == Edible.State.Idle;
                if (!idle || !shake.Enabled || Time.time - entry.LastSeen > CalmSeconds)
                {
                    // Once falling the root moves with physics: the model just goes back to sitting on it.
                    if (idle) entry.Model.SetPositionAndRotation(entry.Position, entry.Rotation);
                    else entry.Model.localPosition = Vector3.zero;
                    m_finished.Add(kv.Key);
                    continue;
                }
                bool hard = entry.SizesShort == 1;
                float wave = Mathf.Sin((Time.time + entry.Phase) * (hard ? shake.HardRate : shake.LightRate) * Mathf.PI * 2f);
                float across = Mathf.Sin((Time.time + entry.Phase) * (hard ? shake.HardRate : shake.LightRate) * Mathf.PI * 2f * 1.37f);
                float move = (hard ? shake.HardMove : shake.LightMove) * entry.Sway;
                float tilt = hard ? shake.HardTilt : shake.LightTilt;
                var offset = HoleCameraController.ScreenRight * (wave * move) + HoleCameraController.ScreenUp * (across * move * 0.6f);
                var rotation = Quaternion.AngleAxis(wave * tilt, HoleCameraController.ScreenUp) * entry.Rotation;
                entry.Model.SetPositionAndRotation(entry.Position + offset, rotation);
            }
            foreach (var e in m_finished) m_entries.Remove(e);
        }
    }
}
