using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Turns the joystick into the player hole's ground direction, relative to the camera, so the hole goes where the
    /// stick points on screen. Also holds the movement tuning. Hole keeps its kinematic Rigidbody move in FixedUpdate
    /// with interpolation; the camera reads the interpolated transform in LateUpdate.
    /// </summary>
    public class HoleMovementController : MonoBehaviour
    {
        [Tooltip("Top speed of every hole, bots included, so their balance stays the same. Reference: 0.42 screen widths a second.")]
        [Range(0.3f, 1.5f)] public float SpeedScale = 0.85f;
        [Tooltip("Seconds from standing to full speed.")]
        [Range(0f, 0.5f)] public float AccelerationTime = 0.1f;
        [Tooltip("Seconds from full speed to standing after the stick is let go.")]
        [Range(0f, 0.5f)] public float DecelerationTime = 0.07f;
        [Tooltip("Seconds to swing to a heading that turns back against the current motion.")]
        [Range(0f, 0.5f)] public float TurnTime = 0.1f;

        void Update() => Apply();

        void Awake() => Apply();

        void Apply()
        {
            Hole.SpeedScale = SpeedScale;
            Hole.AccelTime = AccelerationTime;
            Hole.StopTime = DecelerationTime;
            Hole.TurnTime = TurnTime;
        }

        /// <summary>Stick to Hole.MoveInput (ground x, z). Length never goes above 1, so diagonals are not faster.</summary>
        public static Vector2 ToGround(Vector2 stick)
        {
            var dir = HoleCameraController.ScreenRight * stick.x + HoleCameraController.ScreenUp * stick.y;
            return Vector2.ClampMagnitude(new Vector2(dir.x, dir.z), 1f);
        }
    }
}
