using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 「World」頁：調整重力加速度 g（向下為正，單位 m/s²）
// 只有建造模式可以改，模擬開始後只能看
public class WorldSettings : MonoBehaviour
{
    public TMP_InputField gravityInput;
    public Button applyButton;
    public TMP_Text statusText;          // 顯示目前的 g
    public float defaultGravity = 9.81f;

    private SimulationControl sim;

    void Start()
    {
        sim = FindAnyObjectByType<SimulationControl>();
        SetGravity(defaultGravity);
    }

    void Update()
    {
        // 模擬開始後鎖住，避免實驗做到一半 g 被改掉
        bool editable = sim == null || !sim.HasStarted;
        if (gravityInput != null) gravityInput.interactable = editable;
        if (applyButton != null) applyButton.interactable = editable;
    }

    // 接到 Apply 按鈕
    public void Apply()
    {
        if (sim != null && sim.HasStarted) return;
        if (gravityInput == null) return;
        if (float.TryParse(gravityInput.text, NumberStyles.Float, CultureInfo.InvariantCulture, out float g))
            SetGravity(g);
        else
            SetGravity(-Physics2D.gravity.y);   // 亂打的話就還原成目前的值
    }

    void SetGravity(float g)
    {
        Physics2D.gravity = new Vector2(0f, -g);   // 向下
        if (gravityInput != null)
            gravityInput.SetTextWithoutNotify(g.ToString("0.###", CultureInfo.InvariantCulture));
        if (statusText != null)
            statusText.text = $"Now g = {g:0.###} m/s²";
    }
}
