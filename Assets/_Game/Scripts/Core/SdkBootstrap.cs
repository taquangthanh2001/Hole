using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// The one place where SDKs start, on the Loading scene before the game. Add new SDKs to Awake.
    /// </summary>
    public class SdkBootstrap : MonoBehaviour
    {
        void Awake()
        {
            FirebaseService.Init();
            RemoteConfigService.Init();
            GameAnalytics.Init();
            GameAnalytics.Screen("loading");
        }
    }
}
