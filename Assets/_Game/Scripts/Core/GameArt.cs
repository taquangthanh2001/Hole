using TMPro;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Art used by UI and effects that are built at runtime (shop, leaderboard, power-ups, result stars).
    /// Lives in Resources/GameArt; filled by Tools/Hole Game/Setup Game Art.
    /// </summary>
    [CreateAssetMenu(menuName = "Hole Game/Game Art")]
    public class GameArt : ScriptableObject
    {
        public TMP_FontAsset Font;
        [Header("Panels & buttons")]
        public Sprite Pill;          // dark rounded 9-slice (HUD element)
        public Sprite Panel;         // popup body: cream with a blue frame
        public Sprite Header;        // blue title ribbon on top of a popup
        public Sprite ButtonGreen;
        public Sprite ButtonBlue;    // cyan
        public Sprite ButtonRed;
        public Sprite ButtonCream;
        public Sprite Counter;       // blue capsule with a navy inside (coins, level, timer)
        public Sprite BarFrame;      // blue frame of a progress bar
        public Sprite TimerBadge;    // round clock badge with a yellow ring
        public Sprite Circle;
        [Header("Icons")]
        public Sprite Coin;
        public Sprite CoinBig;
        public Sprite Star;
        public Sprite StarEmpty;
        public Sprite Shop;
        public Sprite Lock;
        public Sprite Close;
        public Sprite Check;
        public Sprite Gift;
        public Sprite[] Medals = new Sprite[3]; // gold, silver, bronze
        [Header("Home toggles (Assets/Art/Generated)")]
        public Sprite SoundOn;
        public Sprite SoundOff;
        public Sprite VibrateOn;
        public Sprite VibrateOff;
        public Sprite Settings;
        public Sprite ShopButton;    // round blue button with the storefront
        public Sprite Home;
        public Sprite ArrowPrev;
        public Sprite ArrowNext;
        [Header("Hole skins (textured rims, Assets/Art/Generated/Skins)")]
        public Sprite[] HoleSkins;
        public Material HoleSkinMaterial;
        [Header("Power-ups")]
        public Sprite PowerSpeed;
        public Sprite PowerGrow;
        public Sprite PowerMagnet;
        public Sprite PowerTime;
        [Header("Effects")]
        public Sprite Glow;
        public Sprite GlowRays;
        public Sprite RingGlow;
        public Material ParticleMaterial;
        [Header("Rigged Neon characters (Assets/Art/NeonToytown/Rigged)")]
        public Mesh BoyMesh;
        public Mesh PoliceOfficerMesh;
        [Header("Map (filled by the Neon build)")]
        public Mesh SeaWallMesh;     // 2 m quay railing segment, pivot bottom-centre, length along X
        public Material SeaWallMaterial;

        /// <summary>The rim art of a skin by its sprite name, or null.</summary>
        public Sprite HoleSkin(string name)
        {
            if (string.IsNullOrEmpty(name) || HoleSkins == null) return null;
            foreach (var s in HoleSkins) if (s && s.name == name) return s;
            return null;
        }

        static GameArt s_instance;
        public static GameArt I
        {
            get
            {
                if (!s_instance) s_instance = Resources.Load<GameArt>("GameArt");
                if (!s_instance)
                {
                    Debug.LogWarning("[GameArt] Resources/GameArt missing - run Tools/Hole Game/Setup Game Art");
                    s_instance = CreateInstance<GameArt>();
                }
                return s_instance;
            }
        }
    }
}
