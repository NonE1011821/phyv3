# 2D 物理沙盒（Unity）

用 Unity 製作的可自訂場景 2D 物理沙盒。使用者不用寫程式，就能自己放置物體、施加外力，搭建想做的物理實驗，再開始模擬觀察結果。

這是高中專題研究「用 Unity 製作可自訂場景的 2D 物理沙盒，模擬結果和牛頓力學理論值的誤差有多大？」的程式專案。

## 怎麼執行

1. 安裝 [Unity Hub](https://unity.com/download)，並安裝 **Unity 6000.6.10f1**（或相近的 Unity 6 版本）。
2. 下載這個專案：按右上角綠色的 **Code → Download ZIP**，解壓縮。
3. 在 Unity Hub 按 **Add → Add project from disk**，選這個資料夾。
4. 打開專案後，在 Project 視窗開啟 `Assets/Scenes/SampleScene`，按上方的 ▶ Play。

> 如果場景是空的，可以用上方選單重建：
> **Tools → Rebuild Settings UI**、**Tools → Build Coordinate Grid**、**Tools → Build Floor**

## 功能

**建造**
- 左側面板輸入位置（X、Y）、寬、高、角度、質量、彈性、摩擦係數，按 **Spawn** 生成物體
- 生成前會用半透明黃色預覽物體的位置、大小和角度
- 在 Spawner 頁用方向鍵移動生成位置（每次 1 格，按住 Shift 為 0.1 格）
- 勾選 **Static** 可以生成固定不動的物體（斜面、牆、平台）
- 無限座標格背景：單位是公尺，原點在 (0, 0)；縮放時格線間距會自動調整
- 零摩擦地板，上表面在 y = 0

**世界設定**
- 左側下拉選單切到 **World**，可以調整重力加速度 g（預設 9.81 m/s²）和時間間隔 dt（預設 0.02 秒，越小越準但越吃效能）
- 切到 **Preference**，可以設定錨點（Anchor X、Y：輸入的座標對應物體的哪一點，改大小時該點固定不動，右上角面板也使用同一個錨點）、生成位置的偏移量（Offset X、Y）和是否顯示生成預覽

**選取與修改**
- 左鍵點物體選取，右上角面板顯示並可修改它的位置、大小、角度、質量、彈性（Bounce）、摩擦係數（Friction）、Static
- 按 **Apply** 套用，按 **Delete**（或鍵盤 Delete）刪除

**施力**
- 選取物體後按 **Add Force** 加上一個力，畫成箭頭並標示大小
- 兩種模式：**Constant**（持續力，單位 N）和 **Impulse**（衝量，單位 N·s，在按 Start 時作用一次）
- 箭頭也可以點選、修改方向和大小、刪除

**模擬控制**
- **Start**：開始物理模擬（開始前物體會停在原地，方便擺放）
- **Pause / Resume**：暫停、繼續
- **Restart**：所有物體回到按 Start 那一刻的狀態
- 模擬開始後只能查看，不能修改或刪除

**條件式**
- 選取物體後按 **If Statement**，V-t 圖上方會出現一條條件：if [Time／Speed／X／Y] = [數字], [Pause]
- 到達或跨過該數值時自動暫停，並顯示內插出的時間；一次只能有一條

**V-t 圖**
- 右下角的圖表追蹤目前選取的物體，只在模擬進行中記錄
- 下方顯示時間 t、速率 v，以及目前這一段運動的加速度大小 a（最小平方法，碰撞後自動重新計算）
- 按 Restart 清空重來

**鏡頭**
- 滾輪：縮放
- 右鍵拖曳或 WASD：平移

## 程式架構

| 檔案 | 負責什麼 |
|---|---|
| `Logic.cs` | 讀取左側面板的輸入，生成物體 |
| `SpawnPreview.cs` | 生成前的半透明預覽 |
| `ShapeBlock.cs` | 用頂點產生物體的形狀（方塊、斜面） |
| `PageSwitcher.cs` | 用下拉選單切換設定頁面 |
| `WorldSettings.cs` | 重力加速度 g 與時間間隔 dt 的設定 |
| `Preferences.cs` | 錨點、生成偏移量與預覽開關 |
| `IfStatement.cs` | 條件式：到達指定數值時自動暫停 |
| `VTGraph.cs` | 右下角的 V-t 圖與加速度計算 |
| `BounceCorrection.cs` | 修正物理引擎反彈時多出的速度，避免越彈越高 |
| `InfiniteGrid.cs` | 跟著鏡頭畫出的無限座標格 |
| `SelectionManager.cs` | 滑鼠選取、刪除 |
| `SelectedInspector.cs` | 右上角的物體與力的設定面板 |
| `SimulationControl.cs` | Start / Pause / Restart |
| `ForceArrow.cs` | 力的箭頭、持續力與衝量 |
| `SandboxCamera.cs` | 鏡頭縮放、平移 |
| `Editor/*.cs` | 一鍵建立 UI、座標格、地板的編輯器工具 |

## 目前限制

- 兩個物體接觸時採用較小的摩擦係數，所以要做有摩擦的實驗時，接觸的兩個物體都要設定 Friction（地板預設是 0）
- 彈性設為 1 時，速度低於 Unity 的反彈門檻（預設 1 m/s）的碰撞不會反彈
- Restart 只還原位置、角度和速度；模擬中修改的大小、質量不會還原，模擬中刪除的物體也無法復原
- 目前只有方塊形狀可以從面板生成
- 沒有存檔功能，關掉後場景不會保留

## 下一階段

- 數據紀錄（匯出 V-t 數據）
- 彈簧
- 更方便的操作：用滑鼠拖曳物體、復原、儲存和讀取場景
