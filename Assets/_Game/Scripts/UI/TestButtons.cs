using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// TEMPORARY (2026-12-16, user's request): three test buttons in every build, release phone builds included:
    /// SIZE+ grows the player's hole one size at once, NEXT LV plays the next level (unlocking it),
    /// PREV LV the level before (2026-12-16; below AUTO since 2026-12-19, it covered the VFX button).
    /// Set <see cref="On"/> to false (or delete this file and its Create call in GameManager) before release.
    /// </summary>
    public class TestButtons : MonoBehaviour
    {
        public const bool On = true;

        public static void Create(GameObject host)
        {
            if (On) host.AddComponent<TestButtons>();
        }

        void OnGUI()
        {
            var gm = GameManager.Instance;
            if (!gm || gm.DebugState != "Playing") return;
            float u = Screen.height / 1000f;
            float x = Screen.width - 62 * u, y = Screen.height * 0.22f;
            if (GUI.Button(new Rect(x, y + 84 * u, 58 * u, 24 * u), "NEXT LV")) gm.DebugNextLevel();
            if (GUI.Button(new Rect(x, y + 196 * u, 58 * u, 24 * u), "PREV LV")) gm.DebugPrevLevel();
            var p = gm.DebugHoles ? gm.DebugHoles.Player : null;
            if (p && p.Alive && GUI.Button(new Rect(x, y + 112 * u, 58 * u, 24 * u), "SIZE+")) p.ForceLevel(p.SizeLevel + 1);
        }
    }
}
