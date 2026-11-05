using System.Collections;
using UnityEngine;

namespace HoleGame
{
    /// <summary>
    /// Level start: the view comes down from high above the city onto the player's hole. It only scales the distance and
    /// offsets the pitch of HoleCameraController, so it ends exactly on the gameplay view and never needs a cut.
    /// </summary>
    [RequireComponent(typeof(HoleCameraController))]
    public class GameplayIntroCameraController : MonoBehaviour
    {
        HoleCameraController m_camera;

        void Awake() => m_camera = GetComponent<HoleCameraController>();

        /// <summary>Puts the camera at the aerial view at once, for when the screen is covered.</summary>
        public void JumpToAerial() => Apply(0f);

        /// <summary>Rises from the gameplay view first when rise is set: from Home the view is already at gameplay.</summary>
        public IEnumerator Play(bool rise)
        {
            var intro = GameplayVFXProfile.I.Intro;
            if (rise)
                for (float t = 0f; t < intro.RiseSeconds; t += Time.deltaTime)
                {
                    Apply(1f - Mathf.SmoothStep(0f, 1f, t / intro.RiseSeconds));
                    yield return null;
                }
            Apply(0f);
            yield return new WaitForSeconds(intro.HoldSeconds);
            for (float t = 0f; t < intro.FlySeconds; t += Time.deltaTime)
            {
                Apply(intro.Curve.Evaluate(t / intro.FlySeconds));
                yield return null;
            }
            Apply(1f);
        }

        /// <param name="k">0 at the aerial view, 1 at gameplay.</param>
        void Apply(float k)
        {
            var intro = GameplayVFXProfile.I.Intro;
            m_camera.DistanceScale = Mathf.Lerp(intro.DistanceScale, 1f, k);
            m_camera.PitchOffset = Mathf.Lerp(intro.PitchOffset, 0f, k);
            m_camera.Snap();
        }
    }
}
