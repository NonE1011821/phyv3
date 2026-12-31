using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 右上角的「選取」面板
//   選到物體：顯示位置、大小、角度、質量、Static，可以 Apply、Delete、Add Force
//   選到力：  顯示種類、大小、方向，可以 Apply、Delete
//   模擬開始後（按過 Start）：只能看，不能改
//   X、Y 是「錨點」的座標，跟 Spawner 用同一個設定（Preference 頁的 Anchor）
public class SelectedInspector : MonoBehaviour
{
    public SelectionManager selection;
    public GameObject panel;
    public TMP_Text titleText;
    public TMP_Text liveText;   // 即時資訊

    [Header("Object")]
    public GameObject objectSection;
    public TMP_InputField xInput;
    public TMP_InputField yInput;
    public TMP_InputField wInput;
    public TMP_InputField hInput;
    public TMP_InputField angleInput;
    public TMP_InputField massInput;
    public TMP_InputField bounceInput;     // 彈性 0～1（1 = 完全彈性碰撞）
    public TMP_InputField frictionInput;   // 摩擦係數（0 = 無摩擦）
    public Toggle staticToggle;
    public Button applyButton;
    public Button deleteButton;
    public Button addForceButton;
    public Button ifButton;

    [Header("Force")]
    public GameObject forceSection;
    public TMP_Dropdown forceModeDropdown;   // 0 = Constant（持續力），1 = Impulse（衝量）
    public TMP_InputField forceInput;
    public TMP_InputField directionInput;
    public Button forceApplyButton;
    public Button forceDeleteButton;

    private GameObject shown;
    private bool shownEditable = true;
    private Preferences prefs;
    private Vector2 shownAnchor;   // 面板目前是用哪個錨點顯示的

    void Start()
    {
        prefs = FindAnyObjectByType<Preferences>();
        if (panel != null) panel.SetActive(false);
    }

    // 錨點相對於物體中心的位置（已經算進旋轉）；沒有偏好設定時就是中心
    Vector2 AnchorOffset(Vector2 size, float angle)
    {
        if (prefs == null) return Vector2.zero;
        Vector2 local = prefs.AnchorLocal(size.x, size.y);
        return Quaternion.Euler(0, 0, angle) * local;
    }

    // 物體錨點現在的世界座標
    public Vector2 AnchorPosition(GameObject go)
    {
        var rb = go.GetComponent<Rigidbody2D>();
        Vector2 center = rb != null ? rb.position : (Vector2)go.transform.position;
        float angle = rb != null ? rb.rotation : go.transform.eulerAngles.z;
        return center + AnchorOffset(GetSize(go), angle);
    }

    void Update()
    {
        GameObject sel = selection != null ? selection.Selected : null;
        if (sel == null) sel = null;   // 被刪掉的物體當成「沒有」
        bool editable = selection == null || selection.CanEdit;

        // 選取換了、錨點換了，或從建造模式切到模擬（反之亦然）：重新整理面板
        Vector2 anchor = prefs != null ? prefs.AnchorLocal(1f, 1f) : Vector2.zero;
        if (!ReferenceEquals(sel, shown) || editable != shownEditable || anchor != shownAnchor)
        {
            shownAnchor = anchor;
            shown = sel;
            shownEditable = editable;
            panel.SetActive(sel != null);
            if (sel != null)
            {
                bool isForce = sel.GetComponent<ForceArrow>() != null;
                objectSection.SetActive(!isForce);
                forceSection.SetActive(isForce);
                if (titleText != null)
                    titleText.text = (isForce ? "Force" : "Object") + (editable ? "" : "  (view only)");
                Fill(sel);
            }
            SetEditable(editable);
        }

        if (sel != null && liveText != null) liveText.text = LiveInfo(sel);
    }

    string LiveInfo(GameObject sel)
    {
        if (sel.TryGetComponent(out ForceArrow arrow))
            return arrow.kind == ForceKind.Constant
                ? $"Constant {arrow.magnitude:0.##} N at {arrow.direction:0}°"
                : $"Impulse {arrow.magnitude:0.##} N·s at {arrow.direction:0}°";

        var rb = sel.GetComponent<Rigidbody2D>();
        Vector2 p = AnchorPosition(sel);
        float v = rb != null ? rb.linearVelocity.magnitude : 0f;
        return $"Now ({p.x:0.00}, {p.y:0.00})   v = {v:0.00} m/s";
    }

    void SetEditable(bool on)
    {
        foreach (var f in new[] { xInput, yInput, wInput, hInput, angleInput, massInput, bounceInput, frictionInput, forceInput, directionInput })
            if (f != null) f.interactable = on;
        foreach (var b in new[] { applyButton, deleteButton, addForceButton, ifButton, forceApplyButton, forceDeleteButton })
            if (b != null) b.interactable = on;
        if (staticToggle != null) staticToggle.interactable = on;
        if (forceModeDropdown != null) forceModeDropdown.interactable = on;
    }

    // ===== 填入目前的數值 =====

    void Fill(GameObject go)
    {
        if (go.TryGetComponent(out ForceArrow arrow))
        {
            if (forceModeDropdown != null)
                forceModeDropdown.SetValueWithoutNotify(arrow.kind == ForceKind.Impulse ? 1 : 0);
            Set(forceInput, arrow.magnitude);
            Set(directionInput, arrow.direction);
            return;
        }

        var rb = go.GetComponent<Rigidbody2D>();
        Vector2 p = AnchorPosition(go);
        float angle = rb != null ? rb.rotation : go.transform.eulerAngles.z;
        Vector2 size = GetSize(go);

        Set(xInput, p.x);
        Set(yInput, p.y);
        Set(wInput, size.x);
        Set(hInput, size.y);
        Set(angleInput, angle);
        Set(massInput, rb != null ? rb.mass : 1f);
        GetMaterial(go, out float friction, out float bounce);
        Set(bounceInput, bounce);
        Set(frictionInput, friction);
        if (staticToggle != null)
            staticToggle.SetIsOnWithoutNotify(rb != null && rb.bodyType == RigidbodyType2D.Static);
    }

