using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Dev-only: renders a camera into Temp/cap.png so the result can be inspected without the Game view.
public static class DevCapture
{
    const int W = 540, H = 1170;

    [MenuItem("Tools/Hole Dev/Capture Main Camera")]
    public static void CaptureMain()
    {
        var cam = Camera.main;
        if (!cam) cam = Object.FindFirstObjectByType<Camera>();
        if (!cam) { Debug.LogError("[DevCapture] no camera"); return; }
        Render(cam, "Temp/cap.png");
    }

    [MenuItem("Tools/Hole Dev/Capture Overview")]
    public static void CaptureOverview()
    {
        var go = new GameObject("__DevCam");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 40;
        cam.farClipPlane = 1000;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.2f, 0.35f, 0.7f);
        go.transform.position = new Vector3(0, 28, -22);
        go.transform.rotation = Quaternion.Euler(52, 0, 0);
        Render(cam, "Temp/cap.png");
        Object.DestroyImmediate(go);
    }

    [MenuItem("Tools/Hole Dev/Capture VAT Character")]
    public static void CaptureVat()
    {
        var r = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
            .FirstOrDefault(x => x.sharedMaterial && x.sharedMaterial.IsKeywordEnabled("_MS_USE_VAT"));
        if (!r) { Debug.LogError("[DevCapture] no VAT renderer"); return; }
        var go = new GameObject("__DevCam");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 30;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.gray;
        var c = r.transform.position + Vector3.up * 0.9f;
        go.transform.position = c + new Vector3(0, 1.2f, -4f);
        go.transform.LookAt(c);
        Render(cam, "Temp/cap.png");
        Object.DestroyImmediate(go);
        Debug.Log($"[DevCapture] VAT renderer {r.name} mat={r.sharedMaterial.name} scale={r.transform.lossyScale}");
    }

    [MenuItem("Tools/Hole Dev/Capture Map Top")]
    public static void CaptureTop()
    {
        var hm = HoleGame.GameManager.Instance ? HoleGame.GameManager.Instance.DebugHoles : null;
        if (hm == null || hm.Map == null) return;
        var b = hm.Map.PlayBounds;
        var go = new GameObject("__DevCam");
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = Mathf.Max(b.size.z, b.size.x * H / W) * 0.5f + 10f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.magenta;
        cam.farClipPlane = 500;
        go.transform.position = b.center + Vector3.up * 200;
        go.transform.rotation = Quaternion.Euler(90, 0, 0);
        Render(cam, "Temp/cap.png");
        Object.DestroyImmediate(go);
        Debug.Log($"[DevCapture] top view bounds={b}");
    }

    [MenuItem("Tools/Hole Dev/Capture Edit Top")]
    public static void CaptureEditTop()
    {
        var go = new GameObject("__DevCam");
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = File.Exists("Temp/dev_topsize.txt") ? float.Parse(File.ReadAllText("Temp/dev_topsize.txt").Trim(), System.Globalization.CultureInfo.InvariantCulture) : 75f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.magenta;
        cam.farClipPlane = 500;
        go.transform.position = File.Exists("Temp/dev_topsize.txt") ? new Vector3(0, 200, 0) : new Vector3(-10, 200, 10);
        go.transform.rotation = Quaternion.Euler(90, 0, 0);
        Render(cam, "Temp/cap.png");
        Object.DestroyImmediate(go);
    }

    public static void Render(Camera cam, string path)
    {
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        var prev = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        cam.targetTexture = prev;
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        rt.Release();
        Debug.Log("[DevCapture] wrote " + path);
    }
}
