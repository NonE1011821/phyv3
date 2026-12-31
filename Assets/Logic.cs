using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Logic : MonoBehaviour
{
    public GameObject blockPrefab;

    [Header("Position")]
    public TMP_InputField xInput;
    public TMP_InputField yInput;

    [Header("Shape")]
    public TMP_InputField wInput;
    public TMP_InputField hInput;
    public TMP_InputField angleInput;
    public TMP_InputField massInput;
    public TMP_InputField bounceInput;     // 彈性 0～1
    public TMP_InputField frictionInput;   // 摩擦係數，預設 0

    [Header("Options")]
    public Preferences preferences;   // 生成位置的偏移量
    public Toggle staticToggle;   // 勾選 = 生成固定不動的物體（地板、斜面、牆）

    void Awake() => gameObject.AddComponent<SpawnPreview>();   // 半透明黃色的生成預覽

    // 讀取要生成的位置（方塊中心）、大小、角度；大小不合理時回傳 false（預覽也用這個，兩邊才會一致）
    public bool ReadShape(out Vector2 pos, out float w, out float h, out float angle)
    {
        pos = new Vector2(Read(xInput, 0f), Read(yInput, 0f));
        w = Read(wInput, 1f);
        h = Read(hInput, 1f);
        angle = Read(angleInput, 0f);
        if (preferences != null)
        {
            // 輸入的座標是錨點的位置，換算成方塊中心；有角度時，方塊會繞著錨點轉
            Vector2 anchor = preferences.AnchorLocal(w, h);
            pos += preferences.Offset - (Vector2)(Quaternion.Euler(0, 0, angle) * anchor);
        }
        return w > 0 && h > 0;
    }

    // 移動生成位置：把 X、Y 輸入框的數字加上 delta（方向鍵用）
    public void MoveSpawn(Vector2 delta)
    {
        Nudge(xInput, delta.x);
        Nudge(yInput, delta.y);
    }

    void Nudge(TMP_InputField field, float delta)
    {
        if (field == null || delta == 0f) return;
        float v = Mathf.Round((Read(field, 0f) + delta) * 1000f) / 1000f;   // 避免累積出 0.30000001
        field.text = v.ToString("0.###", CultureInfo.InvariantCulture);
    }

    // 接到 Spawn 按鈕的 On Click，生在輸入的 X、Y
    public void SpawnAtInput()
    {
        if (!ReadShape(out Vector2 pos, out float w, out float h, out float angle)) return;
        float mass = Read(massInput, 1f);
        if (mass <= 0) return;   // 不合理的數值就不生成

        GameObject obj = Instantiate(blockPrefab, pos, Quaternion.Euler(0, 0, angle));
        obj.GetComponent<ShapeBlock>().MakeBox(w, h);
        var rb = obj.GetComponent<Rigidbody2D>();
        rb.mass = mass;   // 形狀設好之後再設質量
        SelectedInspector.SetMaterial(obj, Mathf.Max(0f, Read(frictionInput, 0f)), Mathf.Clamp01(Read(bounceInput, 0f)));
        obj.AddComponent<BounceCorrection>();   // 避免彈性碰撞越彈越高
        if (staticToggle != null && staticToggle.isOn)
            rb.bodyType = RigidbodyType2D.Static;   // 固定不動，不受重力、不會被撞走
    }

    // 讀輸入框；空白或沒填就用預設值
    float Read(TMP_InputField field, float fallback)
    {
        if (field == null) return fallback;
        return float.TryParse(field.text, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : fallback;
    }
}