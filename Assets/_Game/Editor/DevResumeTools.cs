using UnityEditor;
using UnityEngine;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Top-level "Clear Data" menu for testing: clear the saved unfinished match, stop saving it in the Editor (no
    /// CONTINUE screen), or wipe all player data as on a fresh install.
    /// </summary>
    public static class DevResumeTools
    {
        const string Root = "Clear Data/";
        const string Toggle = Root + "No Continue In Editor";

        [MenuItem(Root + "Clear Saved Match", priority = 1)]
        static void Clear()
        {
            MatchSave.Delete();
            Debug.Log("[Clear Data] saved match cleared: the next Play starts a fresh match");
        }

        [MenuItem(Toggle, priority = 2)]
        static void Flip()
        {
            bool on = !EditorPrefs.GetBool(GameManager.NoResumeKey, false);
            EditorPrefs.SetBool(GameManager.NoResumeKey, on);
            if (on) MatchSave.Delete();
            Debug.Log("[Clear Data] no CONTINUE in the Editor: " + (on ? "on" : "off"));
        }

        [MenuItem(Toggle, true)]
        static bool FlipCheck()
        {
            Menu.SetChecked(Toggle, EditorPrefs.GetBool(GameManager.NoResumeKey, false));
            return true;
        }

        [MenuItem(Root + "Clear All Player Data", priority = 20)]
        static void ClearAll()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Clear Data] stop Play first"); return; }
            if (!EditorUtility.DisplayDialog("Clear All Player Data",
                    "Delete coins, skins, unlocked levels, daily reward, settings and the saved match, as on a fresh install?",
                    "Delete", "Cancel")) return;
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            MatchSave.Delete();
            Debug.Log("[Clear Data] all player data deleted");
        }
    }
}
