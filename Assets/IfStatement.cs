using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 條件式：if [Time / Speed / X / Y] = [數字] , [Pause]
//   一次只能有一條，綁在一個物體上，顯示在 V-t 圖上方
//   模擬是一步一步算的（每步 0.02 秒），數值幾乎不會剛好等於目標，
//   所以判斷的是「這一步有沒有到達或跨過目標」，再用內插算出剛好到達的時間
// 執行順序在 ForceArrow 之前：暫停的那一步，持續力才不會多推一次
[DefaultExecutionOrder(-100)]
public class IfStatement : MonoBehaviour
{
    public GameObject panel;
    public TMP_Dropdown variableDropdown;   // 0 = Time，1 = Speed，2 = X，3 = Y
    public TMP_InputField valueInput;
    public TMP_Dropdown actionDropdown;     // 0 = Pause
    public Button removeButton;
    public TMP_Text statusText;

    private static readonly string[] Names = { "t", "v", "x", "y" };
    private static readonly string[] Units = { "s", "m/s", "m", "m" };

    private GameObject target;
    private SimulationControl sim;
    private SelectionManager selection;
    private SelectedInspector inspector;
    private TextMeshPro tag3D;   // 物體上的「if」記號，看得出條件綁在哪一個物體

    private int steps;           // 按 Start 之後過了幾個物理步
    private bool hasPrevious;
    private float previous;
    private string result;       // 上一次觸發的結果

    void Start()
    {
        sim = FindAnyObjectByType<SimulationControl>();
        selection = FindAnyObjectByType<SelectionManager>();
        inspector = FindAnyObjectByType<SelectedInspector>();
        if (panel != null) panel.SetActive(false);
    }

    // 接到右上角的 If Statement 按鈕：綁到選取的物體（已經有的話就換過來）
    public void Attach()
    {
        if (selection == null || !selection.CanEdit) return;
        GameObject go = selection.Selected;
        if (go == null || go.GetComponent<ForceArrow>() != null) return;
        target = go;
        ResetRun();
        if (panel != null) panel.SetActive(true);
    }

    // 接到面板的 X 按鈕
    public void Remove()
    {
        if (selection != null && !selection.CanEdit) return;
        Clear();
    }

    void Clear()
    {
        target = null;
        ResetRun();
        if (panel != null) panel.SetActive(false);
        if (tag3D != null) tag3D.gameObject.SetActive(false);
    }

    void ResetRun()
    {
        steps = 0;
        hasPrevious = false;
        result = null;
    }

    void FixedUpdate()
    {
        if (sim == null) return;
        if (!sim.HasStarted) { if (steps > 0 || result != null) ResetRun(); return; }   // 按了 Restart
        if (!sim.IsRunning) return;

        float time = steps * Time.fixedDeltaTime;
        steps++;
        if (target == null || !TryGetGoal(out float goal)) return;

        int variable = variableDropdown.value;
        float current = Value(variable, time);
        // 小數累加會有很小的誤差（例如 25 變成 24.9999），差距在一步變化量的 5% 以內就算到達，才不會晚停一步
        float tol = Mathf.Max(1e-5f, 0.05f * Mathf.Abs(current - previous));
        bool reached = hasPrevious &&
                       ((previous < goal && current >= goal - tol) || (previous > goal && current <= goal + tol));
        if (reached)
        {
            // 內插：目標落在前一步和這一步之間的哪裡
            float f = Mathf.Clamp01((goal - previous) / (current - previous));
            float exact = variable == 0 ? goal : time - (1f - f) * Time.fixedDeltaTime;
            result = $"Paused: {Names[variable]} = {goal:0.###} {Units[variable]} at t ≈ {exact:0.000} s";
            if (actionDropdown == null || actionDropdown.value == 0) sim.Pause();
            // 剛好停在目標上，繼續之後不要馬上又觸發
            if (Mathf.Abs(current - goal) <= tol) current = goal;
        }
        previous = current;
        hasPrevious = true;
    }

    // X、Y 用錨點座標，跟右上角面板一致
    float Value(int variable, float time)
    {
        if (variable == 0) return time;
        if (variable == 1)
            return target.TryGetComponent(out Rigidbody2D rb) ? rb.linearVelocity.magnitude : 0f;
        Vector2 p = inspector != null ? inspector.AnchorPosition(target) : (Vector2)target.transform.position;
        return variable == 2 ? p.x : p.y;
    }

    bool TryGetGoal(out float goal)
    {
        goal = 0f;
        return valueInput != null &&
               float.TryParse(valueInput.text, NumberStyles.Float, CultureInfo.InvariantCulture, out goal);
    }

    void LateUpdate()
    {
        if (panel == null || !panel.activeSelf) return;
        if (target == null) { Clear(); return; }   // 物體被刪掉，條件也一起消失

        // 跟其他設定一樣，只有建造模式能改
        bool editable = sim == null || !sim.HasStarted;
        variableDropdown.interactable = editable;
        valueInput.interactable = editable;
        actionDropdown.interactable = editable;
        removeButton.interactable = editable;

        if (statusText != null)
        {
            if (!TryGetGoal(out _)) statusText.text = "Enter a number";
            else if (result != null) statusText.text = result;
            else statusText.text = editable ? "Checks the object marked \"if\"" : "Waiting...";
        }

        if (tag3D == null)
        {
            tag3D = new GameObject("IfTag").AddComponent<TextMeshPro>();
            tag3D.text = "if";
            tag3D.fontStyle = FontStyles.Bold;
            tag3D.color = new Color(0.45f, 0.25f, 0.8f);
            tag3D.alignment = TextAlignmentOptions.Center;
            tag3D.textWrappingMode = TextWrappingModes.NoWrap;
            tag3D.rectTransform.sizeDelta = new Vector2(2f, 1f);
            tag3D.sortingOrder = 8;
        }
        tag3D.gameObject.SetActive(true);
        tag3D.transform.position = target.transform.position;
        Camera cam = Camera.main;
        if (cam != null) tag3D.fontSize = 28f / 1080f * 2f * cam.orthographicSize * 10f;   // 螢幕上大小固定
    }
}
