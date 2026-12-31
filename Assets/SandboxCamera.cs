using UnityEngine;
using UnityEngine.InputSystem;

// 放在 Main Camera 上
// 滾輪 = 以滑鼠為中心縮放，右鍵拖曳 = 平移，WASD = 平移
public class SandboxCamera : MonoBehaviour
{
    public float minSize = 2f;       // 最近
    public float maxSize = 40f;      // 最遠
    public float zoomStep = 1.1f;    // 每一格滾輪縮放幾倍
    public float keyPanSpeed = 1f;   // WASD 速度（每秒移動幾個「畫面高度」）

    private Camera cam;
    private bool panning;
    private Vector3 panAnchor;       // 開始拖曳時，滑鼠底下的世界座標

    void Awake() => cam = GetComponent<Camera>();

    void Update()
    {
        var mouse = Mouse.current;
        if (mouse == null) return;
        Vector2 screen = mouse.position.ReadValue();

        // 滾輪縮放：縮放前後，讓滑鼠底下的那一點保持不動
        float scroll = mouse.scroll.ReadValue().y;
        if (scroll != 0 && !SelectionManager.PointerOverUI())
        {
            Vector3 before = cam.ScreenToWorldPoint(screen);
            float steps = Mathf.Clamp(scroll, -3f, 3f);
            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize * Mathf.Pow(zoomStep, -steps), minSize, maxSize);
            Vector3 after = cam.ScreenToWorldPoint(screen);
            transform.position += before - after;
        }

        // 右鍵拖曳平移：讓一開始抓住的那一點一直跟著滑鼠
        if (mouse.rightButton.wasPressedThisFrame && !SelectionManager.PointerOverUI())
        {
            panning = true;
            panAnchor = cam.ScreenToWorldPoint(screen);
        }
        if (!mouse.rightButton.isPressed) panning = false;
        if (panning)
            transform.position += panAnchor - cam.ScreenToWorldPoint(screen);

        // WASD 平移（在輸入框打字、或按著 ⌘ / Ctrl 時不動，例如 ⌘S 存檔）
        var kb = Keyboard.current;
        if (kb != null && !SelectionManager.TypingInInputField() &&
            !kb.ctrlKey.isPressed && !kb.leftMetaKey.isPressed && !kb.rightMetaKey.isPressed)
        {
            Vector2 dir = Vector2.zero;
            if (kb.aKey.isPressed) dir.x -= 1;
            if (kb.dKey.isPressed) dir.x += 1;
            if (kb.wKey.isPressed) dir.y += 1;
            if (kb.sKey.isPressed) dir.y -= 1;
            transform.position += (Vector3)(dir * cam.orthographicSize * keyPanSpeed * Time.deltaTime);
        }
    }
}
