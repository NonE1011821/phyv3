using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// 生成預覽：在按 Spawn 之前，用半透明黃色顯示物體會出現的位置、大小和角度
// 只有建造模式、面板停在 Spawner 或 Preference 頁時才顯示，可以在 Preference 頁關掉；沒有碰撞，也不能被選取
// 顯示時，方向鍵會移動生成位置（直接改 X、Y 輸入框）：每次 1 格，按住 Shift 是 0.1 格
public class SpawnPreview : MonoBehaviour
{
    public float step = 1f;
    public float fineStep = 0.1f;       // 按住 Shift
    public float repeatDelay = 0.35f;   // 按住多久後開始連續移動
    public float repeatInterval = 0.06f;
    private float nextRepeat;

    public Color fillColor = new Color(1f, 0.9f, 0.2f, 0.3f);
    public Color outlineColor = new Color(1f, 0.9f, 0.2f, 0.9f);
    public float outlinePx = 2f;   // 外框粗細（像素）

    private Logic logic;
    private SimulationControl sim;
    private GameObject ghost;
    private LineRenderer outline;
    private Transform fill;
    private Transform anchorDot;   // 錨點：改大小時固定不動的那一點

    void Awake()
    {
        logic = GetComponent<Logic>();
        var mat = new Material(Shader.Find("Sprites/Default"));

        ghost = new GameObject("SpawnPreview");

        // 填色：1×1 的方形，用縮放改變大小
        var fillGO = new GameObject("Fill");
        fill = fillGO.transform;
        fill.SetParent(ghost.transform, false);
        var mesh = new Mesh
        {
            vertices = new Vector3[] { new(-0.5f, -0.5f), new(-0.5f, 0.5f), new(0.5f, 0.5f), new(0.5f, -0.5f) },
            triangles = new[] { 0, 1, 2, 0, 2, 3 },
        };
        mesh.colors = new[] { fillColor, fillColor, fillColor, fillColor };
        fillGO.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = fillGO.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.sortingOrder = 5;   // 在物體前面、力的箭頭後面

        // 錨點記號：用同一個方形，不透明
        var dotMesh = Instantiate(mesh);
        var dotColor = new Color(1f, 0.35f, 0.2f, 1f);
        dotMesh.colors = new[] { dotColor, dotColor, dotColor, dotColor };
        var dotGO = new GameObject("Anchor");
        anchorDot = dotGO.transform;
        anchorDot.SetParent(ghost.transform, false);
        dotGO.AddComponent<MeshFilter>().sharedMesh = dotMesh;
        var dotMR = dotGO.AddComponent<MeshRenderer>();
        dotMR.sharedMaterial = mat;
        dotMR.sortingOrder = 7;

        // 外框
        outline = ghost.AddComponent<LineRenderer>();
        outline.sharedMaterial = mat;
        outline.useWorldSpace = false;
        outline.loop = true;
        outline.positionCount = 4;
        outline.startColor = outline.endColor = outlineColor;
        outline.sortingOrder = 6;

        ghost.SetActive(false);
    }

    void MoveWithArrowKeys()
    {
        // 關掉 Unity 內建的「方向鍵切換 UI 選取」，不然按完 Spawn 再按方向鍵會跳到別的輸入框
        if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = false;

        var kb = Keyboard.current;
        if (kb == null || SelectionManager.TypingInInputField()) return;

        Vector2 dir = Vector2.zero;
        if (kb.leftArrowKey.isPressed)  dir.x -= 1;
        if (kb.rightArrowKey.isPressed) dir.x += 1;
        if (kb.upArrowKey.isPressed)    dir.y += 1;
        if (kb.downArrowKey.isPressed)  dir.y -= 1;
        if (dir == Vector2.zero) return;

        // 剛按下移動一次；按住一小段時間後連續移動
        bool pressed = kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame ||
                       kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame;
        if (pressed) nextRepeat = Time.unscaledTime + repeatDelay;
        else if (Time.unscaledTime >= nextRepeat) nextRepeat = Time.unscaledTime + repeatInterval;
        else return;

        logic.MoveSpawn(dir * (kb.shiftKey.isPressed ? fineStep : step));
    }

    void LateUpdate()
    {
        if (sim == null) sim = FindAnyObjectByType<SimulationControl>();
        bool building = sim == null || !sim.HasStarted;
        Preferences prefs = logic.preferences;
        bool spawnerOpen = logic.xInput != null && logic.xInput.gameObject.activeInHierarchy;
        bool pageOpen = spawnerOpen || (prefs != null && prefs.PageOpen);
        if (prefs != null && !prefs.ShowPreview) pageOpen = false;

        // 關掉預覽時，在 Spawner 頁還是可以用方向鍵改座標
        if (building && (spawnerOpen || pageOpen)) MoveWithArrowKeys();

        // 大小不合理（0 或負數）時不會生成，所以也不顯示
        if (!building || !pageOpen || !logic.ReadShape(out Vector2 pos, out float w, out float h, out float angle))
        {
            ghost.SetActive(false);
            return;
        }

        ghost.SetActive(true);
        ghost.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 0, angle));
        fill.localScale = new Vector3(w, h, 1f);

        float hw = w / 2f, hh = h / 2f;
        outline.SetPosition(0, new Vector3(-hw, -hh));
        outline.SetPosition(1, new Vector3(-hw, hh));
        outline.SetPosition(2, new Vector3(hw, hh));
        outline.SetPosition(3, new Vector3(hw, -hh));
        Camera cam = Camera.main;
        if (cam == null) return;
        float px = 2f * cam.orthographicSize / Mathf.Max(1, Screen.height);   // 1 像素 = 幾個世界單位
        outline.widthMultiplier = outlinePx * px;
        anchorDot.localPosition = prefs != null ? prefs.AnchorLocal(w, h) : Vector2.zero;
        anchorDot.localScale = Vector3.one * (10f * px);
    }
}
