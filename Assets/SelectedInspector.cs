using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 右上角的「選取」面板
//   選到物體：顯示位置、大小、角度、質量、Static，可以 Apply、Delete、Add Force
//   選到力：  顯示種類、大小、方向，可以 Apply、Delete
//   模擬開始後（按過 Start）：只能看，不能改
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
    public Toggle staticToggle;
    public Button applyButton;
    public Button deleteButton;
    public Button addForceButton;

    [Header("Force")]
    public GameObject forceSection;
    public TMP_Dropdown forceModeDropdown;   // 0 = Constant Force，1 = Impulse
    public TMP_InputField forceInput;
    public TMP_InputField directionInput;
    public Button forceApplyButton;
    public Button forceDeleteButton;

    private GameObject shown;
    private bool shownEditable = true;

    void Start()
    {
        if (panel != null) panel.SetActive(false);
    }

    void Update()
    {
        GameObject sel = selection != null ? selection.Selected : null;
        if (sel == null) sel = null;   // 被刪掉的物體當成「沒有」
        bool editable = selection == null || selection.CanEdit;

        // 選取換了，或從建造模式切到模擬（反之亦然）：重新整理面板
        if (!ReferenceEquals(sel, shown) || editable != shownEditable)
        {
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
                ? $"Constant force {arrow.magnitude:0.##} N at {arrow.direction:0}°"
                : $"Impulse {arrow.magnitude:0.##} N·s at {arrow.direction:0}°";

        var rb = sel.GetComponent<Rigidbody2D>();
        Vector2 p = rb != null ? rb.position : (Vector2)sel.transform.position;
        float v = rb != null ? rb.linearVelocity.magnitude : 0f;
        return $"Now ({p.x:0.00}, {p.y:0.00})   v = {v:0.00} m/s";
    }

    void SetEditable(bool on)
    {
        foreach (var f in new[] { xInput, yInput, wInput, hInput, angleInput, massInput, forceInput, directionInput })
            if (f != null) f.interactable = on;
        foreach (var b in new[] { applyButton, deleteButton, addForceButton, forceApplyButton, forceDeleteButton })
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
        Vector2 p = rb != null ? rb.position : (Vector2)go.transform.position;
        float angle = rb != null ? rb.rotation : go.transform.eulerAngles.z;
        Vector2 size = GetSize(go);

        Set(xInput, p.x);
        Set(yInput, p.y);
        Set(wInput, size.x);
        Set(hInput, size.y);
        Set(angleInput, angle);
        Set(massInput, rb != null ? rb.mass : 1f);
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
        Vector2 cur = rb != null ? rb.position : (Vector2)go.transform.position;
        Vector2 size = GetSize(go);

        float x = Read(xInput, cur.x);
        float y = Read(yInput, cur.y);
        float w = Read(wInput, size.x);
        float h = Read(hInput, size.y);
        float angle = Read(angleInput, rb != null ? rb.rotation : go.transform.eulerAngles.z);
        float mass = Read(massInput, rb != null ? rb.mass : 1f);
        if (w <= 0 || h <= 0 || mass <= 0) return;   // 不合理的數值就不套用

        // 大小：方塊重新產生形狀；地板這種用圖片的就改縮放
        if (go.TryGetComponent(out ShapeBlock shape)) shape.MakeBox(w, h);
        else go.transform.localScale = new Vector3(w, h, 1f);

        // 位置和角度：瞬移
        go.transform.SetPositionAndRotation(new Vector3(x, y, go.transform.position.z), Quaternion.Euler(0, 0, angle));

        if (rb != null)
        {
            bool makeStatic = staticToggle != null && staticToggle.isOn;
            rb.bodyType = makeStatic ? RigidbodyType2D.Static : RigidbodyType2D.Dynamic;
            rb.position = new Vector2(x, y);
            rb.rotation = angle;

            if (!makeStatic)
            {
                rb.mass = mass;                     // 形狀設好之後再設質量
                rb.linearVelocity = Vector2.zero;   // 瞬移後從靜止開始
                rb.angularVelocity = 0f;
                rb.WakeUp();
            }
        }

        Fill(go);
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

    static void Set(TMP_InputField field, float v)
    {
        if (field != null) field.SetTextWithoutNotify(v.ToString("0.##", CultureInfo.InvariantCulture));
    }

    static float Read(TMP_InputField field, float fallback)
    {
        if (field == null) return fallback;
        return float.TryParse(field.text, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : fallback;
    }
}
