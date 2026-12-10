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
- 左側面板輸入位置（X、Y）、寬、高、角度、質量，按 **Spawn** 生成物體
- 勾選 **Static** 可以生成固定不動的物體（斜面、牆、平台）
- 座標格背景：一格 = 1 公尺，原點在 (0, 0)
- 零摩擦地板，上表面在 y = 0

**世界設定**
- 左側下拉選單切到 **World**，可以調整重力加速度 g（預設 9.81 m/s²）

**選取與修改**
- 左鍵點物體選取，右上角面板顯示並可修改它的位置、大小、角度、質量、Static
- 按 **Apply** 套用，按 **Delete**（或鍵盤 Delete）刪除

**施力**
- 選取物體後按 **Add Force** 加上一個力，畫成箭頭並標示大小
- 兩種模式：**Constant Force**（持續力，單位 N）和 **Impulse**（衝量，單位 N·s，在按 Start 時作用一次）
- 箭頭也可以點選、修改方向和大小、刪除

**模擬控制**
- **Start**：開始物理模擬（開始前物體會停在原地，方便擺放）
- **Pause / Resume**：暫停、繼續
- **Restart**：所有物體回到按 Start 那一刻的狀態
- 模擬開始後只能查看，不能修改或刪除

**鏡頭**
- 滾輪：縮放
- 右鍵拖曳或方向鍵：平移

## 程式架構

| 檔案 | 負責什麼 |
|---|---|
| `Logic.cs` | 讀取左側面板的輸入，生成物體 |
| `ShapeBlock.cs` | 用頂點產生物體的形狀（方塊、斜面） |
| `PageSwitcher.cs` | 用下拉選單切換設定頁面 |
| `WorldSettings.cs` | 重力加速度 g 的設定 |
| `SelectionManager.cs` | 滑鼠選取、刪除 |
| `SelectedInspector.cs` | 右上角的物體與力的設定面板 |
| `SimulationControl.cs` | Start / Pause / Restart |
| `ForceArrow.cs` | 力的箭頭、持續力與衝量 |
| `SandboxCamera.cs` | 鏡頭縮放、平移 |
| `Editor/*.cs` | 一鍵建立 UI、座標格、地板的編輯器工具 |

## 目前限制

- 只有地板是零摩擦；自己生成的物體（例如斜面）仍有 Unity 預設的摩擦力
- Restart 只還原位置、角度和速度；模擬中修改的大小、質量不會還原，模擬中刪除的物體也無法復原
- 目前只有方塊形狀可以從面板生成
- 沒有存檔功能，關掉後場景不會保留
- V-t 圖在舊版專案做過，換到目前的專案時沒有一起移過來，尚未重新加入

## 下一階段

- 重新加入 V-t 圖（追蹤被選取的物體）
- 斜面零摩擦設定、數據紀錄
- 彈簧
- 更方便的操作：用滑鼠拖曳物體、復原、儲存和讀取場景
