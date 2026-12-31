// Unity 上方選單：Tools → Build Coordinate Grid
// 建立無限座標格（InfiniteGrid），按 Play 之後會跟著鏡頭畫出格線
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildCoordinateGrid
{
    [MenuItem("Tools/Build Coordinate Grid")]
    static void Build()
    {
        var old = GameObject.Find("CoordinateGrid");
        if (old != null) Undo.DestroyObjectImmediate(old);

        var root = new GameObject("CoordinateGrid");
        Undo.RegisterCreatedObjectUndo(root, "Build Coordinate Grid");
        root.AddComponent<InfiniteGrid>();

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!string.IsNullOrEmpty(scene.path)) EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = root;
        Debug.Log("無限座標格建立完成（按 Play 才會畫出來），場景已存檔。");
    }
}
