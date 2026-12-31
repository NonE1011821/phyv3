using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 「World」頁：重力加速度 g（向下為正，m/s²）和時間間隔 dt（每一個物理步幾秒）
// 只有建造模式可以改，模擬開始後只能看
//   g  每次按 Play 都從 9.81 開始
//   dt 會記住上次的設定；目前的值也顯示在 V-t 圖的標題，避免量錯
public class WorldSettings : MonoBehaviour
{
    public TMP_InputField gravityInput;
    public TMP_InputField timestepInput;
    public Button applyButton;
    public TMP_Text statusText;          // 顯示目前的 g 和 dt
    public TMP_Text graphTitle;          // V-t 圖的標題
    public float defaultGravity = 9.81f;

    const string TimestepKey = "world.dt";
    const float MinTimestep = 0.0005f;   // 太小電腦會跑不動
    const float MaxTimestep = 0.1f;      // 太大會穿過物體

    private SimulationControl sim;

    void Start()
    {
        sim = FindAnyObjectByType<SimulationControl>();
        SetGravity(defaultGravity);
        SetTimestep(PlayerPrefs.GetFloat(TimestepKey, 0.02f));
        Refresh();
    }

    void Update()
    {
        // 模擬開始後鎖住，避免實驗做到一半被改掉
        bool editable = sim == null || !sim.HasStarted;
        if (gravityInput != null) gravityInput.interactable = editable;
        if (timestepInput != null) timestepInput.interactable = editable;
        if (applyButton != null) applyButton.interactable = editable;
    }

    // 接到 Apply 按鈕
    public void Apply()
    {
        if (sim != null && sim.HasStarted) return;
        if (TryRead(gravityInput, out float g)) SetGravity(g);
        if (TryRead(timestepInput, out float dt) && dt > 0f)
        {
            SetTimestep(dt);
            PlayerPrefs.SetFloat(TimestepKey, Time.fixedDeltaTime);
        }
        Refresh();   // 亂打的欄位會還原成目前的值
    }

    static void SetGravity(float g) => Physics2D.gravity = new Vector2(0f, -g);   // 向下

    static void SetTimestep(float dt) => Time.fixedDeltaTime = Mathf.Clamp(dt, MinTimestep, MaxTimestep);

    void Refresh()
    {
        float g = -Physics2D.gravity.y, dt = Time.fixedDeltaTime;
        if (gravityInput != null) gravityInput.SetTextWithoutNotify(g.ToString("0.###", CultureInfo.InvariantCulture));
        if (timestepInput != null) timestepInput.SetTextWithoutNotify(dt.ToString("0.#####", CultureInfo.InvariantCulture));
        if (statusText != null) statusText.text = $"Now g = {g:0.###} m/s²   dt = {dt:0.#####} s";
        if (graphTitle != null) graphTitle.text = $"v-t graph  (dt = {dt:0.#####} s)";
    }

    static bool TryRead(TMP_InputField field, out float v)
    {
        v = 0f;
        return field != null && float.TryParse(field.text, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
    }
}
