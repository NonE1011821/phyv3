using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// V-t 圖：追蹤目前選取的物體（選到力的箭頭時，追蹤它施力的物體）
//   只在模擬進行中記錄；Pause 暫停記錄；Restart 清空
//   v 用速率（速度的大小），所以斜面滑塊的斜率就是沿斜面的加速度
//   a 是「目前這一段運動」的加速度大小：分別對 vx、vy 做最小平方法
//   加速度突然改變時（碰撞、落地、離開斜面）會自動從新的一段重新算
[DefaultExecutionOrder(-200)]   // 比條件式先執行，暫停的那一步也會記錄到
[RequireComponent(typeof(CanvasRenderer))]
public class VTGraph : MaskableGraphic
{
    public TMP_Text readout;     // 下方的 t、v、a
    public TMP_Text vMaxLabel;   // 左上角：v 軸最大值
    public TMP_Text tMaxLabel;   // 右下角：t 軸最大值

    public Color lineColor = new Color(1f, 0.55f, 0.2f);
    public Color axisColor = new Color(1f, 1f, 1f, 0.7f);
    public Color gridColor = new Color(1f, 1f, 1f, 0.12f);
    public float lineWidth = 3f;

    const int MaxPoints = 4000;   // 太多點時每隔一個刪掉，畫面不會變慢

    private readonly List<Vector2> points = new List<Vector2>();   // (t, v)
    private Rigidbody2D target;
    private float t, tMax = 5f, vMax = 1f;
    private bool wasStarted;
    // 目前這一段運動的最小平方法累加值（s = 這一段開始後的時間）
    private int n;
    private double segStart, ss, sss, svx, svy, ssvx, ssvy;
    private Vector2 lastVel;
    private bool hasLast;
    private float accel = -1f;   // -1 = 還沒有結果

    private SimulationControl sim;
    private SelectionManager selection;

    void FixedUpdate()
    {
        if (!Application.isPlaying) return;
        if (sim == null) sim = FindAnyObjectByType<SimulationControl>();
        if (selection == null) selection = FindAnyObjectByType<SelectionManager>();

        bool started = sim != null && sim.HasStarted;
        if (wasStarted && !started) Clear();   // 按了 Restart
        wasStarted = started;

        Rigidbody2D rb = CurrentTarget();
        if (rb != target) { target = rb; Clear(); }

        if (target == null || sim == null || !sim.IsRunning) return;

        Vector2 vel = target.linearVelocity;
        float v = vel.magnitude;
        points.Add(new Vector2(t, v));
        AddSample(vel);

        if (points.Count > MaxPoints)
            for (int i = points.Count - 2; i > 0; i -= 2) points.RemoveAt(i);

        t += Time.fixedDeltaTime;
        while (t > tMax) tMax *= 2f;
        if (v > vMax) vMax = Mathf.Ceil(v * 1.2f);
        SetVerticesDirty();
    }

    void AddSample(Vector2 vel)
    {
        // 這一步的加速度和目前這一段差太多，代表換了一段運動
        if (hasLast && n >= 2)
        {
            Vector2 stepA = (vel - lastVel) / Time.fixedDeltaTime;
            Vector2 fitA = Fit();
            if ((stepA - fitA).magnitude > Mathf.Max(0.5f, 0.1f * fitA.magnitude)) ResetSegment();
        }
        if (n == 0) segStart = t;
        double s = t - segStart;
        n++; ss += s; sss += s * s;
        svx += vel.x; svy += vel.y; ssvx += s * vel.x; ssvy += s * vel.y;
        lastVel = vel; hasLast = true;
        if (n >= 5) accel = Fit().magnitude;   // 點太少時先保留上一段的結果
    }

    Vector2 Fit()
    {
        double d = n * sss - ss * ss;
        if (n < 2 || d <= 0) return Vector2.zero;
        return new Vector2((float)((n * ssvx - ss * svx) / d), (float)((n * ssvy - ss * svy) / d));
    }

    void ResetSegment()
    {
        n = 0; ss = sss = svx = svy = ssvx = ssvy = 0;
    }

    // 選取的物體；點空白、選到固定物體時，繼續追蹤原本那個
    Rigidbody2D CurrentTarget()
    {
        GameObject go = selection != null ? selection.Selected : null;
        if (go == null) return target;
        Rigidbody2D rb = go.TryGetComponent(out ForceArrow arrow) ? arrow.target : go.GetComponent<Rigidbody2D>();
        if (rb == null || rb.bodyType == RigidbodyType2D.Static) return target;
        return rb;
    }

    void Clear()
    {
        points.Clear();
        t = 0f; tMax = 5f; vMax = 1f;
        ResetSegment(); hasLast = false; accel = -1f;
        SetVerticesDirty();
    }

    void Update()
    {
        if (!Application.isPlaying) return;
        if (vMaxLabel != null) vMaxLabel.text = $"{vMax:0.#} m/s";
        if (tMaxLabel != null) tMaxLabel.text = $"{tMax:0.#} s";
        if (readout == null) return;

        if (target == null) { readout.text = "Select an object to track"; return; }
        float v = points.Count > 0 ? points[points.Count - 1].y : target.linearVelocity.magnitude;
        string a = accel < 0f ? "-" : accel.ToString("0.000");
        readout.text = $"t = {t:0.00} s   v = {v:0.00} m/s   a ≈ {a} m/s²";
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();

        // 格線
        for (int i = 1; i < 4; i++)
        {
            float x = r.xMin + r.width * i / 4f, y = r.yMin + r.height * i / 4f;
            Line(vh, new Vector2(x, r.yMin), new Vector2(x, r.yMax), 1f, gridColor);
            Line(vh, new Vector2(r.xMin, y), new Vector2(r.xMax, y), 1f, gridColor);
        }
        // 座標軸
        Line(vh, new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), 2f, axisColor);
        Line(vh, new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax), 2f, axisColor);

        // 資料
        for (int i = 1; i < points.Count; i++)
            Line(vh, ToRect(points[i - 1], r), ToRect(points[i], r), lineWidth, lineColor);
    }

    Vector2 ToRect(Vector2 p, Rect r) =>
        new Vector2(r.xMin + p.x / tMax * r.width, r.yMin + Mathf.Min(p.y / vMax, 1f) * r.height);

    static void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color c)
    {
        Vector2 dir = b - a;
        if (dir.sqrMagnitude < 1e-6f) return;
        Vector2 off = new Vector2(-dir.y, dir.x).normalized * (width / 2f);
        int start = vh.currentVertCount;
        UIVertex v = UIVertex.simpleVert;
        v.color = c;
        v.position = a - off; vh.AddVert(v);
        v.position = a + off; vh.AddVert(v);
        v.position = b + off; vh.AddVert(v);
        v.position = b - off; vh.AddVert(v);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start, start + 2, start + 3);
    }
}
