using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// The match in progress, written when the app goes to the background or closes, when the player leaves to Home,
    /// and every few seconds as a safety net. Home then offers CONTINUE and the match picks up where it stopped.
    /// Items are saved by Edible.SaveKey (name + spawn position), not by list index: a few extra props placed by
    /// physics checks can differ between loads, and the other items must still be found. An item of the save
    /// missing from the map is skipped. Moving cars and people restart on their routes, items still falling count
    /// as eaten.
    /// </summary>
    [Serializable]
    public class MatchSave
    {
        public const int CurrentVersion = 2;

        public int Version = CurrentVersion;
        public int Level;
        public string Scene;
        public int EdibleCount;

        public int Attempt;
        public int Goal;
        public float TimeLeft, MatchTime, GoalDoneFraction;
        public bool GoalShown, HalfwayShown, AlmostShown, Warn30Shown;
        public int Deaths;

        public HoleSave Player;
        public List<HoleSave> Bots = new List<HoleSave>();
        public List<string> Eaten = new List<string>();
        public List<string> Golden = new List<string>();
        /// <summary>Eat goals in their build order: items counted and the (possibly lowered) target.</summary>
        public List<int> GoalCounts = new List<int>(), GoalTargets = new List<int>();

        static string FilePath => Path.Combine(Application.persistentDataPath, "match_save.json");

        public static MatchSave Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return null;
                var save = JsonUtility.FromJson<MatchSave>(File.ReadAllText(FilePath));
                return save != null && save.Version == CurrentVersion && save.Player != null ? save : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[MatchSave] unreadable save dropped: " + e.Message);
                Delete();
                return null;
            }
        }

        public void Write()
        {
            try
            {
                // Write then swap: a kill in the middle of writing never leaves a half file.
                var tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(this));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[MatchSave] cannot write: " + e.Message);
            }
        }

        public static void Delete()
        {
            try
            {
                if (File.Exists(FilePath)) File.Delete(FilePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[MatchSave] cannot delete: " + e.Message);
            }
        }
    }

    [Serializable]
    public class HoleSave
    {
        public string Name;
        public Vector3 Position;
        public int Score, Xp, Kills;
        public float Skill;
        /// <summary>Seconds of speed / magnet boost still to run.</summary>
        public float SpeedLeft, MagnetLeft;
    }
}
