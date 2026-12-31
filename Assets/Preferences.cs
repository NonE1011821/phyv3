using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 「Preference」頁：錨點、生成位置的偏移量、要不要顯示預覽
// 改了馬上生效，並存在電腦裡，下次按 Play 會記得
public class Preferences : MonoBehaviour
{
    public TMP_Dropdown anchorXDropdown;   // 0 = Left，1 = Center，2 = Right
    public TMP_Dropdown anchorYDropdown;   // 0 = Bottom，1 = Center，2 = Top
    public TMP_InputField offsetXInput;
    public TMP_InputField offsetYInput;
    public Toggle previewToggle;

    // 預設錨點是底邊中央：Y 填 0 時，不管多高都剛好站在地板上，改高度也只會往上長
    const int DefaultAnchorX = 1;
    const int DefaultAnchorY = 0;
    const float DefaultOffsetX = 0f;
    const float DefaultOffsetY = 0f;

    // 錨點相對於方塊中心的位置（還沒旋轉）
    public Vector2 AnchorLocal(float w, float h)
    {
        int ax = anchorXDropdown != null ? anchorXDropdown.value : 1;
        int ay = anchorYDropdown != null ? anchorYDropdown.value : 1;
        return new Vector2((ax - 1) * w / 2f, (ay - 1) * h / 2f);
    }

    // 錨點的位置 = 輸入的 X、Y + Offset
    public Vector2 Offset => new Vector2(Read(offsetXInput), Read(offsetYInput));
    public bool ShowPreview => previewToggle == null || previewToggle.isOn;
    public bool PageOpen => offsetXInput != null && offsetXInput.gameObject.activeInHierarchy;

    void Awake()
    {
        Load(anchorXDropdown, "pref.anchorX", DefaultAnchorX);
        Load(anchorYDropdown, "pref.anchorY", DefaultAnchorY);
        Load(offsetXInput, "pref.offsetX", DefaultOffsetX);
        Load(offsetYInput, "pref.offsetY", DefaultOffsetY);
        if (previewToggle != null)
        {
            previewToggle.SetIsOnWithoutNotify(PlayerPrefs.GetInt("pref.preview", 1) == 1);
            previewToggle.onValueChanged.AddListener(on => PlayerPrefs.SetInt("pref.preview", on ? 1 : 0));
        }
    }

    static void Load(TMP_Dropdown dropdown, string key, int fallback)
    {
        if (dropdown == null) return;
        dropdown.SetValueWithoutNotify(PlayerPrefs.GetInt(key, fallback));
        dropdown.onValueChanged.AddListener(v => PlayerPrefs.SetInt(key, v));
    }

    static void Load(TMP_InputField field, string key, float fallback)
    {
        if (field == null) return;
        field.SetTextWithoutNotify(PlayerPrefs.GetFloat(key, fallback).ToString("0.###", CultureInfo.InvariantCulture));
        field.onEndEdit.AddListener(_ => PlayerPrefs.SetFloat(key, Read(field)));
    }

    // 空白或亂打當成 0
    static float Read(TMP_InputField field) =>
        field != null && float.TryParse(field.text, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : 0f;
}
