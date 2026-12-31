using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 模擬控制：
//   建造模式：[Start]            物理暫停，物體停在原地，方便擺放
//   模擬中：  [Pause] [Restart]
//   暫停中：  [Resume] [Restart]
// Restart = 所有物體回到按下 Start 那一刻的狀態，並回到建造模式
public class SimulationControl : MonoBehaviour
{
    public TMP_Text buttonLabel;       // 主按鈕上的字
    public Image buttonImage;          // 主按鈕的底色
    public GameObject restartButton;   // 建造模式時隱藏

    public Color startColor = new Color(0.55f, 0.9f, 0.6f);   // 綠
    public Color pauseColor = new Color(1f, 0.85f, 0.35f);    // 黃

    public bool IsRunning { get; private set; }
    public bool HasStarted { get; private set; }   // 按過 Start，還沒 Restart

    private SimulationMode2D originalMode;

    // 按 Start 那一刻，每個物體的狀態
    struct Snapshot
    {
        public Vector2 position;
        public float rotation;
        public Vector2 velocity;
        public float angularVelocity;
    }
    private readonly Dictionary<Rigidbody2D, Snapshot> snapshots = new Dictionary<Rigidbody2D, Snapshot>();

    void Awake()
    {
        originalMode = Physics2D.simulationMode;
        SetRunning(false);
    }

    // 接到主按鈕：Start / Pause / Resume
    public void Toggle()
    {
        if (IsRunning)
        {
            SetRunning(false);   // Pause
            return;
        }

        bool wasStarted = HasStarted;
        if (!HasStarted)         // 從建造模式按 Start：先記住大家的位置
        {
            TakeSnapshot();
            HasStarted = true;
        }
        bool firstStart = !wasStarted;
        SetRunning(true);        // Start 或 Resume

        // 第一次按 Start：衝量在這一刻推一下（Resume 不會再推）
        if (firstStart)
            foreach (var arrow in ForceArrow.All.ToArray())
                arrow.OnSimulationStart();
    }

    // 給條件式（IfStatement）用：模擬中才會暫停
    public void Pause()
    {
        if (IsRunning) SetRunning(false);
    }

    // 接到 Restart 按鈕
    public void Restart()
    {
        // 模擬中才生成的物體 → 刪掉；原本就在的 → 放回去
        foreach (var rb in FindObjectsByType<Rigidbody2D>(FindObjectsSortMode.None))
        {
            if (!snapshots.TryGetValue(rb, out var s))
            {
                Destroy(rb.gameObject);
                continue;
            }

            rb.transform.SetPositionAndRotation(
                new Vector3(s.position.x, s.position.y, rb.transform.position.z),
                Quaternion.Euler(0, 0, s.rotation));
            rb.position = s.position;
            rb.rotation = s.rotation;
            if (rb.bodyType == RigidbodyType2D.Dynamic)
            {
                rb.linearVelocity = s.velocity;
                rb.angularVelocity = s.angularVelocity;
            }
        }
        Physics2D.SyncTransforms();

        snapshots.Clear();
        HasStarted = false;
        SetRunning(false);
    }

    void TakeSnapshot()
    {
        snapshots.Clear();
        foreach (var rb in FindObjectsByType<Rigidbody2D>(FindObjectsSortMode.None))
        {
            snapshots[rb] = new Snapshot
            {
                position = rb.position,
                rotation = rb.rotation,
                velocity = rb.bodyType == RigidbodyType2D.Dynamic ? rb.linearVelocity : Vector2.zero,
                angularVelocity = rb.bodyType == RigidbodyType2D.Dynamic ? rb.angularVelocity : 0f,
            };
        }
    }

    void SetRunning(bool run)
    {
        IsRunning = run;
        // FixedUpdate = Unity 自動跑物理；Script = 只有程式叫它才跑，我們不叫，所以全部停住
        Physics2D.simulationMode = run ? SimulationMode2D.FixedUpdate : SimulationMode2D.Script;
        RefreshButtons();
    }

    void RefreshButtons()
    {
        if (buttonLabel != null)
            buttonLabel.text = IsRunning ? "Pause" : (HasStarted ? "Resume" : "Start");
        if (buttonImage != null)
            buttonImage.color = IsRunning ? pauseColor : startColor;
        if (restartButton != null)
            restartButton.SetActive(HasStarted);
    }

    // 離開 Play 時還原，避免改到專案的物理設定
    void OnDestroy() => Physics2D.simulationMode = originalMode;
}
