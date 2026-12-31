using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

// 無限座標格：每一幀依照鏡頭看到的範圍重新畫格線、座標軸和刻度
//   縮放時自動換間距（1、2、5、10…），格線數量大致固定
//   線條粗細和數字大小在螢幕上看起來固定
//   座標軸跑出畫面時，刻度數字貼在畫面邊緣
public class InfiniteGrid : MonoBehaviour
{
    public Camera cam;
    public int targetLines = 20;          // 畫面高度內大約幾條格線
    public float gridWidthPx = 1f;        // 細格線粗細（像素）
    public float axisWidthPx = 2.5f;      // 座標軸粗細（像素）
    const float LabelSize = 28f;          // 數字大小（以畫面高 1080 為準，會跟著視窗等比例縮放）
    public Color gridColor = new Color(1f, 1f, 1f, 0.12f);
    public Color axisColor = new Color(1f, 1f, 1f, 0.85f);

    private Material mat;
    private readonly List<LineRenderer> lines = new List<LineRenderer>();
    private readonly List<TextMeshPro> labels = new List<TextMeshPro>();
    private int lineUsed, labelUsed;

    void Awake()
    {
        if (cam == null) cam = Camera.main;
        mat = new Material(Shader.Find("Sprites/Default"));
    }

    void LateUpdate()
    {
        if (cam == null) { cam = Camera.main; if (cam == null) return; }

        float h = cam.orthographicSize, w = h * cam.aspect;
        Vector2 c = cam.transform.position;
        float left = c.x - w, right = c.x + w, bottom = c.y - h, top = c.y + h;
        float px = 2f * h / Mathf.Max(1, Screen.height);   // 1 像素 = 幾個世界單位

        float step = NiceStep(2f * h / targetLines);
        float labelStep = step * 2f;
        lineUsed = labelUsed = 0;

        // 細格線（x = 0、y = 0 留給座標軸）
        float gw = gridWidthPx * px;
        for (int i = Mathf.FloorToInt(left / step); i <= Mathf.CeilToInt(right / step); i++)
            if (i != 0) Line(new Vector2(i * step, bottom), new Vector2(i * step, top), gw, gridColor, -20);
        for (int i = Mathf.FloorToInt(bottom / step); i <= Mathf.CeilToInt(top / step); i++)
            if (i != 0) Line(new Vector2(left, i * step), new Vector2(right, i * step), gw, gridColor, -20);

        // 座標軸
        float aw = axisWidthPx * px;
        if (left <= 0 && right >= 0) Line(new Vector2(0, bottom), new Vector2(0, top), aw, axisColor, -10);
        if (bottom <= 0 && top >= 0) Line(new Vector2(left, 0), new Vector2(right, 0), aw, axisColor, -10);

        // 刻度數字：沿著座標軸，軸跑出畫面就貼著邊緣
        float f = LabelSize / 1080f * 2f * h;
        float xLabelY = Mathf.Clamp(-f * 0.9f, bottom + f * 0.9f, top - f * 0.9f);
        float yLabelX = Mathf.Clamp(-f * 0.5f, left + f * 3f, right - f * 0.5f);
        for (int i = Mathf.CeilToInt(left / labelStep); i <= Mathf.FloorToInt(right / labelStep); i++)
            if (i != 0) Label(Format(i * labelStep), new Vector2(i * labelStep, xLabelY), f, new Vector2(0.5f, 0.5f), TextAlignmentOptions.Center);
        for (int i = Mathf.CeilToInt(bottom / labelStep); i <= Mathf.FloorToInt(top / labelStep); i++)
            if (i != 0) Label(Format(i * labelStep), new Vector2(yLabelX, i * labelStep), f, new Vector2(1f, 0.5f), TextAlignmentOptions.Right);
        if (left <= 0 && right >= 0 && bottom <= 0 && top >= 0)
            Label("0", new Vector2(-f * 0.5f, -f * 0.9f), f, new Vector2(1f, 0.5f), TextAlignmentOptions.Right);

        // 這一幀沒用到的先藏起來
        for (int i = lineUsed; i < lines.Count; i++) lines[i].enabled = false;
        for (int i = labelUsed; i < labels.Count; i++) labels[i].enabled = false;
    }

    // 1、2、5、10、20、50… 中最接近的間距
    static float NiceStep(float raw)
    {
        float pow = Mathf.Pow(10f, Mathf.Floor(Mathf.Log10(raw)));
        float n = raw / pow;
        return (n <= 1f ? 1f : n <= 2f ? 2f : n <= 5f ? 5f : 10f) * pow;
    }

    static string Format(float v) => (Mathf.Abs(v) < 1e-6f ? 0f : v).ToString("0.##");

    void Line(Vector2 a, Vector2 b, float width, Color color, int order)
    {
        if (lineUsed == lines.Count)
        {
            var go = new GameObject("GridLine");
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = mat;
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lines.Add(lr);
        }
        var l = lines[lineUsed++];
        l.enabled = true;
        l.SetPosition(0, a);
        l.SetPosition(1, b);
        l.widthMultiplier = width;
        l.startColor = l.endColor = color;
        l.sortingOrder = order;
    }

    void Label(string text, Vector2 pos, float size, Vector2 pivot, TextAlignmentOptions align)
    {
        if (labelUsed == labels.Count)
        {
            var go = new GameObject("GridLabel");
            go.transform.SetParent(transform, false);
            var t = go.AddComponent<TextMeshPro>();
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.sortingOrder = -4;   // 在地板（-5）前面，物體（0）後面
            labels.Add(t);
        }
        var tx = labels[labelUsed++];
        tx.enabled = true;
        tx.text = text;
        tx.color = axisColor;
        tx.fontSize = size * 10f;   // TextMeshPro 的字級 10 ≈ 1 個世界單位
        tx.alignment = align;
        tx.rectTransform.pivot = pivot;
        tx.rectTransform.sizeDelta = new Vector2(size * 6f, size * 1.5f);
        tx.rectTransform.position = new Vector3(pos.x, pos.y, 0f);
    }
}
