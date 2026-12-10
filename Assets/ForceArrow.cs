using System.Collections.Generic;
using TMPro;
using UnityEngine;

public enum ForceKind { Constant, Impulse }

// 物體上的一個力，畫成箭頭 + 標籤（例如「5 N」）
//   Constant（持續力）：模擬中每一個物理步都推，單位 N，F = ma
//   Impulse（衝量）  ：按 Start 的那一刻推一下，單位 N·s，Δv = J / m
// 方向是世界座標的角度：0° = 向右，90° = 向上，不會跟著物體旋轉
public class ForceArrow : MonoBehaviour
{
    public Rigidbody2D target;
    public ForceKind kind = ForceKind.Constant;
    public float magnitude = 5f;
    public float direction = 0f;

    public static readonly List<ForceArrow> All = new List<ForceArrow>();

    const float Length = 1.6f;        // 箭頭長度（不管力多大都一樣長，大小看標籤）
    const float HeadLength = 0.4f;
    const float ShaftWidth = 0.08f;
    const float HeadWidth = 0.35f;
    static readonly Color ConstantColor = new Color(1f, 0.55f, 0.2f);   // 橘：持續力
    static readonly Color ImpulseColor = new Color(0.3f, 0.8f, 1f);     // 藍：衝量
    static readonly Color HighlightColor = new Color(1f, 0.95f, 0.4f);  // 選中：亮黃
    static Material lineMat;

    private LineRenderer shaft, head;
    private TextMeshPro label;
    private SimulationControl sim;
    private bool highlighted;

    public Vector2 Dir => new Vector2(Mathf.Cos(direction * Mathf.Deg2Rad), Mathf.Sin(direction * Mathf.Deg2Rad));

    // 在物體上加一個力（預設 5 N 向右的持續力）
    public static ForceArrow Create(Rigidbody2D target)
    {
        var go = new GameObject("Force");
        var arrow = go.AddComponent<ForceArrow>();
        arrow.target = target;
        arrow.LateUpdate();   // 馬上擺到正確位置
        return arrow;
    }

    void Awake()
    {
        if (lineMat == null) lineMat = new Material(Shader.Find("Sprites/Default"));

        shaft = NewLine("Shaft");
        shaft.SetPosition(0, Vector3.zero);
        shaft.SetPosition(1, new Vector3(Length - HeadLength, 0, 0));
        shaft.widthMultiplier = ShaftWidth;

        // 箭頭的三角形：一條從寬變成 0 的線
        head = NewLine("Head");
        head.SetPosition(0, new Vector3(Length - HeadLength, 0, 0));
        head.SetPosition(1, new Vector3(Length, 0, 0));
        head.widthCurve = new AnimationCurve(new Keyframe(0, HeadWidth), new Keyframe(1, 0));
        head.widthMultiplier = 1f;

        var labelGO = new GameObject("Label");
        labelGO.transform.SetParent(transform, false);
        label = labelGO.AddComponent<TextMeshPro>();
        label.fontSize = 3f;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.rectTransform.sizeDelta = new Vector2(3f, 0.6f);
        label.sortingOrder = 21;

        // 讓箭頭可以被滑鼠點到（Trigger 不會撞到任何東西）
        var hitbox = gameObject.AddComponent<BoxCollider2D>();
        hitbox.isTrigger = true;
        hitbox.size = new Vector2(Length, HeadWidth + 0.1f);
        hitbox.offset = new Vector2(Length / 2f, 0);

        sim = FindAnyObjectByType<SimulationControl>();
    }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    // 跟著物體走：箭頭的尾巴從物體邊緣出發
    void LateUpdate()
    {
        if (target == null) { Destroy(gameObject); return; }   // 物體被刪了，力也一起消失

        Vector2 d = Dir;
        Vector2 center = target.transform.position;
        float edge = 0f;
        var col = target.GetComponent<Collider2D>();
        if (col != null)
        {
            Vector2 ext = col.bounds.extents;
            float tx = Mathf.Abs(d.x) > 1e-4f ? ext.x / Mathf.Abs(d.x) : float.MaxValue;
            float ty = Mathf.Abs(d.y) > 1e-4f ? ext.y / Mathf.Abs(d.y) : float.MaxValue;
            edge = Mathf.Min(tx, ty);
        }

        Vector3 start = center + d * (edge + 0.1f);
        start.z = -1f;
        transform.SetPositionAndRotation(start, Quaternion.Euler(0, 0, direction));

        Color c = highlighted ? HighlightColor : (kind == ForceKind.Constant ? ConstantColor : ImpulseColor);
        shaft.startColor = shaft.endColor = c;
        head.startColor = head.endColor = c;
        label.color = c;
        label.text = kind == ForceKind.Constant ? $"{magnitude:0.##} N" : $"{magnitude:0.##} N·s";
        label.transform.SetPositionAndRotation(start + (Vector3)(d * (Length + 0.55f)), Quaternion.identity);
    }

    // 持續力：模擬中每一個物理步都推
    void FixedUpdate()
    {
        if (sim == null) sim = FindAnyObjectByType<SimulationControl>();
        if (kind != ForceKind.Constant || sim == null || !sim.IsRunning) return;
        if (target != null && target.bodyType == RigidbodyType2D.Dynamic)
            target.AddForce(Dir * magnitude, ForceMode2D.Force);
    }

    // 衝量：SimulationControl 在按下 Start 時呼叫
    public void OnSimulationStart()
    {
        if (kind == ForceKind.Impulse && target != null && target.bodyType == RigidbodyType2D.Dynamic)
            target.AddForce(Dir * magnitude, ForceMode2D.Impulse);
    }

    public void SetHighlighted(bool on) => highlighted = on;

    LineRenderer NewLine(string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = lineMat;
        lr.useWorldSpace = false;
        lr.positionCount = 2;
        lr.sortingOrder = 20;   // 畫在物體前面
        return lr;
    }
}
