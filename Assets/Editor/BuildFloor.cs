// Unity 上方選單：Tools → Build Floor
// 建一個地板，上表面剛好在 y = 0（也就是 x 軸上）
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildFloor
{
    // ===== 想調整就改這裡，再重新執行一次 =====
    const float Width     = 60f;   // 地板寬度（以 x = 0 為中心）
    const float Thickness = 1f;    // 地板厚度（往 y < 0 的方向長）
    static readonly Color FloorColor = new Color(0.55f, 0.55f, 0.6f, 1f);

    const string MaterialPath = "Assets/Prefab/Frictionless.physicsMaterial2D";
    const string SpritePath = "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/Square.png";

    [MenuItem("Tools/Build Floor")]
    static void Build()
    {
        var old = GameObject.Find("Floor");
        if (old != null) Undo.DestroyObjectImmediate(old);

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        if (sprite == null)
        {
            Debug.LogError("找不到內建的 Square 圖片，請確認專案有安裝 2D Sprite 套件。");
            return;
        }

        var floor = new GameObject("Floor");
        Undo.RegisterCreatedObjectUndo(floor, "Build Floor");

        // 上表面在 y = 0，所以中心往下移半個厚度
        floor.transform.position = new Vector3(0f, -Thickness / 2f, 0f);
        floor.transform.localScale = new Vector3(Width, Thickness, 1f);

        var sr = floor.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = FloorColor;
        sr.sortingOrder = -5;   // 在物體後面、座標格前面

        var box = floor.AddComponent<BoxCollider2D>();   // 自動跟著圖片大小和縮放
        box.sharedMaterial = GetFrictionless();          // 零摩擦

        var rb = floor.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Static;  // 固定不動，不會被撞走

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!string.IsNullOrEmpty(scene.path)) EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = floor;
        Debug.Log("地板建立完成（上表面在 y = 0，零摩擦），場景已存檔。");
    }

    // 摩擦力 0 的物理材質；碰撞時取兩邊摩擦力的「較小值」，所以不管方塊的摩擦力多少，貼著地板都是 0
    static PhysicsMaterial2D GetFrictionless()
    {
        var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(MaterialPath);
        if (mat == null)
        {
            mat = new PhysicsMaterial2D("Frictionless");
            AssetDatabase.CreateAsset(mat, MaterialPath);
        }
        mat.friction = 0f;
        mat.bounciness = 0f;

        // 摩擦力的合併方式設成 Minimum（預設是取平均之類的，0 和 0.4 混起來不會是 0）
        var so = new SerializedObject(mat);
        var combine = so.FindProperty("m_FrictionCombine");
        if (combine != null && combine.propertyType == SerializedPropertyType.Enum)
        {
            int i = System.Array.IndexOf(combine.enumNames, "Minimum");
            if (i >= 0) { combine.enumValueIndex = i; so.ApplyModifiedPropertiesWithoutUndo(); }
        }
        else Debug.LogWarning("這個 Unity 版本找不到摩擦力合併方式，地板摩擦可能不會完全是 0。");

        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        return mat;
    }
}
