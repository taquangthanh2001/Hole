using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HoleGame.EditorTools
{
    /// <summary>
    /// Tools/Hole Game/Apply Reference Controls: writes the measured joystick look and camera values into the Game scene,
    /// touching nothing else in it. The values live on the scene's objects afterwards, so they can be edited there.
    /// </summary>
    public static class ReferenceControlsSetup
    {
        const string GameScene = "Assets/_Game/Scenes/Game.unity";
        public const string RingSprite = "Assets/Art/Generated/UI/ui_joy_ring.png";
        public const string KnobSprite = "Assets/Art/Generated/UI/ui_joy_knob.png";

        [MenuItem("Tools/Hole Game/Apply Reference Controls")]
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single);
            var stick = Object.FindFirstObjectByType<MobileJoystick>(FindObjectsInactive.Include);
            var cam = Object.FindFirstObjectByType<HoleCameraController>(FindObjectsInactive.Include);
            if (!stick || !cam) { Debug.LogError("[Controls] joystick or camera not found in the Game scene"); return; }

            var so = new SerializedObject(stick);
            var baseRt = (RectTransform)so.FindProperty("m_base").objectReferenceValue;
            var knob = (RectTransform)so.FindProperty("m_knob").objectReferenceValue;
            Style(baseRt, RingSprite, 320f);
            Style(knob, KnobSprite, 190f);
            stick.Mode = JoystickMode.Dynamic;
            stick.Radius = 149f;
            stick.DeadZone = 0.08f;
            stick.Analog = false;
            stick.InputSmoothing = 0f;
            stick.HandleSensitivity = 1f;
            stick.ShowAtRest = true;
            stick.RestViewport = new Vector2(0.5f, 0.25f);
            EditorUtility.SetDirty(stick);

            cam.Pitch = 49f;
            cam.Yaw = 40f;
            cam.FieldOfView = 75f;
            cam.ScreenTarget = new Vector2(0.5f, 0.49f);
            cam.BaseDistance = 12.8f;
            cam.DistancePerRadius = 6.9f;
            cam.ZoomWithSize = true;
            cam.FollowDamping = 0.07f;
            cam.DeadZone = Vector2.zero;
            cam.LeadSeconds = 0f;
            cam.ShadowDistanceFactor = 2.4f;
            cam.MaxShadowDistance = 70f;
            EditorUtility.SetDirty(cam);
            var camera = cam.GetComponent<Camera>();
            if (camera) { camera.fieldOfView = 75f; EditorUtility.SetDirty(camera); }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Controls] reference joystick and camera applied to the Game scene");
        }

        static void Style(RectTransform rt, string spritePath, float size)
        {
            if (AssetImporter.GetAtPath(spritePath) is TextureImporter ti && ti.textureType != TextureImporterType.Sprite)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }
            var image = rt.GetComponent<Image>();
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.raycastTarget = false;
            rt.sizeDelta = new Vector2(size, size);
            EditorUtility.SetDirty(image);
            EditorUtility.SetDirty(rt);
        }
    }
}
