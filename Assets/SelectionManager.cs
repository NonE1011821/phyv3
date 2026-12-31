using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// 左鍵點物體或力的箭頭 = 選取，點空白 = 取消選取
// Delete / Backspace = 刪除選中的東西（只有建造模式可以）
public class SelectionManager : MonoBehaviour
{
    public Color highlightColor = new Color(1f, 0.8f, 0.25f);   // 選中物體時的顏色

    public GameObject Selected { get; private set; }
    private Color originalColor;
    private SimulationControl sim;

    // 建造模式（還沒按 Start，或已經 Restart）才能刪除、修改、加力
    public bool CanEdit
    {
        get
        {
            if (sim == null) sim = FindAnyObjectByType<SimulationControl>();
            return sim == null || !sim.HasStarted;
        }
    }

    void Update()
    {
        var mouse = Mouse.current;
        var keyboard = Keyboard.current;

        // 左鍵：選取（點在 UI 上就不處理）
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && !PointerOverUI())
        {
            Vector2 p = Camera.main.ScreenToWorldPoint(mouse.position.ReadValue());
            Physics2D.SyncTransforms();   // 物理暫停時也要拿到最新的位置
            Select(Pick(p));
        }

        // Delete / Backspace：刪除（正在輸入框打字時不算）
        if (Selected != null && keyboard != null && !TypingInInputField() &&
            (keyboard.deleteKey.wasPressedThisFrame || keyboard.backspaceKey.wasPressedThisFrame))
            DeleteSelected();
    }

    // 點到的東西：箭頭優先，其次是物體
    static GameObject Pick(Vector2 p)
    {
        Collider2D[] hits = Physics2D.OverlapPointAll(p);
        foreach (var c in hits)
        {
            var arrow = c.GetComponentInParent<ForceArrow>();
            if (arrow != null) return arrow.gameObject;
        }
        if (hits.Length == 0) return null;
        var hit = hits[0];
        return hit.attachedRigidbody != null ? hit.attachedRigidbody.gameObject : hit.gameObject;
    }

    // 接到 Delete 按鈕，或按 Delete / Backspace
    public void DeleteSelected()
    {
        if (Selected == null || !CanEdit) return;
        GameObject toDelete = Selected;
        Select(null);
        Destroy(toDelete);   // 物體被刪時，它身上的力會自己消失
    }

    public void Select(GameObject go)
    {
        if (Selected != null) Highlight(Selected, false);   // 先把上一個還原
        Selected = go;
        if (Selected != null) Highlight(Selected, true);
    }

    void Highlight(GameObject go, bool on)
    {
        if (go.TryGetComponent(out ForceArrow arrow)) { arrow.SetHighlighted(on); return; }
        if (on) { originalColor = GetColor(go); SetColor(go, highlightColor); }
        else SetColor(go, originalColor);
    }

    // ===== 顏色：地板用 SpriteRenderer，方塊用 MeshRenderer =====

    static Color GetColor(GameObject go)
    {
        if (go.TryGetComponent(out SpriteRenderer sr)) return sr.color;
        if (go.TryGetComponent(out MeshRenderer mr))
        {
            var block = new MaterialPropertyBlock();
            mr.GetPropertyBlock(block);
            if (!block.isEmpty) return block.GetColor("_Color");
            return mr.sharedMaterial != null ? mr.sharedMaterial.color : Color.white;
        }
        return Color.white;
    }

    static void SetColor(GameObject go, Color c)
    {
        if (go.TryGetComponent(out SpriteRenderer sr)) { sr.color = c; return; }
        if (go.TryGetComponent(out MeshRenderer mr))
        {
            // 用 PropertyBlock 只改這一個物體，不會改到共用的材質
            var block = new MaterialPropertyBlock();
            mr.GetPropertyBlock(block);
            block.SetColor("_Color", c);
            mr.SetPropertyBlock(block);
        }
    }

    // ===== 小工具 =====

    public static bool PointerOverUI() =>
        EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

    public static bool TypingInInputField()
    {
        var go = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        return go != null && go.TryGetComponent(out TMP_InputField field) && field.isFocused;   // 按 Enter 確認後就不算在打字
    }
}
