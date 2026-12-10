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

    [Header("Options")]
    public Toggle staticToggle;   // 勾選 = 生成固定不動的物體（地板、斜面、牆）

    // 接到 Spawn 按鈕的 On Click，生在輸入的 X、Y
    public void SpawnAtInput()
    {
        float x = Read(xInput, 0f);
        float y = Read(yInput, 0f);
        Spawn(new Vector2(x, y));
    }

    void Spawn(Vector2 pos)
    {
        float w = Read(wInput, 1f);
        float h = Read(hInput, 1f);
        float angle = Read(angleInput, 0f);
        float mass = Read(massInput, 1f);
        if (w <= 0 || h <= 0 || mass <= 0) return;   // 不合理的數值就不生成

        GameObject obj = Instantiate(blockPrefab, pos, Quaternion.Euler(0, 0, angle));
        obj.GetComponent<ShapeBlock>().MakeBox(w, h);
        var rb = obj.GetComponent<Rigidbody2D>();
        rb.mass = mass;   // 形狀設好之後再設質量
        if (staticToggle != null && staticToggle.isOn)
            rb.bodyType = RigidbodyType2D.Static;   // 固定不動，不受重力、不會被撞走
    }

    // 讀輸入框；空白或沒填就用預設值
    float Read(TMP_InputField field, float fallback)
    {
        if (field == null) return fallback;
        return float.TryParse(field.text, out float v) ? v : fallback;
    }
}