using HoleGame;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor only. A click on an item in the Scene view selects its pile (Pile_ parent) first;
/// a second click inside the same pile selects the item itself (its root, not the mesh).
/// Lone items are selected by their root (ItemLevelTag is a [SelectionBase]). Hierarchy clicks are not changed.
/// Toggle: EditorDev/Scene Click Selects Pile.
/// </summary>
[InitializeOnLoad]
static class ScenePickPile
{
    const string Pref = "HoleDev.ScenePickPile";
    const string MenuPath = "EditorDev/Scene Click Selects Pile";
    static GameObject last;      // selection before the current change
    static double sceneClickAt = -10;
    static bool busy;

    static ScenePickPile()
    {
        Selection.selectionChanged += OnSelection;
        SceneView.duringSceneGui += OnSceneGui;
        last = Selection.activeGameObject;
    }

    static bool On => EditorPrefs.GetBool(Pref, true);

    [MenuItem(MenuPath)]
    static void Toggle() => EditorPrefs.SetBool(Pref, !On);

    [MenuItem(MenuPath, true)]
    static bool ToggleCheck()
    {
        Menu.SetChecked(MenuPath, On);
        return true;
    }

    static void OnSceneGui(SceneView view)
    {
        var e = Event.current;
        if (e.button == 0 && (e.rawType == EventType.MouseDown || e.rawType == EventType.MouseUp))
            sceneClickAt = EditorApplication.timeSinceStartup;
    }

    static void OnSelection()
    {
        var go = Selection.activeGameObject;
        var prev = last;
        last = go;
        if (busy || !On || go == null || Selection.objects.Length != 1) return;
        if (EditorApplication.timeSinceStartup - sceneClickAt > 0.5) return;   // not a Scene view click

        var tag = go.GetComponentInParent<ItemLevelTag>(true);
        if (tag == null) return;
        var item = tag.transform;

        Transform pile = null;
        for (var t = item.parent; t != null; t = t.parent)
        {
            if (t.name.StartsWith("Pile_")) { pile = t; break; }
            if (t.name.EndsWith("_FallingObjects")) break;
        }

        // First click on a pile picks the pile; while the pile (or one of its items) is selected, clicks pick items.
        bool insidePile = pile != null && prev != null && prev.transform.IsChildOf(pile);
        var target = pile != null && !insidePile ? pile.gameObject : item.gameObject;
        if (target == go) return;

        // Set after Unity has finished its own pick, so it is not overwritten.
        EditorApplication.delayCall += () =>
        {
            if (Selection.activeGameObject != go) return;
            busy = true;
            Selection.activeGameObject = target;
            last = target;
            busy = false;
        };
    }
}
