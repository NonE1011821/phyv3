// Unity 上方選單：Tools → Build Coordinate Grid
// 在場景裡畫出座標格：一格 = 1 個 Unity 單位，原點 = (0, 0)
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class BuildCoordinateGrid
{
    // ===== 想調整就改這裡，再重新執行一次 =====
    const int   RangeX     = 20;     // x 從 -20 畫到 20
    const int   RangeY     = 12;     // y 從 -12 畫到 12
    const int   LabelEvery = 2;      // 每幾格標一個數字
    const float GridWidth  = 0.02f;  // 細格線粗細
    const float AxisWidth  = 0.06f;  // x、y 軸粗細
    const float LabelSize  = 2.5f;   // 數字大小
    static readonly Color GridColor = new Color(1f, 1f, 1f, 0.12f);
    static readonly Color AxisColor = new Color(1f, 1f, 1f, 0.85f);
    const string MatPath = "Assets/Prefab/GridLine.mat";

    [MenuItem("Tools/Build Coordinate Grid")]
    static void Build()
    {
        var old = GameObject.Find("CoordinateGrid");
        if (old != null) Undo.DestroyObjectImmediate(old);

        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Sprites/Default")) { name = "GridLine" };
            AssetDatabase.CreateAsset(mat, MatPath);
        }

        var root = new GameObject("CoordinateGrid");
        Undo.RegisterCreatedObjectUndo(root, "Build Coordinate Grid");

        // 細格線
        var grid = Child(root.transform, "Grid");
        for (int i = -RangeX; i <= RangeX; i++)
            if (i != 0) Line(grid, mat, new Vector3(i, -RangeY), new Vector3(i, RangeY), GridWidth, GridColor, -20);
        for (int j = -RangeY; j <= RangeY; j++)
            if (j != 0) Line(grid, mat, new Vector3(-RangeX, j), new Vector3(RangeX, j), GridWidth, GridColor, -20);

        // x、y 軸
        var axes = Child(root.transform, "Axes");
        Line(axes, mat, new Vector3(-RangeX, 0), new Vector3(RangeX, 0), AxisWidth, AxisColor, -10);
        Line(axes, mat, new Vector3(0, -RangeY), new Vector3(0, RangeY), AxisWidth, AxisColor, -10);

        // 數字
        var labels = Child(root.transform, "Labels");
        for (int i = -RangeX; i <= RangeX; i += LabelEvery)
            if (i != 0) Label(labels, i.ToString(), new Vector3(i, -0.3f), TextAlignmentOptions.Center);
        for (int j = -RangeY; j <= RangeY; j += LabelEvery)
            if (j != 0) Label(labels, j.ToString(), new Vector3(-0.35f, j), TextAlignmentOptions.Right);
        Label(labels, "0", new Vector3(-0.3f, -0.3f), TextAlignmentOptions.Center);
        Label(labels, "x", new Vector3(RangeX - 0.3f, 0.35f), TextAlignmentOptions.Center);
        Label(labels, "y", new Vector3(0.35f, RangeY - 0.3f), TextAlignmentOptions.Center);

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!string.IsNullOrEmpty(scene.path)) EditorSceneManager.SaveScene(scene);
        Debug.Log("座標格建立完成，場景已存檔。");
    }

    static Transform Child(Transform parent, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    static void Line(Transform parent, Material mat, Vector3 a, Vector3 b, float width, Color c, int order)
    {
        var go = new GameObject("Line");
        go.transform.SetParent(parent, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = mat;
        lr.useWorldSpace = false;
        lr.positionCount = 2;
        lr.SetPosition(0, a);
        lr.SetPosition(1, b);
        lr.widthMultiplier = width;
        lr.startColor = lr.endColor = c;
        lr.sortingOrder = order;   // 畫在物體後面
        lr.shadowCastingMode = ShadowCastingMode.Off;
        lr.receiveShadows = false;
    }

    static void Label(Transform parent, string text, Vector3 pos, TextAlignmentOptions align)
    {
        var go = new GameObject("Label_" + text);
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshPro>();
        t.text = text;
        t.fontSize = LabelSize;
        t.color = AxisColor;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.rectTransform.sizeDelta = new Vector2(1f, 0.5f);
        t.rectTransform.localPosition = pos;
        t.sortingOrder = -4;   // 在地板（-5）前面，方塊（0）後面
    }
}