    // ===== 物體 =====

    // 接到物體的 Apply：瞬移到輸入的位置，並套用大小、角度、質量、Static
    public void Apply()
    {
        if (selection == null || !selection.CanEdit) return;
        GameObject go = selection.Selected;
        if (go == null || go.GetComponent<ForceArrow>() != null) return;

        var rb = go.GetComponent<Rigidbody2D>();
        Vector2 cur = AnchorPosition(go);
        Vector2 size = GetSize(go);

        float x = Read(xInput, cur.x);
        float y = Read(yInput, cur.y);
        float w = Read(wInput, size.x);
        float h = Read(hInput, size.y);
        float angle = Read(angleInput, rb != null ? rb.rotation : go.transform.eulerAngles.z);
        float mass = Read(massInput, rb != null ? rb.mass : 1f);
        GetMaterial(go, out float curFriction, out float curBounce);
        float bounce = Mathf.Clamp01(Read(bounceInput, curBounce));
        float friction = Mathf.Max(0f, Read(frictionInput, curFriction));
        if (w <= 0 || h <= 0 || mass <= 0) return;   // 不合理的數值就不套用

        // 大小：方塊重新產生形狀；地板這種用圖片的就改縮放
        if (go.TryGetComponent(out ShapeBlock shape)) shape.MakeBox(w, h);
        else go.transform.localScale = new Vector3(w, h, 1f);

        // 位置和角度：瞬移。輸入的是錨點座標，換算成中心；所以改大小或角度時，錨點固定不動
        Vector2 center = new Vector2(x, y) - AnchorOffset(new Vector2(w, h), angle);
        go.transform.SetPositionAndRotation(new Vector3(center.x, center.y, go.transform.position.z), Quaternion.Euler(0, 0, angle));

        if (rb != null)
        {
            bool makeStatic = staticToggle != null && staticToggle.isOn;
            rb.bodyType = makeStatic ? RigidbodyType2D.Static : RigidbodyType2D.Dynamic;
            rb.position = center;
            rb.rotation = angle;

            if (!makeStatic)
            {
                rb.mass = mass;                     // 形狀設好之後再設質量
                rb.linearVelocity = Vector2.zero;   // 瞬移後從靜止開始
                rb.angularVelocity = 0f;
                rb.WakeUp();
            }
        }

        SetMaterial(go, friction, bounce);
        Fill(go);
    }

    // ===== 物理材質：彈性和摩擦 =====

    // 沒設定過的物體用 Unity 預設值：摩擦 0.4、彈性 0
    static void GetMaterial(GameObject go, out float friction, out float bounce)
    {
        var col = go.GetComponent<Collider2D>();
        var m = col != null ? col.sharedMaterial : null;
        friction = m != null ? m.friction : 0.4f;
        bounce = m != null ? m.bounciness : 0f;
    }

    // 每個物體有自己的一份材質，改一個不會影響其他物體
    public static void SetMaterial(GameObject go, float friction, float bounce)
    {
        var mat = new PhysicsMaterial2D("Custom_" + go.name)
        {
            friction = friction,
            bounciness = bounce,
            // 兩個物體相碰時：摩擦取比較小的，彈性取比較大的
            // → 斜面設 0 摩擦，滑塊在上面就是無摩擦；滑塊設彈性 1，撞地板也會完全反彈
            frictionCombine = PhysicsMaterialCombine2D.Minimum,
            bounceCombine = PhysicsMaterialCombine2D.Maximum,
        };
        foreach (var col in go.GetComponents<Collider2D>())
            if (!col.isTrigger) col.sharedMaterial = mat;
    }

    // 接到 Add Force：在選中的物體上加一個力，並改成選取那個力
    public void AddForce()
    {
        if (selection == null || !selection.CanEdit) return;
        GameObject go = selection.Selected;
        if (go == null || go.GetComponent<ForceArrow>() != null) return;
        if (!go.TryGetComponent(out Rigidbody2D rb)) return;

        var arrow = ForceArrow.Create(rb);
        selection.Select(arrow.gameObject);
    }

    // ===== 力 =====

    // 接到力的 Apply：改種類、大小、方向
    public void ApplyForce()
    {
        if (selection == null || !selection.CanEdit) return;
        GameObject go = selection.Selected;
        if (go == null || !go.TryGetComponent(out ForceArrow arrow)) return;

        float magnitude = Read(forceInput, arrow.magnitude);
        if (magnitude < 0) return;

        arrow.kind = forceModeDropdown != null && forceModeDropdown.value == 1 ? ForceKind.Impulse : ForceKind.Constant;
        arrow.magnitude = magnitude;
        arrow.direction = Read(directionInput, arrow.direction);
        Fill(go);
    }

    // ===== 小工具 =====

    static Vector2 GetSize(GameObject go)
    {
        if (go.TryGetComponent(out ShapeBlock shape) && shape.Width > 0)
            return new Vector2(shape.Width, shape.Height);
        return go.transform.localScale;   // 地板：寬高就是縮放
    }

    static string Format(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);

    static void Set(TMP_InputField field, float v)
    {
        if (field != null) field.SetTextWithoutNotify(Format(v));
    }

    static float Read(TMP_InputField field, float fallback)
    {
        // 沒改過的欄位直接用原本的精確值，不用顯示時四捨五入過的數字，物體才不會偏掉
        if (field == null || field.text == Format(fallback)) return fallback;
        return float.TryParse(field.text, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : fallback;
    }
}
