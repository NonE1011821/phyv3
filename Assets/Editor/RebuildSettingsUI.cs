// 放在 Assets/Editor/ 資料夾裡。Unity 上方選單：Tools → Rebuild Settings UI
using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class RebuildSettingsUI
{
    const string PrefabPath = "Assets/Prefab/Square.prefab";

    // ===== 想調大小就改這裡，再重新執行 Tools → Rebuild Settings UI =====
    const float FontSize   = 26;   // 標籤、輸入框、按鈕的字
    const float RowHeight  = FontSize * 1.3f;   // 每一列的高度 = 字體的 1.3 倍
    const float LabelWidth = 115;  // 左邊標籤的寬度
    const float PanelWidth = 400;  // 整個面板的寬度
    const float InspectorWidth = 340;  // 右上角「選取物件」面板的寬度

    [MenuItem("Tools/Rebuild Settings UI")]
    static void Build()
    {
        var oldCanvas = GameObject.Find("Canvas");
        var oldLogic = GameObject.Find("Logic");
        if (oldCanvas != null || oldLogic != null)
        {
            if (!EditorUtility.DisplayDialog("Rebuild Settings UI",
                    "要用新的 UI 取代場景裡現有的 Canvas 和 Logic 嗎？（可以按 Ctrl+Z 復原）", "取代", "取消"))
                return;
            if (oldCanvas != null) Undo.DestroyObjectImmediate(oldCanvas);
            if (oldLogic != null) Undo.DestroyObjectImmediate(oldLogic);
        }

        var res = new TMP_DefaultControls.Resources
        {
            standard   = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
            knob       = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark  = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
            dropdown   = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
            mask       = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd"),
        };

        // ---------- Canvas + EventSystem ----------
        var canvasGO = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.layer = LayerMask.NameToLayer("UI");
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        Undo.RegisterCreatedObjectUndo(canvasGO, "Rebuild Settings UI");

        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
            var newInput = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (newInput != null) es.AddComponent(newInput);
            else es.AddComponent<StandaloneInputModule>();
            Undo.RegisterCreatedObjectUndo(es, "Rebuild Settings UI");
        }

        // ---------- SettingsPanel（貼左側、高度填滿）----------
        var panel = new GameObject("SettingsPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasGO.transform, false);
        var prt = (RectTransform)panel.transform;
        prt.anchorMin = new Vector2(0, 0);
        prt.anchorMax = new Vector2(0, 1);
        prt.pivot = new Vector2(0, 0.5f);
        prt.sizeDelta = new Vector2(PanelWidth, 0);
        prt.anchoredPosition = Vector2.zero;
        var panelImg = panel.GetComponent<Image>();
        panelImg.sprite = res.background;
        panelImg.type = Image.Type.Sliced;
        panelImg.color = new Color(0.18f, 0.18f, 0.2f, 0.9f);
        AddVLG(panel, 10, 8);

        // ---------- Start / Pause（面板最上面）----------
        var simRow = NewUI("Row_Simulation", panel.transform);
        var shl = simRow.AddComponent<HorizontalLayoutGroup>();
        shl.spacing = 5;
        shl.childControlWidth = true;
        shl.childControlHeight = true;
        shl.childForceExpandWidth = true;
        shl.childForceExpandHeight = false;
        var startBtn = MakeButton(res, simRow.transform, "Start", new Color(0.55f, 0.9f, 0.6f));
        startBtn.gameObject.name = "StartButton";
        var restartBtn = MakeButton(res, simRow.transform, "Restart", new Color(1f, 0.45f, 0.45f));
        restartBtn.gameObject.name = "RestartButton";

        // ---------- Dropdown ----------
        var ddGO = TMP_DefaultControls.CreateDropdown(res);
        ddGO.name = "Dropdown";
        ddGO.transform.SetParent(panel.transform, false);
        var dd = ddGO.GetComponent<TMP_Dropdown>();
        dd.options.Clear();
        dd.AddOptions(new List<string> { "Spawner", "World", "Preference" });
        dd.value = 0;
        dd.RefreshShownValue();
        if (dd.captionText != null) dd.captionText.fontSize = FontSize;
        if (dd.itemText != null) dd.itemText.fontSize = FontSize;
        var template = dd.template;
        if (template != null)
        {
            var item = template.GetComponentInChildren<Toggle>(true);
            if (item != null) ((RectTransform)item.transform).sizeDelta = new Vector2(0, RowHeight);
            template.sizeDelta = new Vector2(template.sizeDelta.x, RowHeight * 3 + 10);
        }
        Height(ddGO, RowHeight);

        // ---------- Pages ----------
        var pages = NewUI("Pages", panel.transform);
        AddVLG(pages, 0, 0);

        var spawnerPage = NewUI("SpawnerPage", pages.transform);
        AddVLG(spawnerPage, 0, 5);

        var x     = Row(res, spawnerPage.transform, "X");
        var y     = Row(res, spawnerPage.transform, "Y");
        var w     = Row(res, spawnerPage.transform, "Width");
        var h     = Row(res, spawnerPage.transform, "Height");
        var angle = Row(res, spawnerPage.transform, "Angle");
        var mass  = Row(res, spawnerPage.transform, "Mass");
        var spBounce   = Row(res, spawnerPage.transform, "Bounce");
        var spFriction = Row(res, spawnerPage.transform, "Friction");

        // 預設值：生成在原點，1×1、1 kg
        x.text = "0";
        y.text = "0";
        w.text = "1";
        h.text = "1";
        mass.text = "1";
        angle.text = "0";
        spBounce.text = "0";
        spFriction.text = "0";

        var staticToggle = ToggleRow(res, spawnerPage.transform, "Static");

        var btnGO = TMP_DefaultControls.CreateButton(res);
        btnGO.name = "SpawnButton";
        btnGO.transform.SetParent(spawnerPage.transform, false);
        var btnText = btnGO.GetComponentInChildren<TMP_Text>();
        btnText.text = "Spawn";
        btnText.fontSize = FontSize;
        Height(btnGO, RowHeight);

        // World 頁：重力 g
        var otherPage = NewUI("WorldPage", pages.transform);
        AddVLG(otherPage, 0, 5);
        var gStatus = Label(res, otherPage.transform, "Now g = 9.81 m/s²");
        gStatus.GetComponent<LayoutElement>().preferredWidth = -1;
        var gStatusText = gStatus.GetComponent<TextMeshProUGUI>();
        gStatusText.fontSize = FontSize * 0.75f;
        gStatusText.color = new Color(0.75f, 0.75f, 0.8f);
        var gInput = Row(res, otherPage.transform, "g");
        gInput.text = "9.81";
        var dtInput = Row(res, otherPage.transform, "dt (s)");
        dtInput.text = "0.02";
        var gApply = MakeButton(res, otherPage.transform, "Apply", Color.white);
        gApply.GetComponent<LayoutElement>().preferredWidth = -1;
        otherPage.SetActive(false);

        // Preference 頁：生成偏移量、預覽開關
        var prefPage = NewUI("PreferencePage", pages.transform);
        AddVLG(prefPage, 0, 5);
        var ancX = DropdownRow(res, prefPage.transform, "Anchor X", new List<string> { "Left", "Center", "Right" });
        var ancY = DropdownRow(res, prefPage.transform, "Anchor Y", new List<string> { "Bottom", "Center", "Top" });
        ancX.value = 1;   // 預設：底邊中央
        ancX.RefreshShownValue();
        var offX = Row(res, prefPage.transform, "Offset X");
        var offY = Row(res, prefPage.transform, "Offset Y");
        offX.text = "0";
        offY.text = "0";
        var previewToggle = ToggleRow(res, prefPage.transform, "Preview");
        previewToggle.isOn = true;
        prefPage.SetActive(false);

        // ---------- PageSwitcher（放在 SettingsPanel 上）----------
        var psType = FindType("PageSwitcher");
        if (psType != null)
        {
            var ps = panel.AddComponent(psType);
            var so = new SerializedObject(ps);
            SetRef(so, ddGO.GetComponent<TMP_Dropdown>(), "dropdown");
            var arr = so.FindProperty("pages");
            if (arr != null && arr.isArray)
            {
                arr.arraySize = 3;
                arr.GetArrayElementAtIndex(0).objectReferenceValue = spawnerPage;
                arr.GetArrayElementAtIndex(1).objectReferenceValue = otherPage;
                arr.GetArrayElementAtIndex(2).objectReferenceValue = prefPage;
            }
            else Debug.LogWarning("PageSwitcher 找不到 pages 欄位，請手動拖入。");
            so.ApplyModifiedPropertiesWithoutUndo();

            var show = psType.GetMethod("ShowPage", new[] { typeof(int) });
            if (show != null)
                UnityEventTools.AddPersistentListener(dd.onValueChanged,
                    (UnityAction<int>)Delegate.CreateDelegate(typeof(UnityAction<int>), ps, show));
            else Debug.LogWarning("PageSwitcher 沒有 ShowPage(int)，Dropdown 事件請手動接。");
        }
        else Debug.LogWarning("找不到 PageSwitcher 腳本，請手動加到 SettingsPanel。");

        // ---------- 修正 Square Prefab，讓 ShapeBlock 能變形 ----------
        FixPrefab();

        // ---------- Logic 物件 ----------
        var logicType = FindType("Logic");
        if (logicType != null)
        {
            var logicGO = new GameObject("Logic");
            Undo.RegisterCreatedObjectUndo(logicGO, "Rebuild Settings UI");
            var logic = logicGO.AddComponent(logicType);
            var so = new SerializedObject(logic);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab != null) SetRef(so, prefab, "blockPrefab", "prefab", "squarePrefab");
            else Debug.LogWarning($"找不到 {PrefabPath}，Block Prefab 請手動拖入。");

            SetRef(so, x,     "xInput", "XInput");
            SetRef(so, y,     "yInput", "YInput");
            SetRef(so, w,     "wInput", "widthInput", "WInput");
            SetRef(so, h,     "hInput", "heightInput", "HInput");
            SetRef(so, angle, "angleInput", "AngleInput");
            SetRef(so, mass,  "massInput", "MassInput");
            SetRef(so, spBounce, "bounceInput");
            SetRef(so, spFriction, "frictionInput");
            SetRef(so, staticToggle, "staticToggle");

            // 偏好設定（也放在 Logic 上）
            var prefType = FindType("Preferences");
            if (prefType != null)
            {
                var prefs = logicGO.AddComponent(prefType);
                var pso = new SerializedObject(prefs);
                SetRef(pso, ancX, "anchorXDropdown");
                SetRef(pso, ancY, "anchorYDropdown");
                SetRef(pso, offX, "offsetXInput");
                SetRef(pso, offY, "offsetYInput");
                SetRef(pso, previewToggle, "previewToggle");
                pso.ApplyModifiedPropertiesWithoutUndo();
                SetRef(so, prefs, "preferences");
            }
            else Debug.LogWarning("找不到 Preferences 腳本，偏好設定沒有接線。");
            so.ApplyModifiedPropertiesWithoutUndo();

            var spawn = logicType.GetMethod("SpawnAtInput", Type.EmptyTypes);
            if (spawn != null)
                UnityEventTools.AddPersistentListener(btnGO.GetComponent<Button>().onClick,
                    (UnityAction)Delegate.CreateDelegate(typeof(UnityAction), logic, spawn));
            else Debug.LogWarning("Logic 沒有 SpawnAtInput()，Spawn 按鈕請手動接。");
        }
        else Debug.LogWarning("找不到 Logic 腳本，請手動建立 Logic 物件。");

        // ---------- 滑鼠選取／刪除（放在 Logic 上）----------
        var selType = FindType("SelectionManager");
        var logicObj = GameObject.Find("Logic");
        if (selType != null && logicObj != null && logicObj.GetComponent(selType) == null)
            logicObj.AddComponent(selType);

        // ---------- 鏡頭縮放／平移（放在 Main Camera 上）----------
        var camType = FindType("SandboxCamera");
        var cam = Camera.main;
        if (camType != null && cam != null && cam.GetComponent(camType) == null)
            Undo.AddComponent(cam.gameObject, camType);

        // ---------- 右上角：選取物件面板 ----------
        var insp = new GameObject("InspectorPanel", typeof(RectTransform), typeof(Image));
        insp.transform.SetParent(canvasGO.transform, false);
        var irt = (RectTransform)insp.transform;
        irt.anchorMin = irt.anchorMax = new Vector2(1, 1);
        irt.pivot = new Vector2(1, 1);
        irt.anchoredPosition = new Vector2(-10, -10);
        irt.sizeDelta = new Vector2(InspectorWidth, 0);
        var iImg = insp.GetComponent<Image>();
        iImg.sprite = res.background;
        iImg.type = Image.Type.Sliced;
        iImg.color = panelImg.color;
        AddVLG(insp, 10, 5);
        insp.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var iTitle = Label(res, insp.transform, "Object");
        iTitle.GetComponent<LayoutElement>().preferredWidth = -1;
        var iTitleText = iTitle.GetComponent<TextMeshProUGUI>();
        iTitleText.fontStyle = FontStyles.Bold;
        var iLive = Label(res, insp.transform, "Now (0, 0)");
        iLive.GetComponent<LayoutElement>().preferredWidth = -1;
        var iLiveText = iLive.GetComponent<TextMeshProUGUI>();
        iLiveText.fontSize = FontSize * 0.75f;
        iLiveText.color = new Color(0.75f, 0.75f, 0.8f);

        // 選到物體時顯示
        var objSection = NewUI("ObjectSection", insp.transform);
        AddVLG(objSection, 0, 5);
        var ix = Row(res, objSection.transform, "X");
        var iy = Row(res, objSection.transform, "Y");
        var iw = Row(res, objSection.transform, "Width");
        var ih = Row(res, objSection.transform, "Height");
        var ia = Row(res, objSection.transform, "Angle");
        var im = Row(res, objSection.transform, "Mass");
        var ib = Row(res, objSection.transform, "Bounce");
        var ifr = Row(res, objSection.transform, "Friction");
        var iStatic = ToggleRow(res, objSection.transform, "Static");
        var objBtns = ButtonRow(objSection.transform);
        var applyBtn = MakeButton(res, objBtns.transform, "Apply", Color.white);
        var deleteBtn = MakeButton(res, objBtns.transform, "Delete", new Color(1f, 0.6f, 0.6f));
        var addForceBtn = MakeButton(res, objSection.transform, "Add Force", new Color(1f, 0.75f, 0.45f));
        var ifBtn = MakeButton(res, objSection.transform, "If Statement", new Color(0.8f, 0.7f, 1f));

        // 選到力時顯示
        var forceSection = NewUI("ForceSection", insp.transform);
        AddVLG(forceSection, 0, 5);
        var fMode = DropdownRow(res, forceSection.transform, "Mode", new List<string> { "Constant", "Impulse" });
        var fMag = Row(res, forceSection.transform, "Force");
        var fDir = Row(res, forceSection.transform, "Dir (°)");
        var forceBtns = ButtonRow(forceSection.transform);
        var fApply = MakeButton(res, forceBtns.transform, "Apply", Color.white);
        var fDelete = MakeButton(res, forceBtns.transform, "Delete", new Color(1f, 0.6f, 0.6f));
        forceSection.SetActive(false);

        var inspType = FindType("SelectedInspector");
        if (inspType != null && logicObj != null)
        {
            var ic = logicObj.AddComponent(inspType);
            var iso = new SerializedObject(ic);
            var selComp = selType != null ? logicObj.GetComponent(selType) : null;
            if (selComp != null) SetRef(iso, selComp, "selection");
            SetRef(iso, insp, "panel");
            SetRef(iso, iTitleText, "titleText");
            SetRef(iso, iLiveText, "liveText");
            SetRef(iso, objSection, "objectSection");
            SetRef(iso, ix, "xInput");
            SetRef(iso, iy, "yInput");
            SetRef(iso, iw, "wInput");
            SetRef(iso, ih, "hInput");
            SetRef(iso, ia, "angleInput");
            SetRef(iso, im, "massInput");
            SetRef(iso, ib, "bounceInput");
            SetRef(iso, ifr, "frictionInput");
            SetRef(iso, iStatic, "staticToggle");
            SetRef(iso, applyBtn, "applyButton");
            SetRef(iso, deleteBtn, "deleteButton");
            SetRef(iso, addForceBtn, "addForceButton");
            SetRef(iso, ifBtn, "ifButton");
            SetRef(iso, forceSection, "forceSection");
            SetRef(iso, fMode, "forceModeDropdown");
            SetRef(iso, fMag, "forceInput");
            SetRef(iso, fDir, "directionInput");
            SetRef(iso, fApply, "forceApplyButton");
            SetRef(iso, fDelete, "forceDeleteButton");
            iso.ApplyModifiedPropertiesWithoutUndo();

            Listen(applyBtn, ic, "Apply");
            Listen(addForceBtn, ic, "AddForce");
            Listen(fApply, ic, "ApplyForce");
            if (selComp != null)
            {
                Listen(deleteBtn, selComp, "DeleteSelected");
                Listen(fDelete, selComp, "DeleteSelected");
            }
        }
        else Debug.LogWarning("找不到 SelectedInspector 腳本，選取物件面板沒有接線。");

        // ---------- Start / Pause 接線（放在 Logic 上）----------
        var simType = FindType("SimulationControl");
        if (simType != null && logicObj != null)
        {
            var sim = logicObj.AddComponent(simType);
            var sso = new SerializedObject(sim);
            SetRef(sso, startBtn.GetComponentInChildren<TMP_Text>(), "buttonLabel");
            SetRef(sso, startBtn.GetComponent<Image>(), "buttonImage");
            SetRef(sso, restartBtn.gameObject, "restartButton");
            sso.ApplyModifiedPropertiesWithoutUndo();
            var toggleM = simType.GetMethod("Toggle", Type.EmptyTypes);
            if (toggleM != null)
                UnityEventTools.AddPersistentListener(startBtn.onClick,
                    (UnityAction)Delegate.CreateDelegate(typeof(UnityAction), sim, toggleM));
            var restartM = simType.GetMethod("Restart", Type.EmptyTypes);
            if (restartM != null)
                UnityEventTools.AddPersistentListener(restartBtn.onClick,
                    (UnityAction)Delegate.CreateDelegate(typeof(UnityAction), sim, restartM));
        }
        else Debug.LogWarning("找不到 SimulationControl 腳本，Start 按鈕沒有接線。");

        // ---------- 重力設定（放在 Logic 上）----------
        var worldType = FindType("WorldSettings");
        if (worldType != null && logicObj != null)
        {
            var world = logicObj.AddComponent(worldType);
            var wso = new SerializedObject(world);
            SetRef(wso, gInput, "gravityInput");
            SetRef(wso, dtInput, "timestepInput");
            SetRef(wso, gApply, "applyButton");
            SetRef(wso, gStatusText, "statusText");
            wso.ApplyModifiedPropertiesWithoutUndo();
            Listen(gApply, world, "Apply");
        }
        else Debug.LogWarning("找不到 WorldSettings 腳本，重力設定沒有接線。");

        // ---------- 右下角：V-t 圖 ----------
        var vt = new GameObject("VTGraphPanel", typeof(RectTransform), typeof(Image));
        vt.transform.SetParent(canvasGO.transform, false);
        var vrt = (RectTransform)vt.transform;
        vrt.anchorMin = vrt.anchorMax = new Vector2(1, 0);
        vrt.pivot = new Vector2(1, 0);
        vrt.anchoredPosition = new Vector2(-10, 10);
        vrt.sizeDelta = new Vector2(560, 330);
        var vImg = vt.GetComponent<Image>();
        vImg.sprite = res.background;
        vImg.type = Image.Type.Sliced;
        vImg.color = panelImg.color;
        AddVLG(vt, 10, 5);

        var vTitle = Label(res, vt.transform, "v-t graph");
        vTitle.GetComponent<LayoutElement>().preferredWidth = -1;
        vTitle.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;
        if (worldType != null && logicObj != null)
        {
            var wtso = new SerializedObject(logicObj.GetComponent(worldType));
            SetRef(wtso, vTitle.GetComponent<TextMeshProUGUI>(), "graphTitle");
            wtso.ApplyModifiedPropertiesWithoutUndo();
        }

        var graphGO = NewUI("Graph", vt.transform);
        var gle = graphGO.AddComponent<LayoutElement>();
        gle.preferredHeight = 0;
        gle.flexibleHeight = 1;

        var vRead = Label(res, vt.transform, "Select an object to track");
        vRead.GetComponent<LayoutElement>().preferredWidth = -1;
        var vReadText = vRead.GetComponent<TextMeshProUGUI>();
        vReadText.fontSize = FontSize * 0.7f;

        // 軸的最大值標籤（放在圖表裡的角落）
        TextMeshProUGUI AxisLabel(string name, Vector2 corner, TextAlignmentOptions align)
        {
            var go = Label(res, graphGO.transform, "");
            go.name = name;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = corner;
            rt.anchoredPosition = new Vector2(corner.x == 0 ? 6 : -6, corner.y == 0 ? 4 : -2);
            rt.sizeDelta = new Vector2(200, 24);
            var tx = go.GetComponent<TextMeshProUGUI>();
            tx.fontSize = FontSize * 0.6f;
            tx.color = new Color(0.75f, 0.75f, 0.8f);
            tx.alignment = align;
            return tx;
        }
        var vMaxText = AxisLabel("VMax", new Vector2(0, 1), TextAlignmentOptions.TopLeft);
        var tMaxText = AxisLabel("TMax", new Vector2(1, 0), TextAlignmentOptions.BottomRight);

        var vtType = FindType("VTGraph");
        if (vtType != null)
        {
            var graph = graphGO.AddComponent(vtType);
            var gso = new SerializedObject(graph);
            SetRef(gso, vReadText, "readout");
            SetRef(gso, vMaxText, "vMaxLabel");
            SetRef(gso, tMaxText, "tMaxLabel");
            var rtProp = gso.FindProperty("m_RaycastTarget");
            if (rtProp != null) rtProp.boolValue = false;
            gso.ApplyModifiedPropertiesWithoutUndo();
        }
        else Debug.LogWarning("找不到 VTGraph 腳本，V-t 圖沒有建立。");

        // ---------- V-t 圖上方：條件式 ----------
        var ifPanel = new GameObject("IfPanel", typeof(RectTransform), typeof(Image));
        ifPanel.transform.SetParent(canvasGO.transform, false);
        var ifRT = (RectTransform)ifPanel.transform;
        ifRT.anchorMin = ifRT.anchorMax = ifRT.pivot = new Vector2(1, 0);
        ifRT.anchoredPosition = new Vector2(-10, vrt.anchoredPosition.y + vrt.sizeDelta.y + 10);
        ifRT.sizeDelta = new Vector2(vrt.sizeDelta.x, 0);   // 跟 V-t 圖一樣寬
        var ifImg = ifPanel.GetComponent<Image>();
        ifImg.sprite = res.background;
        ifImg.type = Image.Type.Sliced;
        ifImg.color = panelImg.color;
        AddVLG(ifPanel, 10, 5);
        ifPanel.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // if [變數] = [數字] , [動作] [X]
        var ifRow = ButtonRow(ifPanel.transform);
        ifRow.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
        Label(res, ifRow.transform, "if").GetComponent<LayoutElement>().preferredWidth = 24;
        var ifVar = MakeDropdown(res, ifRow.transform, "Variable", new List<string> { "Time", "Speed", "X", "Y" });
        Label(res, ifRow.transform, "=").GetComponent<LayoutElement>().preferredWidth = 18;
        var ifValue = MakeInput(res, ifRow.transform, "Value");
        ifValue.text = "1";
        Label(res, ifRow.transform, ",").GetComponent<LayoutElement>().preferredWidth = 10;
        var ifAction = MakeDropdown(res, ifRow.transform, "Action", new List<string> { "Pause" });
        var ifRemove = MakeButton(res, ifRow.transform, "X", new Color(1f, 0.6f, 0.6f));
        var ifRemoveLE = ifRemove.GetComponent<LayoutElement>();
        ifRemoveLE.preferredWidth = RowHeight;
        ifRemoveLE.flexibleWidth = 0;

        var ifStatus = Label(res, ifPanel.transform, "");
        var ifStatusLE = ifStatus.GetComponent<LayoutElement>();
        ifStatusLE.preferredWidth = -1;
        ifStatusLE.preferredHeight = RowHeight * 0.75f;
        var ifStatusText = ifStatus.GetComponent<TextMeshProUGUI>();
        ifStatusText.fontSize = FontSize * 0.7f;
        ifStatusText.color = new Color(0.75f, 0.75f, 0.8f);
        ifPanel.SetActive(false);

        var ifType = FindType("IfStatement");
        if (ifType != null && logicObj != null)
        {
            var ifs = logicObj.AddComponent(ifType);
            var ifso = new SerializedObject(ifs);
            SetRef(ifso, ifPanel, "panel");
            SetRef(ifso, ifVar, "variableDropdown");
            SetRef(ifso, ifValue, "valueInput");
            SetRef(ifso, ifAction, "actionDropdown");
            SetRef(ifso, ifRemove, "removeButton");
            SetRef(ifso, ifStatusText, "statusText");
            ifso.ApplyModifiedPropertiesWithoutUndo();
            Listen(ifBtn, ifs, "Attach");
            Listen(ifRemove, ifs, "Remove");
        }
        else Debug.LogWarning("找不到 IfStatement 腳本，條件式沒有接線。");

        // ---------- 存檔，避免再次遺失 ----------
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!string.IsNullOrEmpty(scene.path)) EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = panel;
        Debug.Log("Settings UI 重建完成，場景已存檔。");
    }

    // ===== 小工具 =====

    static void FixPrefab()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null) return;
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var sr = root.GetComponent<SpriteRenderer>();
            Color c = sr != null ? sr.color : Color.white;
            var box = root.GetComponent<BoxCollider2D>();
            if (box != null) UnityEngine.Object.DestroyImmediate(box);
            if (sr != null) UnityEngine.Object.DestroyImmediate(sr);

            if (root.GetComponent<MeshFilter>() == null) root.AddComponent<MeshFilter>();
            var mr = root.GetComponent<MeshRenderer>();
            if (mr == null) mr = root.AddComponent<MeshRenderer>();
            const string matPath = "Assets/Prefab/ShapeBlock.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Sprites/Default")) { name = "ShapeBlock", color = c };
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mr.sharedMaterial = mat;
            if (root.GetComponent<PolygonCollider2D>() == null) root.AddComponent<PolygonCollider2D>();
            root.transform.localScale = Vector3.one;

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log("Square Prefab 已改成 MeshFilter + MeshRenderer + PolygonCollider2D。");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static GameObject NewUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    static void AddVLG(GameObject go, int padding, float spacing)
    {
        var v = go.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(padding, padding, padding, padding);
        v.spacing = spacing;
        v.childAlignment = TextAnchor.UpperCenter;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
    }

    static void Height(GameObject go, float h)
    {
        var le = go.GetComponent<LayoutElement>();
        if (le == null) le = go.AddComponent<LayoutElement>();
        le.preferredHeight = h;
    }

    static GameObject Label(TMP_DefaultControls.Resources res, Transform parent, string text)
    {
        var go = TMP_DefaultControls.CreateText(res);
        go.name = "Label";
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = FontSize;
        t.color = Color.white;
        t.alignment = TextAlignmentOptions.MidlineLeft;
        var le = go.AddComponent<LayoutElement>();
        le.preferredWidth = LabelWidth;
        le.preferredHeight = RowHeight;
        return go;
    }

    // 一列：[標籤][輸入框]
    static TMP_InputField Row(TMP_DefaultControls.Resources res, Transform parent, string label)
    {
        var row = NewUI("Row_" + label, parent);
        var hl = row.AddComponent<HorizontalLayoutGroup>();
        hl.spacing = 5;
        hl.childAlignment = TextAnchor.MiddleLeft;
        hl.childControlWidth = true;
        hl.childControlHeight = true;
        hl.childForceExpandWidth = false;
        hl.childForceExpandHeight = false;   // 勾著的話，整列會被當成「可伸縮」，被拉高填滿面板

        var lbl = Label(res, row.transform, label);
        lbl.GetComponent<LayoutElement>().preferredWidth = LabelWidth;
        return MakeInput(res, row.transform, label);
    }

    static TMP_InputField MakeInput(TMP_DefaultControls.Resources res, Transform parent, string label)
    {
        var inputGO = TMP_DefaultControls.CreateInputField(res);
        inputGO.name = "Input_" + label;
        inputGO.transform.SetParent(parent, false);
        var le = inputGO.AddComponent<LayoutElement>();
        le.preferredWidth = 0;
        le.flexibleWidth = 1;
        le.preferredHeight = RowHeight;
        le.layoutPriority = 2;   // 蓋過 TMP_InputField 自己回報的高度（它的優先權是 1）

        var input = inputGO.GetComponent<TMP_InputField>();
        input.contentType = TMP_InputField.ContentType.DecimalNumber;
        input.pointSize = FontSize;
        return input;
    }

    // 一列：[標籤][勾選框]
    static Toggle ToggleRow(TMP_DefaultControls.Resources res, Transform parent, string label)
    {
        var row = NewUI("Row_" + label, parent);
        var hl = row.AddComponent<HorizontalLayoutGroup>();
        hl.spacing = 5;
        hl.childAlignment = TextAnchor.MiddleLeft;
        hl.childControlWidth = true;
        hl.childControlHeight = true;
        hl.childForceExpandWidth = false;
        hl.childForceExpandHeight = false;

        Label(res, row.transform, label);

        var uiRes = new DefaultControls.Resources
        {
            standard = res.standard, background = res.background, inputField = res.inputField,
            knob = res.knob, checkmark = res.checkmark, dropdown = res.dropdown, mask = res.mask,
        };
        var toggleGO = DefaultControls.CreateToggle(uiRes);
        toggleGO.name = "Toggle_" + label;
        toggleGO.transform.SetParent(row.transform, false);

        // 拿掉內建的舊版文字，標籤已經用左邊的 TMP 了
        var oldLabel = toggleGO.transform.Find("Label");
        if (oldLabel != null) UnityEngine.Object.DestroyImmediate(oldLabel.gameObject);

        var le = toggleGO.AddComponent<LayoutElement>();
        le.preferredWidth = RowHeight;
        le.preferredHeight = RowHeight;

        // 勾選框填滿這一格，打勾符號留一點邊
        var bg = (RectTransform)toggleGO.transform.Find("Background");
        Stretch(bg, 0);
        var check = (RectTransform)bg.Find("Checkmark");
        if (check != null) Stretch(check, RowHeight * 0.12f);

        var toggle = toggleGO.GetComponent<Toggle>();
        toggle.isOn = false;
        return toggle;
    }

    static void Stretch(RectTransform rt, float inset)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }

    static Button MakeButton(TMP_DefaultControls.Resources res, Transform parent, string text, Color color)
    {
        var go = TMP_DefaultControls.CreateButton(res);
        go.name = "Button_" + text;
        go.transform.SetParent(parent, false);
        var t = go.GetComponentInChildren<TMP_Text>();
        t.text = text;
        t.fontSize = FontSize;
        go.GetComponent<Image>().color = color;
        var le = go.AddComponent<LayoutElement>();
        le.preferredWidth = 0;
        le.flexibleWidth = 1;
        le.preferredHeight = RowHeight;
        return go.GetComponent<Button>();
    }

    static GameObject ButtonRow(Transform parent)
    {
        var row = NewUI("Row_Buttons", parent);
        var hl = row.AddComponent<HorizontalLayoutGroup>();
        hl.spacing = 5;
        hl.childControlWidth = true;
        hl.childControlHeight = true;
        hl.childForceExpandWidth = true;
        hl.childForceExpandHeight = false;
        return row;
    }

    // 一列：[標籤][下拉選單]
    static TMP_Dropdown DropdownRow(TMP_DefaultControls.Resources res, Transform parent, string label, List<string> options)
    {
        var row = NewUI("Row_" + label, parent);
        var hl = row.AddComponent<HorizontalLayoutGroup>();
        hl.spacing = 5;
        hl.childAlignment = TextAnchor.MiddleLeft;
        hl.childControlWidth = true;
        hl.childControlHeight = true;
        hl.childForceExpandWidth = false;
        hl.childForceExpandHeight = false;

        Label(res, row.transform, label);
        return MakeDropdown(res, row.transform, label, options);
    }

    static TMP_Dropdown MakeDropdown(TMP_DefaultControls.Resources res, Transform parent, string label, List<string> options)
    {
        var ddGO = TMP_DefaultControls.CreateDropdown(res);
        ddGO.name = "Dropdown_" + label;
        ddGO.transform.SetParent(parent, false);
        var dd = ddGO.GetComponent<TMP_Dropdown>();
        dd.options.Clear();
        dd.AddOptions(options);
        dd.value = 0;
        dd.RefreshShownValue();
        if (dd.captionText != null) dd.captionText.fontSize = FontSize;
        if (dd.itemText != null) dd.itemText.fontSize = FontSize;
        var template = dd.template;
        if (template != null)
        {
            var item = template.GetComponentInChildren<Toggle>(true);
            if (item != null) ((RectTransform)item.transform).sizeDelta = new Vector2(0, RowHeight);
            template.sizeDelta = new Vector2(template.sizeDelta.x, RowHeight * options.Count + 10);
        }

        var le = ddGO.AddComponent<LayoutElement>();
        le.preferredWidth = 0;
        le.flexibleWidth = 1;
        le.preferredHeight = RowHeight;
        le.layoutPriority = 2;
        return dd;
    }

    // 按鈕 → 某個元件的無參數方法
    static void Listen(Button button, Component target, string method)
    {
        var m = target.GetType().GetMethod(method, Type.EmptyTypes);
        if (m == null) { Debug.LogWarning($"{target.GetType().Name} 沒有 {method}()，按鈕請手動接。"); return; }
        UnityEventTools.AddPersistentListener(button.onClick,
            (UnityAction)Delegate.CreateDelegate(typeof(UnityAction), target, m));
    }

    static Type FindType(string name)
    {
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            var t = asm.GetType(name);
            if (t != null && typeof(MonoBehaviour).IsAssignableFrom(t)) return t;
        }
        return null;
    }

    static void SetRef(SerializedObject so, UnityEngine.Object value, params string[] names)
    {
        foreach (var n in names)
        {
            var p = so.FindProperty(n);
            if (p != null && p.propertyType == SerializedPropertyType.ObjectReference)
            {
                p.objectReferenceValue = value;
                return;
            }
        }
        Debug.LogWarning($"{so.targetObject.GetType().Name} 找不到欄位 {names[0]}，請手動拖入。");
    }
}
